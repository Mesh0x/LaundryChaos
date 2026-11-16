using TMPro;
using UnityEngine;

public class LocalizedTMPText : MonoBehaviour
{
    [SerializeField] private string localizationKey;
    [Tooltip("İsteğe bağlı: Dil değiştiğinde fontun da dil setine göre güncellenmesi için TMP_FontAsset bağlanabilir")]
    [SerializeField] private TMP_FontAsset overrideFont;

    private TMP_Text _tmpText;
    private object[] _cachedArgs;
    private bool _hasArgs;

    public string LocalizationKey
    {
        get => localizationKey;
        set
        {
            localizationKey = value;
            RefreshText();
        }
    }

    private void Awake()
    {
        _tmpText = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshText;
        RefreshText();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshText;
    }

    public void SetFormatted(string key, params object[] args)
    {
        localizationKey = key;
        _cachedArgs = args;
        _hasArgs = args != null && args.Length > 0;
        RefreshText();
    }

    public void RefreshText()
    {
        if (_tmpText == null) _tmpText = GetComponent<TMP_Text>();
        if (_tmpText == null || string.IsNullOrEmpty(localizationKey)) return;

        if (overrideFont != null && _tmpText.font != overrideFont)
        {
            _tmpText.font = overrideFont;
        }

        if (_hasArgs)
        {
            _tmpText.text = Loc.Format(localizationKey, _cachedArgs);
        }
        else
        {
            _tmpText.text = Loc.Get(localizationKey);
        }
    }
}