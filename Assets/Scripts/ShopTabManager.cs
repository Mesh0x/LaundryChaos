using UnityEngine;
using UnityEngine.UI;

public class ShopTabManager : MonoBehaviour
{
    public enum ShopTabType
    {
        Workers,
        Machines,
        Logistics
    }

    [System.Serializable]
    public class TabItem
    {
        public ShopTabType tabType;
        public Button tabButton;
        public GameObject tabContentPanel;
        public Image tabIconOrBg;
    }

    [Header("Sekme Tanımları")]
    [SerializeField] private TabItem[] tabs;

    [Header("Görsel Renk Vurgusu")]
    [SerializeField] private Color activeTabColor = Color.white;
    [SerializeField] private Color inactiveTabColor = new Color(0.65f, 0.65f, 0.65f, 1f);

    private ShopTabType _currentTab = ShopTabType.Workers;

    private void Start()
    {
        // Buton dinleyicilerini bağla
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i; // Closure yakalama
            if (tabs[index].tabButton != null)
            {
                tabs[index].tabButton.onClick.AddListener(() => SwitchTab(tabs[index].tabType));
            }
        }

        // Başlangıçta ilk sekmeyi aç
        SwitchTab(ShopTabType.Workers);
    }

    public void SwitchTab(ShopTabType targetTab)
    {
        _currentTab = targetTab;

        for (int i = 0; i < tabs.Length; i++)
        {
            TabItem item = tabs[i];
            bool isActive = item.tabType == targetTab;

            // İçerik sayfasını aç/kapat
            if (item.tabContentPanel != null)
            {
                item.tabContentPanel.SetActive(isActive);
            }

            // Buton rengini aktif/pasif yap
            if (item.tabIconOrBg != null)
            {
                item.tabIconOrBg.color = isActive ? activeTabColor : inactiveTabColor;
            }

            // Butonun etkileşimini seçiliyken kapatabilirsin (opsiyonel)
            if (item.tabButton != null)
            {
                item.tabButton.interactable = !isActive;
            }
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCollectSound(); // veya hafif bir UI click sesi
        }
    }
}