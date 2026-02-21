using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using DG.Tweening;
using UnityEngine;

public static class GameManager
{
    public static LevelData CurrentLevelData { get; set; }
    public static int level { get; set; } = 0;
    public static bool isPaused = true;
    public static bool gameJustOpened = true;

    public static GridGraph gridGraph;

    public static GameObject levelParent;
    public static List<Slot> slots = new();

    // Track blocks currently moving to slots with their reserved slot indices
    private static Dictionary<Block, int> blocksInFlight = new();

    /// <summary>
    /// Returns true if any block is currently being animated (moving from grid, to slot, or rearranging).
    /// </summary>
    public static bool IsAnyBlockMoving()
    {
        if (blocksInFlight.Count > 0) return true;
        if (levelParent == null) return false;
        foreach (Block b in levelParent.GetComponentsInChildren<Block>())
        {
            if (DOTween.IsTweening(b.transform)) return true;
        }
        return false;
    }

    public static bool performBlockMovement(Block block)
    {
        // Get the current grid from the block's parent
        Grid currentGrid = block.transform.parent.GetComponent<Grid>();

        if (currentGrid == null)
        {
            Debug.LogError("Block doesn't have a Grid parent!");
            return false;
        }

        // RESERVE SLOT IMMEDIATELY before pathfinding
        Slot reservedSlot = GetFirstAvailableSlot();
        if (reservedSlot == null)
        {
            Debug.Log("No available slots!");
            EventManager.Instance().OnLevelLost();
            return false;
        }

        // Mark slot as occupied immediately to prevent other blocks from claiming it
        reservedSlot.occupied = true;
        
        // Track this block as in-flight with its reserved slot index
        int reservedSlotIndex = slots.IndexOf(reservedSlot);
        blocksInFlight[block] = reservedSlotIndex;

        // Temporarily mark current grid as unoccupied for pathfinding
        bool wasOccupied = currentGrid.occupied;
        currentGrid.occupied = false;

        // Find path to exit using Dijkstra
        List<Grid> route = gridGraph.FindPathToExit(currentGrid);

        // Restore occupied status
        currentGrid.occupied = wasOccupied;

        // Check if a valid path was found
        if (route == null || route.Count == 0)
        {
            Debug.Log("No path to exit found!");
            // Release the reserved slot since we're not using it
            reservedSlot.occupied = false;
            blocksInFlight.Remove(block);
            return false;
        }

        // Valid path found, move the block with the reserved slot
        MoveBlock(block, route, reservedSlot);
        return true;
    }

    private static void MoveBlock(Block block, List<Grid> route, Slot reservedSlot)
    {
        // Create a sequence of movements
        Sequence moveSequence = DOTween.Sequence();

        float moveDuration = 0.1f; // Time for each grid movement

        for (int i = 1; i < route.Count; i++)
        {
            Grid targetGrid = route[i];
            Vector3 targetPosition = targetGrid.transform.position;

            // Add movement to sequence
            moveSequence.Append(block.transform.DOMove(targetPosition, moveDuration).SetEase(Ease.InOutQuad));
        }

        // Update occupied status when movement starts
        Grid startGrid = route[0];
        startGrid.occupied = false;

        // Update parent and occupied status when movement completes
        moveSequence.OnComplete(() =>
        {
            Grid finalGrid = route[route.Count - 1];
            block.transform.SetParent(finalGrid.transform);

            // Only mark as occupied if it's not an exit
            if (!finalGrid.isExit)
            {
                finalGrid.occupied = true;
            }

            Debug.Log($"Block reached {finalGrid}");
            MoveBlockIntoSlot(block, finalGrid, reservedSlot);
        });

        moveSequence.Play();
    }

