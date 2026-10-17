using UnityEngine;

public class MenuPanellManager : MonoBehaviour
{
   public GameObject SettingsPanel;
   public GameObject ButtonsContainer;
    void OnEnable()
    {
        SettingsPanel.SetActive(false);
        ButtonsContainer.SetActive(true);
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SettingsButton()
    {
        SettingsPanel.SetActive(!SettingsPanel.activeSelf);
        
        ButtonsContainer.SetActive(!ButtonsContainer.activeSelf);
        
    }
public void SettingsCloseButton()
    {
        SettingsPanel.SetActive(!SettingsPanel.activeSelf);
        
        ButtonsContainer.SetActive(!ButtonsContainer.activeSelf);
        
    }

    public void ExitButton()
    {
        Application.Quit();
    }

}
