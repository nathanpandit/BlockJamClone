using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class BlockSlotEnforcer : MonoBehaviour
{

    // Update is called once per frame
    void Start()
    {
        StartCoroutine(LoopEvery10Frames());
    }
    
    IEnumerator LoopEvery10Frames()
    {
        while (true)
        {
            
            // wait 10 frames
            for (int i = 0; i < 10; i++)
                yield return null;

            // your code here
            if (!GameManager.isPaused)
            {
                Debug.Log("Checking every 10 frames!");
                List<Slot> slots = GameManager.slots;
                for (int i = 0; i < slots.Count; i++)
                {
                    int length = slots[i].GetComponentsInChildren<Block>().Length;
                    if (length > 1)
                    {
                        Debug.Log("There is more than one block in one slot!");
                    }
                    else if (length == 1)
                    {
                        slots[i].occupied = true;
                        slots[i].currentBlock = slots[i].GetComponentInChildren<Block>();
                    }

                    if (slots[i].currentBlock != null)
                    {
                        if (slots[i].currentBlock.transform.position != slots[i].transform.position)
                        {
                            slots[i].currentBlock.transform.DOMove(slots[i].transform.position, 0.1f);
                        }
                    }

                    if (i > 0)
                    {
                        if (!slots[i - 1].occupied && slots[i].occupied)
                        {
                            Block blockToMove = slots[i].currentBlock;
                            blockToMove.transform.DOMove(slots[i - 1].transform.position, 0.1f);
                            slots[i - 1].occupied = true;
                            slots[i - 1].currentBlock = blockToMove;
                            slots[i].occupied = false;
                            slots[i].currentBlock = null;
                        }
                    }
                }
            }
        }
    }

}
