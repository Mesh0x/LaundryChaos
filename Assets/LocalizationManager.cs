using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameLanguage
{
    English,
    Turkish,
    Spanish,
    Russian,
    Japanese,
    ChineseSimplified
}

[DefaultExecutionOrder(-100)]
public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    [Header("Dil Ayarları")]
    [SerializeField] private GameLanguage defaultLanguage = GameLanguage.English;
    [SerializeField] private bool detectSystemLanguageOnFirstLaunch = true;

    private const string LANG_SAVE_KEY = "Game_SelectedLanguage";

    private GameLanguage _currentLanguage;
    private readonly Dictionary<string, string> _translations = new Dictionary<string, string>(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _fallbackEnglish = new Dictionary<string, string>(StringComparer.Ordinal);

    public GameLanguage CurrentLanguage => _currentLanguage;
    public static event Action OnLanguageChanged;

    [Serializable]
    public class LocalizationEntry
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class LocalizationFile
    {
        public List<LocalizationEntry> entries = new List<LocalizationEntry>();
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeLanguage();
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        OnLanguageChanged?.Invoke();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        OnLanguageChanged?.Invoke();
    }

    private void InitializeLanguage()
    {
        LoadDictionaryInto(GameLanguage.English, _fallbackEnglish);

        if (PlayerPrefs.HasKey(LANG_SAVE_KEY))
        {
            int savedIndex = PlayerPrefs.GetInt(LANG_SAVE_KEY, (int)defaultLanguage);
            _currentLanguage = Enum.IsDefined(typeof(GameLanguage), savedIndex)
                ? (GameLanguage)savedIndex
                : defaultLanguage;
        }
        else if (detectSystemLanguageOnFirstLaunch)
        {
            _currentLanguage = MapSystemLanguage(Application.systemLanguage);
            PlayerPrefs.SetInt(LANG_SAVE_KEY, (int)_currentLanguage);
            PlayerPrefs.Save();
        }
        else
        {
            _currentLanguage = defaultLanguage;
        }

        LoadDictionaryInto(_currentLanguage, _translations);
    }

    private static GameLanguage MapSystemLanguage(SystemLanguage sysLang)
    {
        return sysLang switch
        {
            SystemLanguage.Turkish => GameLanguage.Turkish,
            SystemLanguage.Spanish => GameLanguage.Spanish,
            SystemLanguage.Russian => GameLanguage.Russian,
            SystemLanguage.Japanese => GameLanguage.Japanese,
            SystemLanguage.Chinese or SystemLanguage.ChineseSimplified or SystemLanguage.ChineseTraditional => GameLanguage.ChineseSimplified,
            _ => GameLanguage.English
        };
    }

    public static string GetLanguageCode(GameLanguage lang)
    {
        return lang switch
        {
            GameLanguage.English => "en",
            GameLanguage.Turkish => "tr",
            GameLanguage.Spanish => "es",
            GameLanguage.Russian => "ru",
            GameLanguage.Japanese => "ja",
            GameLanguage.ChineseSimplified => "zh",
            _ => "en"
        };
    }

    public void SetLanguage(GameLanguage newLanguage)
    {
        if (_currentLanguage == newLanguage && _translations.Count > 0) return;

        _currentLanguage = newLanguage;
        PlayerPrefs.SetInt(LANG_SAVE_KEY, (int)_currentLanguage);
        PlayerPrefs.Save();

        LoadDictionaryInto(_currentLanguage, _translations);
        OnLanguageChanged?.Invoke();
    }

    public void SetLanguageByIndex(int index)
    {
        if (Enum.IsDefined(typeof(GameLanguage), index))
        {
            SetLanguage((GameLanguage)index);
        }
    }

    private void LoadDictionaryInto(GameLanguage lang, Dictionary<string, string> targetDict)
    {
        targetDict.Clear();
        string code = GetLanguageCode(lang);
        TextAsset jsonAsset = Resources.Load<TextAsset>($"Localization/{code}");

        if (jsonAsset == null)
        {
            Debug.LogWarning($"[Localization] 'Resources/Localization/{code}.json' bulunamadı!");
            return;
        }

        LocalizationFile file = JsonUtility.FromJson<LocalizationFile>(jsonAsset.text);
        if (file == null || file.entries == null) return;

        for (int i = 0; i < file.entries.Count; i++)
        {
            var entry = file.entries[i];
            if (entry != null && !string.IsNullOrEmpty(entry.key))
            {
                targetDict[entry.key] = entry.value ?? string.Empty;
            }
        }
    }

    public string GetText(string key)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;

        if (_translations.TryGetValue(key, out string val) && !string.IsNullOrEmpty(val))
            return val;

        if (_fallbackEnglish.TryGetValue(key, out string fallback) && !string.IsNullOrEmpty(fallback))
            return fallback;

        return key;
    }

    public string GetFormatted(string key, params object[] args)
    {
        string template = GetText(key);
        if (args == null || args.Length == 0) return template;

        try
        {
            return string.Format(template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }
}

public static class Loc
{
    public static string Get(string key)
    {
        return LocalizationManager.Instance != null ? LocalizationManager.Instance.GetText(key) : key;
    }

    public static string Format(string key, params object[] args)
    {
        return LocalizationManager.Instance != null ? LocalizationManager.Instance.GetFormatted(key, args) : key;
    }
}