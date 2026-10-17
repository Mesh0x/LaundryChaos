using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class UINewLaundryButton : MonoBehaviour
{
    [Header("Referanslar")]
    [Tooltip("Doğrudan Worker kimlik verisini atayabilirsin (Önerilen)")]
    [SerializeField] private CharacterTypeData characterTypeData;
    [SerializeField] private ThrowLaundry throwLaundry;
    [SerializeField] private TextMeshProUGUI buttonText;

    [Header("Maliyet Ayarları")]
    [SerializeField] private int baseCost = 25;
    [SerializeField] private float costMultiplier = 1.3f;
    [SerializeField] private string saveKey = "LaundryUnlock_SequentialIndex";

    [Header("Hata (Sarsıntı ve Renk) Ayarları")]
    [SerializeField] private Color notEnoughColor = Color.red;
    [SerializeField] private float shakeDuration = 0.4f;
    [SerializeField] private float shakeMagnitude = 8f;

    private Button _button;
    private Color _originalTextColor;
    private Vector3 _originalLocalPos;
    private Coroutine _feedbackCoroutine;
    private int _unlockedIndex = 0; // Sıradaki açılacak elemanın indexi

    // Diğer sistemlerin (SkillTree vb.) kıyafet açıldığını anında duyması için Event
    public static event System.Action<LaundryData> OnLaundryUnlocked;

    private void Start()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(OnDrawClicked);

        _originalLocalPos = transform.localPosition;

        if (buttonText != null)
            _originalTextColor = buttonText.color;

        if (characterTypeData == null)
        {
            if (throwLaundry == null)
                throwLaundry = FindFirstObjectByType<ThrowLaundry>();

            if (throwLaundry != null)
                characterTypeData = throwLaundry.TypeData;
        }

        // Kayıtlı sırayı yükle ve ScriptableObject'lerin kilit durumlarını doğrula
        _unlockedIndex = PlayerPrefs.GetInt(saveKey, 1); // 0. eleman varsayılan açık gelir
        SyncUnlockedStates();

        UpdateUI();
    }

    private void SyncUnlockedStates()
    {
        List<LaundryData> pool = GetActivePool();
        if (pool == null) return;

        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
            {
                // Kayıtlı index'ten öncekiler mutlaka açık, sonrakiler kapalı
                pool[i].isUnlocked = (i < _unlockedIndex);
            }
        }
    }

    private int GetCurrentCost()
    {
        // İlk açılış masrafı baseCost, sonrakiler katlanarak artar
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, Mathf.Max(0, _unlockedIndex - 1)));
    }

    private List<LaundryData> GetActivePool()
    {
        if (characterTypeData != null && characterTypeData.laundryPool != null)
            return characterTypeData.laundryPool;

        if (throwLaundry != null && throwLaundry.TypeData != null && throwLaundry.TypeData.laundryPool != null)
            return throwLaundry.TypeData.laundryPool;

        return null;
    }

    // Tamamen index sırasına göre sıradaki kilitli kıyafeti verir
    private LaundryData GetNextSequentialLockedLaundry()
    {
        List<LaundryData> pool = GetActivePool();
        if (pool == null || _unlockedIndex >= pool.Count) return null;

        return pool[_unlockedIndex];
    }

    private void OnDrawClicked()
    {
        if (GameManager.Instance == null) return;

        LaundryData nextLaundry = GetNextSequentialLockedLaundry();
        if (nextLaundry == null) return;

        int cost = GetCurrentCost();

        if (GameManager.Instance.SpendCash(cost))
        {
            nextLaundry.isUnlocked = true;
            _unlockedIndex++;

            PlayerPrefs.SetInt(saveKey, _unlockedIndex);
            PlayerPrefs.Save();

            // SkillTree ve diğer dinleyicileri tetikle
            OnLaundryUnlocked?.Invoke(nextLaundry);

            if (_feedbackCoroutine != null) StopCoroutine(_feedbackCoroutine);
            _feedbackCoroutine = StartCoroutine(ShowSuccessRoutine(nextLaundry.laundryName));
        }
        else
        {
            if (_feedbackCoroutine != null) StopCoroutine(_feedbackCoroutine);
            _feedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(cost));
        }
    }

    private void UpdateUI()
    {
        if (buttonText == null) return;

        LaundryData nextLaundry = GetNextSequentialLockedLaundry();

        if (nextLaundry == null)
        {
            buttonText.text = "All Laundries\n<color=yellow>UNLOCKED!</color>";
            _button.interactable = false;
        }
        else
        {
            buttonText.text = $"Unlock: <b>{nextLaundry.laundryName}</b>\n<color=green>${GetCurrentCost()}</color>";
            _button.interactable = true;
        }
    }

    private IEnumerator ShowSuccessRoutine(string laundryName)
    {
        buttonText.text = $"<color=green>Unlocked!</color>\n<b>{laundryName}</b>";
        yield return new WaitForSeconds(1.2f);
        UpdateUI();
        _feedbackCoroutine = null;
    }

    private IEnumerator ShakeAndFailRoutine(int cost)
    {
        buttonText.text = $"Need\n<color=white>${cost}</color>";
        buttonText.color = notEnoughColor;

        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            float xOffset = Random.Range(-1f, 1f) * shakeMagnitude;
            float yOffset = Random.Range(-1f, 1f) * shakeMagnitude;

            transform.localPosition = new Vector3(_originalLocalPos.x + xOffset, _originalLocalPos.y + yOffset, _originalLocalPos.z);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.localPosition = _originalLocalPos;
        yield return new WaitForSeconds(0.3f);

        buttonText.color = _originalTextColor;
        UpdateUI();
        _feedbackCoroutine = null;
    }
}