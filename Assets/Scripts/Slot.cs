using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class Slot : MonoBehaviour
{
    public bool occupied;
    public Block currentBlock;

    void OnTransformChildrenChanged()
    {
        Debug.Log("number of children changed!");
        if (transform.parent.parent.GetComponentsInChildren<Block>().Length == 0)
        {
            GameManager.CheckLevelCompletion();
        }

        if (GameManager.slots.IndexOf(this) == GameManager.slots.Count - 1)
        {
            if (transform.GetComponentInChildren<Block>() != null)
            {
                StartCoroutine(CheckLoseAfterDelay());
            }
        }
    }
    
    IEnumerator CheckLoseAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        if(transform.GetComponentInChildren<Block>() != null) GameManager.LoseLevel();
    }

}
