using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class ScreenManager : MonoBehaviour
{
    private BaseScreen[] screens;
    private RootScreen[] roots;
    
    private static ScreenManager _instance;

    public static ScreenManager Instance()
    {
        if (_instance == null)
        {
            _instance = FindFirstObjectByType<ScreenManager>();
            if (_instance == null)
            {
                GameObject obj = new GameObject(typeof(ScreenManager).Name);
                _instance = obj.AddComponent<ScreenManager>();
            }
        }
        return _instance;
    }


    void Awake()
    {
        screens = GetComponentsInChildren<BaseScreen>(includeInactive: true);
        roots = GetComponentsInChildren<RootScreen>(includeInactive: true);
        EventManager.Instance().LevelWon += OnLevelWon;
        EventManager.Instance().LevelLost += OnLevelLost;
    }

    void Start()
    {
        /*
        HideAllScreens();
        if(GameManager.level > 0) LevelManager.Instance().StartGame();
        else if(GameManager.level == 0) ShowScreen(ScreenType.MainMenu);
        */
        
        HideAllScreens();
        if(GameManager.gameJustOpened) ShowScreen(ScreenType.MainMenu);
        else
        {
            GameManager.StartLevel();
        }
        // FIXs
    }

    public void ShowScreen(ScreenType screenType)
    {
        var currentScreen = screens.FirstOrDefault(s => s.type == screenType)?.gameObject;
        currentScreen.SetActive(true);
    }

    public void HideScreen(ScreenType screenType)
    {
        var screen = screens.FirstOrDefault(s => s.type == screenType)?.gameObject;
        if (screen != null)
        {
            screen.SetActive(false);
        }
    }

    public void HideAllBaseScreens()
    {
        foreach (var screen in screens)
        {
            Debug.Log("Setting screen " + screen.type + " to inactive");
            screen.gameObject.SetActive(false);
        }
    }

    public void HideAllRootScreens()
    {
        foreach(var root in roots)
        {
            root.gameObject.SetActive(false);
        }
    }
    
    public void HideAllScreens()
    {
        HideAllBaseScreens();
        HideAllRootScreens();
    }

    public int GetActiveBaseScreenCount()
    {
        return GetComponentsInChildren<BaseScreen>(includeInactive: false).Length;
    }
    
    void OnDestroy()
    {
        // Sahne reload olurken eski instance destroy edilirken eventten çık
        if (EventManager.Instance() != null)
            EventManager.Instance().LevelWon -= OnLevelWon;
            EventManager.Instance().LevelLost -= OnLevelLost;

        if (_instance == this) _instance = null;
    }

    void OnLevelWon()
    {
        ShowScreen(ScreenType.WinScreen);
    }

    void OnLevelLost()
    {
        ShowScreen(ScreenType.LoseScreen);
    }
    
}