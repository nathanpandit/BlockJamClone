using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

public class BlockSlotEnforcer : MonoBehaviour
{
    [Tooltip("When idle (no blocks moving), run consistency pass every N cycles (each cycle = 10 frames)")]
    [SerializeField] int idlePassInterval = 3; // 3 * 10 = 30 frames

    private int idleCycleCounter;

    void Start()
    {
        StartCoroutine(LoopEvery10Frames());
    }

    IEnumerator LoopEvery10Frames()
    {
        while (true)
        {
            for (int i = 0; i < 10; i++)
                yield return null;

            if (GameManager.isPaused) continue;

            List<Slot> slots = GameManager.slots;
            bool anyBlockMoving = GameManager.IsAnyBlockMoving();
            bool anySlotHasMultipleBlocks = slots.Any(s => s.GetComponentsInChildren<Block>().Length > 1);
            bool runIdlePass = !anyBlockMoving && (++idleCycleCounter >= idlePassInterval);

            if (anyBlockMoving || anySlotHasMultipleBlocks || runIdlePass)
            {
                if (!runIdlePass) idleCycleCounter = 0;

                bool handledMultiBlock = false;
                for (int i = 0; i < slots.Count; i++)
                {
                    Block[] blocksInSlot = slots[i].GetComponentsInChildren<Block>();
                    int length = blocksInSlot.Length;

                    if (length > 1)
                    {
                        HandleMultipleBlocksInSlot(slots, i, blocksInSlot);
                        handledMultiBlock = true;
                        break; // Re-run next cycle after we've fixed this
                    }
                    else if (length == 1)
                    {
                        slots[i].occupied = true;
                        slots[i].currentBlock = blocksInSlot[0];
                    }
                    else
                    {
                        slots[i].occupied = false;
                        slots[i].currentBlock = null;
                    }

                    // Snap block to slot position if it's not there (only when NOT already tweening -
                    // otherwise we'd kill the collapse/arrival tween mid-flight and cause visual glitches)
                    if (slots[i].currentBlock != null)
                    {
                        if (!DOTween.IsTweening(slots[i].currentBlock.transform)
                            && Vector3.Distance(slots[i].currentBlock.transform.position, slots[i].transform.position) > 0.01f)
                        {
                            slots[i].currentBlock.transform.DOMove(slots[i].transform.position, 0.1f);
                        }
                    }

                    // Shift block left to fill gap
                    if (i > 0)
                    {
                        if (!slots[i - 1].occupied && slots[i].occupied && slots[i].currentBlock != null)
                        {
                            Block blockToMove = slots[i].currentBlock;
                            blockToMove.transform.SetParent(slots[i - 1].transform);
                            blockToMove.transform.DOMove(slots[i - 1].transform.position, 0.1f);
                            slots[i - 1].occupied = true;
                            slots[i - 1].currentBlock = blockToMove;
                            slots[i].occupied = false;
                            slots[i].currentBlock = null;
                        }
                    }
                }

                if (runIdlePass && !handledMultiBlock && slots.Count > 0)
                {
                    idleCycleCounter = 0;
                    GameManager.SortSlotsByColorAndTriggerTrioCheck(0, slots.Count - 1);
                }
            }
        }
    }

    /// <summary>
    /// When a slot has multiple blocks, push content right to make space, then place extras.
    /// </summary>
    private void HandleMultipleBlocksInSlot(List<Slot> slots, int slotIndex, Block[] blocksInSlot)
    {
        Block keepBlock = blocksInSlot[0];
        int extraCount = blocksInSlot.Length - 1;

        // Need (extraCount) free slots starting at slotIndex+1
        int lastRequiredSlot = slotIndex + extraCount;
        if (lastRequiredSlot >= slots.Count)
        {
            Debug.LogWarning("Not enough slots to fit extra blocks - level overflow!");
            GameManager.LoseLevel();
            return;
        }

        Sequence fixSequence = DOTween.Sequence();

        // Shift all blocks from [slotIndex+1, slotIndex+2, ...] right by extraCount positions
        for (int s = slots.Count - 1; s >= slotIndex + 1 + extraCount; s--)
        {
            int srcIndex = s - extraCount;
            Slot srcSlot = slots[srcIndex];
            Slot dstSlot = slots[s];

            if (srcSlot.currentBlock != null)
            {
                Block toMove = srcSlot.currentBlock;
                dstSlot.currentBlock = toMove;
                dstSlot.occupied = true;
                toMove.transform.SetParent(dstSlot.transform);
                fixSequence.Join(toMove.transform.DOMove(dstSlot.transform.position, 0.1f));
                srcSlot.currentBlock = null;
                srcSlot.occupied = false;
            }
        }

        // Place extra blocks in the freed slots
        for (int e = 0; e < extraCount; e++)
        {
            Block extraBlock = blocksInSlot[e + 1];
            Slot targetSlot = slots[slotIndex + 1 + e];
            targetSlot.currentBlock = extraBlock;
            targetSlot.occupied = true;
            extraBlock.transform.SetParent(targetSlot.transform);
            fixSequence.Join(extraBlock.transform.DOMove(targetSlot.transform.position, 0.1f));
        }

        // Ensure keepBlock stays in original slot with correct refs
        slots[slotIndex].currentBlock = keepBlock;
        slots[slotIndex].occupied = true;
        keepBlock.transform.SetParent(slots[slotIndex].transform);
        fixSequence.Join(keepBlock.transform.DOMove(slots[slotIndex].transform.position, 0.1f));

        fixSequence.OnComplete(() =>
        {
            int startIdx = slotIndex;
            int endIdx = GameManager.slots.Count - 1;
            GameManager.SortSlotsByColorAndTriggerTrioCheck(startIdx, endIdx);
        });
    }
}
