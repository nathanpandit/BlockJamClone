using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class LevelData
{
    public List<TileData> tileData = new List<TileData>();
    public List<BlockData> blockData = new List<BlockData>();
    public Vector2Int mapSize;
    public int numberOfSlots;
}

[System.Serializable]
public class TileData
{
    public Vector2Int position;
}

[System.Serializable]
public class BlockData
{
    public Vector2Int position;
    public BlockColor color;
}