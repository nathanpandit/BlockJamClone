using UnityEngine.Events;

public class EventManager : Singleton<EventManager>
{
    public event UnityAction LevelLost;
    public event UnityAction LevelWon;
    
    public event UnityAction<int> MoveCountChanged;

    public void OnLevelLost() => LevelLost?.Invoke();
    public void OnLevelWon() => LevelWon?.Invoke();
    
    public void OnMoveCountChanged(int newMoveCount) => MoveCountChanged?.Invoke(newMoveCount);
}
