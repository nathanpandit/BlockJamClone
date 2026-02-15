using TMPro;
using UnityEngine;
using UnityEngine.XR;

public class LevelManager : Singleton<LevelManager>
{

    public void StartGame()
    {
        GameManager.StartLevel();
    }
}