    private static void MoveBlockIntoSlot(Block block, Grid exitGrid, Slot reservedSlot)
    {
        // Get the CURRENT target slot index for this block (may have shifted due to trio collapses)
        if (!blocksInFlight.ContainsKey(block))
        {
            Debug.LogError("Block not found in blocksInFlight tracking!");
            return;
        }

        int targetSlotIndex = blocksInFlight[block];
        Slot targetSlot = slots[targetSlotIndex];

        Vector3 slotPosition = targetSlot.transform.position;

        block.transform.DOMove(slotPosition, 0.1f).SetEase(Ease.InOutQuad).OnComplete(() =>
        {
            // Remove from in-flight tracking
            blocksInFlight.Remove(block);
            
            // Slot is already marked as occupied, just assign the block
            SetSlotBlock(targetSlot, block);
            block.transform.SetParent(targetSlot.transform);


            // IMPORTANT: wait for rearrangement tween (even if it's "no-op")
            Tween rearrangeTween = RearrangeBlocksOnSlots(block, targetSlot);
            rearrangeTween.OnComplete(() =>
            {
                TriggerTrioCheck();
            });

        });
    }

    private static Slot GetFirstAvailableSlot()
    {
        return slots.FirstOrDefault(slot => !slot.occupied && slot.currentBlock == null);
    }

    private static void SetSlotBlock(Slot slot, Block block)
    {
        slot.currentBlock = block;
        slot.occupied = (block != null);
    }


    /// <summary>Sorts blocks by color in the given slot range, then triggers trio check when done.</summary>
    public static void SortSlotsByColorAndTriggerTrioCheck(int startIndex, int endIndex)
    {
        if (startIndex < 0 || endIndex >= slots.Count || startIndex > endIndex) return;

        List<Block> blocks = new List<Block>();
        for (int i = startIndex; i <= endIndex; i++)
        {
            if (slots[i].currentBlock != null)
            {
                blocks.Add(slots[i].currentBlock);
                slots[i].currentBlock = null;
                slots[i].occupied = false;
            }
        }
        blocks.Sort((a, b) => ((int)a.color).CompareTo((int)b.color));

        Sequence sortSeq = DOTween.Sequence();
        for (int i = 0; i < blocks.Count; i++)
        {
            Block b = blocks[i];
            Slot s = slots[startIndex + i];
            s.currentBlock = b;
            s.occupied = true;
            b.transform.SetParent(s.transform);
            sortSeq.Join(b.transform.DOMove(s.transform.position, 0.1f).SetEase(Ease.InOutQuad));
        }
        sortSeq.OnComplete(TriggerTrioCheck);
        sortSeq.Play();
    }

    /// <summary>Call from BlockSlotEnforcer (or elsewhere) when block layout changes and trios may have formed.</summary>
    public static void TriggerTrioCheck()
    {
        Tween t = CheckForTriosOnSlots();
        if (t != null) t.Play();
    }

    public static void CheckLevelCompletion()
    {
        Debug.Log("Checking level completion...");
        if (levelParent.GetComponentsInChildren<Block>().Length == 0)
        {
            WinLevel();
        }
    }

