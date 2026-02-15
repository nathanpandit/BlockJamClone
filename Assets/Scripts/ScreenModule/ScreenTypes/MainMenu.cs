using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : BaseScreen
{

    [SerializeField] private Button startButton, settingsButton;
    void Awake()
    {
        type = ScreenType.MainMenu;
        startButton.onClick.AddListener(OnStartButtonClick);
        settingsButton.onClick.AddListener(OnSettingsButtonClick);
    }

    void OnStartButtonClick()
    {
        GameManager.gameJustOpened = false;
        GameManager.ResumeGame();
        LevelManager.Instance().StartGame();
        Debug.Log("Setting main menu inactive");
        gameObject.SetActive(false);
        Debug.Log("Set main menu inactive");
    }

    void OnSettingsButtonClick()
    {
        ScreenManager.Instance().ShowScreen(ScreenType.SettingsScreen);
    }

    void OnEnable()
    {
        GameManager.PauseGame();
    }
}
