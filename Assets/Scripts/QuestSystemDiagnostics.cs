#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class QuestHookScanner
{
    // Kendi çağrıları sayılmasın diye atlanan dosyalar
    private static readonly string[] IgnoredFiles =
    {
        "QuestManager.cs", "QuestSystemDiagnostics.cs", "QuestHookScanner.cs", "QuestLiveMonitor.cs"
    };

    // NotifyProgress(...) ve NotifyQuest(...) (GameManagerUI içindeki yardımcı metot) çağrılarını yakalar
    private static readonly Regex NotifyRegex = new Regex(
        @"\b(?:NotifyProgress|NotifyQuest)\s*\(\s*(?:QuestObjectiveType\s*\.\s*)?([A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled);

    private static readonly Regex SkillNotifyRegex = new Regex(
        @"\bNotifySpecificSkillUnlocked\s*\(", RegexOptions.Compiled);

    // private const QuestObjectiveType X = QuestObjectiveType.Y;  şeklindeki takma adları çözer
    private static readonly Regex AliasRegex = new Regex(
        @"QuestObjectiveType\s+([A-Za-z_][A-Za-z0-9_]*)\s*=\s*QuestObjectiveType\s*\.\s*([A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled);

    // static void NotifyQuest(QuestObjectiveType type, ...)  -> yardımcı metodun parametre adını bulur
    private static readonly Regex HelperDefRegex = new Regex(
        @"void\s+NotifyQuest\s*\(\s*QuestObjectiveType\s+([A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled);

    [MenuItem("Tools/Quest/Hook Tarayıcı (Kod + Asset)")]
    public static void Scan()
    {
        var enumNames = new HashSet<string>(Enum.GetNames(typeof(QuestObjectiveType)));
        var hooks = new Dictionary<string, List<string>>();
        var skillHooks = new List<string>();
        var dynamicCalls = new List<string>();

        // ---------- 1) Kod taraması ----------
        string[] files = Directory.GetFiles(Application.dataPath, "*.cs", SearchOption.AllDirectories);
        foreach (string path in files)
        {
            string fileName = Path.GetFileName(path);
            if (Array.IndexOf(IgnoredFiles, fileName) >= 0) continue;
            if (path.Replace('\\', '/').Contains("/Editor/")) continue;

            string text = StripComments(File.ReadAllText(path));

            var aliases = new Dictionary<string, string>();
            foreach (Match m in AliasRegex.Matches(text))
            {
                if (enumNames.Contains(m.Groups[2].Value)) aliases[m.Groups[1].Value] = m.Groups[2].Value;
            }

            // Bu dosyada NotifyQuest yardımcı metodu tanımlıysa, içindeki "type" değişkenli çağrı gerçek bir çağrı noktası değildir
            string helperParam = null;
            Match helperDef = HelperDefRegex.Match(text);
            if (helperDef.Success) helperParam = helperDef.Groups[1].Value;

            foreach (Match m in NotifyRegex.Matches(text))
            {
                string name = m.Groups[1].Value;
                if (name == "QuestObjectiveType") continue; // metot tanımı

                string where = $"{fileName}:{LineOf(text, m.Index)}";

                if (enumNames.Contains(name)) AddHook(hooks, name, where);
                else if (aliases.TryGetValue(name, out string resolved)) AddHook(hooks, resolved, where);
                else if (helperParam != null && name == helperParam) continue; // yardımcı metodun kendi içi
                else dynamicCalls.Add($"{where}  (tip bir değişken: '{name}', elle kontrol et)");
            }

            foreach (Match m in SkillNotifyRegex.Matches(text))
            {
                skillHooks.Add($"{fileName}:{LineOf(text, m.Index)}");
            }
        }

        // ---------- 2) QuestData asset taraması ----------
        var usage = new Dictionary<QuestObjectiveType, int>();
        var idOwners = new Dictionary<string, string>();
        var idIssues = new List<string>();

        string[] guids = AssetDatabase.FindAssets("t:QuestData");
        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            QuestData q = AssetDatabase.LoadAssetAtPath<QuestData>(assetPath);
            if (q == null) continue;

            if (!usage.ContainsKey(q.objectiveType)) usage[q.objectiveType] = 0;
            usage[q.objectiveType]++;

            if (string.IsNullOrEmpty(q.questID))
            {
                idIssues.Add($"BOŞ questID: {assetPath}");
            }
            else if (idOwners.TryGetValue(q.questID, out string other))
            {
                idIssues.Add($"AYNI questID '{q.questID}': {assetPath}  <->  {other}");
            }
            else
            {
                idOwners[q.questID] = assetPath;
            }
        }

        // ---------- 3) Rapor ----------
        var sb = new StringBuilder();
        sb.AppendLine("<color=orange><b>=== QUEST HOOK TARAMA RAPORU ===</b></color>");
        sb.AppendLine($"Taranan QuestData asset sayısı: <b>{guids.Length}</b>\n");

        var missingUsed = new List<string>();

        foreach (QuestObjectiveType type in Enum.GetValues(typeof(QuestObjectiveType)))
        {
            string name = type.ToString();
            usage.TryGetValue(type, out int questCount);

            bool hasHook;
            string locations;

            if (type == QuestObjectiveType.UnlockSpecificSkill)
            {
                hasHook = skillHooks.Count > 0;
                locations = hasHook ? string.Join(", ", skillHooks) : "";
            }
            else
            {
                hasHook = hooks.TryGetValue(name, out var list) && list.Count > 0;
                locations = hasHook ? string.Join(", ", hooks[name]) : "";
            }

            if (hasHook)
            {
                string color = questCount > 0 ? "green" : "grey";
                sb.AppendLine($"<color={color}>[OK]</color> {name,-26} görev: {questCount,2} | çağrı: {locations}");
            }
            else if (questCount > 0)
            {
                sb.AppendLine($"<color=red><b>[YOK]</b></color> {name,-26} görev: {questCount,2} | <color=red>HİÇBİR SCRIPT BİLDİRMİYOR</color>");
                missingUsed.Add(name);
            }
            else
            {
                sb.AppendLine($"<color=grey>[-]</color>   {name,-26} görev: 0 | çağrı yok (kullanılmıyor)");
            }
        }

        sb.AppendLine();
        if (missingUsed.Count > 0)
        {
            sb.AppendLine($"<color=red><b>SORUNLU: görevi olup bağlantısı olmayan {missingUsed.Count} tip:</b></color> {string.Join(", ", missingUsed)}");
            sb.AppendLine("Bu görevler oyunda ASLA ilerlemez (retroaktif sayaç da yazılmaz).");
        }
        else
        {
            sb.AppendLine("<color=green><b>Görevi olan tüm tiplerin bir çağrı noktası var.</b></color>");
        }

        if (dynamicCalls.Count > 0)
        {
            sb.AppendLine("\n<color=yellow><b>Elle kontrol edilmesi gereken çağrılar (tip değişkenle veriliyor):</b></color>");
            foreach (string d in dynamicCalls) sb.AppendLine("  - " + d);
        }

        if (idIssues.Count > 0)
        {
            sb.AppendLine("\n<color=red><b>questID sorunları:</b></color>");
            foreach (string i in idIssues) sb.AppendLine("  - " + i);
        }

        sb.AppendLine("\nNot: Bu tarama çağrının VAR olduğunu gösterir. Doğru anda ve doğru miktarla çağrıldığını QuestLiveMonitor ile oynayarak doğrula.");
        Debug.Log(sb.ToString());
    }

    private static void AddHook(Dictionary<string, List<string>> hooks, string type, string where)
    {
        if (!hooks.TryGetValue(type, out var list))
        {
            list = new List<string>();
            hooks[type] = list;
        }
        list.Add(where);
    }

    // Yorum satırındaki çağrılar sayılmasın, satır numaraları bozulmasın
    private static string StripComments(string text)
    {
        text = Regex.Replace(text, @"/\*.*?\*/", m => new string('\n', CountNewlines(m.Value)), RegexOptions.Singleline);
        text = Regex.Replace(text, @"//[^\n]*", "");
        return text;
    }

    private static int CountNewlines(string s)
    {
        int c = 0;
        for (int i = 0; i < s.Length; i++) if (s[i] == '\n') c++;
        return c;
    }

    private static int LineOf(string text, int index)
    {
        int line = 1;
        for (int i = 0; i < index && i < text.Length; i++) if (text[i] == '\n') line++;
        return line;
    }
}
#endif