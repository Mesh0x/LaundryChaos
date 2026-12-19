using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseSettingsMenu : MonoBehaviour
{
    [Header("Panel ve Butonlar")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button openMenuButton;      // Oyun ekranındaki Menü/Ayarlar butonu
    [SerializeField] private Button closeSettingsButton; // Settings panelindeki Kapat/Devam Et butonu (isteğe bağlı)
    [SerializeField] private Button mainMenuButton;      // Settings panelinin içindeki Ana Menü butonu

    [Header("Sahne ve Oyun Duraklatma Ayarları")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private bool pauseGameWhenOpen = true;

    private bool _isOpen = false;

    private void Start()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        if (openMenuButton != null)
            openMenuButton.onClick.AddListener(ToggleSettingsPanel);

        if (closeSettingsButton != null)
            closeSettingsButton.onClick.AddListener(CloseSettingsPanel);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleSettingsPanel();
        }
    }

    public void ToggleSettingsPanel()
    {
        if (_isOpen)
            CloseSettingsPanel();
        else
            OpenSettingsPanel();
    }

    public void OpenSettingsPanel()
    {
        if (settingsPanel == null) return;

        _isOpen = true;
        settingsPanel.SetActive(true);

        if (pauseGameWhenOpen)
            Time.timeScale = 0f;
    }

    public void CloseSettingsPanel()
    {
        if (settingsPanel == null) return;

        _isOpen = false;
        settingsPanel.SetActive(false);

        if (pauseGameWhenOpen)
            Time.timeScale = 1f;
    }

    public void ReturnToMainMenu()
    {
        // Ana menüye dönerken zaman akışını mutlaka sıfırla
        Time.timeScale = 1f;
        _isOpen = false;

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(mainMenuSceneName);
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

        if (openMenuButton != null)
            openMenuButton.onClick.RemoveListener(ToggleSettingsPanel);

        if (closeSettingsButton != null)
            closeSettingsButton.onClick.RemoveListener(CloseSettingsPanel);

        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
    }
}