    private static Tween RearrangeBlocksOnSlots(Block block, Slot slot)
    {
        int index = slots.IndexOf(slot);
        int targetIndex = index;

        Sequence seq = DOTween.Sequence();

        if (index == 0) return seq;

        if (slots[index - 1].currentBlock != null && slots[index - 1].currentBlock.color == block.color)
            return seq;

        for (int i = 0; i < index; i++)
        {
            if (slots[i].currentBlock != null && slots[i].currentBlock.color == block.color)
            {
                targetIndex = i;
                break;
            }
        }

        if (targetIndex == index) return seq;

        Slot targetSlot = slots[targetIndex];
        Vector3 targetPos = targetSlot.transform.position;

        Block carry = targetSlot.currentBlock;

        // ✅ Set both currentBlock and occupied
        SetSlotBlock(targetSlot, block);

        seq.Join(block.transform.DOMove(targetPos, 0.1f).SetEase(Ease.InOutQuad));
        block.transform.SetParent(targetSlot.transform);

        for (int s = targetIndex + 1; s <= index; s++)
        {
            Block nextCarry = slots[s].currentBlock;

            // ✅ shift carry into slots[s] and update occupied
            SetSlotBlock(slots[s], carry);

            if (carry != null)
            {
                seq.Join(carry.transform.DOMove(slots[s].transform.position, 0.1f).SetEase(Ease.InOutQuad));
                carry.transform.SetParent(slots[s].transform);
            }

            carry = nextCarry;
        }

        // NOTE: if you expect something to "fall off" the end, carry now holds it.
        // Your current logic keeps the same count of blocks and effectively inserts 'block' and shifts,
        // but it assumes the original slot already held 'block' (reserved). That’s fine for your usage.

        return seq;
    }
    
private static Tween CheckForTriosOnSlots()
{
    int count = slots.Count;

    for (int i = 0; i <= count - 3; i++)
    {
        Slot s1 = slots[i];
        Slot s2 = slots[i + 1];
        Slot s3 = slots[i + 2];

        Block b1 = s1.currentBlock;
        Block b2 = s2.currentBlock;
        Block b3 = s3.currentBlock;

        if (b1 == null || b2 == null || b3 == null) continue;
        if (b1.color != b2.color || b2.color != b3.color) continue;

        Debug.Log($"Trio found at indices {i}, {i + 1}, {i + 2} with color {b1.color}");

        Sequence seq = DOTween.Sequence();

        // 1) Scale down together
        seq.Append(
            DOTween.Sequence()
                .Join(b1.transform.DOScale(Vector3.zero, 0.1f).SetEase(Ease.InOutQuad))
                .Join(b2.transform.DOScale(Vector3.zero, 0.1f).SetEase(Ease.InOutQuad))
                .Join(b3.transform.DOScale(Vector3.zero, 0.1f).SetEase(Ease.InOutQuad))
        );

        // Build move list - do NOT update slot state here; BlockSlotEnforcer would "undo" it
        // before we reparent, causing reoccupation. We update state in the callback with reparent.
        var moveList = new List<(Block block, Slot fromSlot, Slot toSlot)>();
        for (int from = i + 3; from < count; from++)
        {
            int to = from - 3;
            Block moving = slots[from].currentBlock;
            if (moving != null)
                moveList.Add((moving, slots[from], slots[to]));
        }

        // 2) Destroy trio + update slot state + reparent (all atomically to avoid reoccupation)
        seq.AppendCallback(() =>
        {
            Object.Destroy(b1.gameObject);
            Object.Destroy(b2.gameObject);
            Object.Destroy(b3.gameObject);

            s1.currentBlock = null; s1.occupied = false;
            s2.currentBlock = null; s2.occupied = false;
            s3.currentBlock = null; s3.occupied = false;

            foreach (var (block, fromSlot, toSlot) in moveList)
            {
                fromSlot.currentBlock = null;
                fromSlot.occupied = false;
                toSlot.currentBlock = block;
                toSlot.occupied = true;
                block.transform.SetParent(toSlot.transform, true);
            }

            for (int k = count - 3; k < count; k++)
            {
                slots[k].currentBlock = null;
                slots[k].occupied = false;
            }
        });

        // 3) Collapse: DOLocalMove to (0,0,0) - tween in local space to avoid world-position glitches
        Sequence collapse = DOTween.Sequence();
        foreach (var (block, fromSlot, toSlot) in moveList)
        {
            collapse.Join(block.transform
                .DOLocalMove(Vector3.zero, 0.1f)
                .SetEase(Ease.InOutQuad));
        }

        // NOTE: Do NOT shift blocksInFlight indices. The collapse moves block CONTENT left,
        // but slot indices stay fixed. The rightmost 3 slots (i+3 onward) are now empty.
        // In-flight blocks targeting those slots should still go there.

        // 4) Append collapse tween block (0.5s if any moved)
        seq.Append(collapse);
        return seq;
    }

    return DOTween.Sequence(); // completes immediately
}

public static void PauseGame()
{
    isPaused = true;
}

public static void ResumeGame()
{
    isPaused = false;
}

public static void StartLevel()
{
    LevelGenerator.Instance().StartLevel();
}

public static void ResetLevel()
{
    
}

public static void DestroyLevel()
{
    Object.Destroy(levelParent);
}

public static void WinLevel()
{
    Debug.Log("Level Won!");
    DestroyLevel();
    level++;
    isPaused = true;
    EventManager.Instance().OnLevelWon();
}

public static void LoseLevel()
{
    Debug.Log("Level Lost!");
    DestroyLevel();
    isPaused = true;
    EventManager.Instance().OnLevelLost();
}
}