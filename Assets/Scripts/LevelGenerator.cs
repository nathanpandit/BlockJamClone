using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Tilemaps;
using UnityEngine;

public class LevelGenerator : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject gridPrefab;
    public GameObject blockPrefab;
    public GameObject slotPrefab;
    
    [Header("Level Parent")]
    public GameObject levelParent;
    
    [Header("Camera Manager")]
    public CameraManager cameraManager;
    
    private LevelData levelData;
    
    private Dictionary<BlockColor, Color> colorDict = new Dictionary<BlockColor, Color>
    {
        {BlockColor.Red, new Color32(255, 0, 0, 255)},
        {BlockColor.Orange, new Color32(255, 165, 0, 255)},
        {BlockColor.Blue, new Color32(60, 136, 170, 255)},
        {BlockColor.Purple, new Color32(160, 32, 240, 255)},
        {BlockColor.Green, Color.green},
        {BlockColor.Yellow, Color.yellow}
    };
    
    public void Start()
    {
        ReadLevelData();
        GenerateLevel();
    }
    
    private void ReadLevelData()
    {
        // First try to read from GameManager
        levelData = GameManager.CurrentLevelData;
        
        // If not set, try to load from file
        if (levelData == null)
        {
            int levelIndex = GameManager.CurrentLevelNumber;
            TextAsset jsonFile = Resources.Load<TextAsset>($"Levels/Level_{levelIndex}");
            
            if (jsonFile != null)
            {
                levelData = JsonUtility.FromJson<LevelData>(jsonFile.text);
                GameManager.CurrentLevelData = levelData; // Cache it in GameManager
            }
            else
            {
                Debug.LogError($"Level data is null and could not load Level_{levelIndex} from Resources!");
                return;
            }
        }
    }
    
    private void GenerateLevel()
    {
        if (levelData == null) return;
        
        // Clean up existing level if it exists
        if (levelParent != null)
        {
            Destroy(levelParent);
        }

        levelParent = new GameObject("Level");
        GameManager.gridGraph = new GridGraph();

        // Create grid parent
        GameObject gridParent = new GameObject("Grids");
        gridParent.transform.SetParent(levelParent.transform);
        
        // Place GRID objects according to tile data
        foreach (var tileData in levelData.tileData)
        {
            Vector3 gridPosition = new Vector3(tileData.position.x, tileData.position.y, 0f);
            GameObject grid = Instantiate(gridPrefab, gridPosition, Quaternion.identity, gridParent.transform);
            grid.name = $"Grid_{tileData.position.x}_{tileData.position.y}";
            grid.GetComponent<Grid>().x = (int)gridPosition.x;
            grid.GetComponent<Grid>().y = (int)gridPosition.y;
            GameManager.gridGraph.AddVertex(grid.GetComponent<Grid>());
            // Check if this tile has a block
            BlockData blockData = levelData.blockData.FirstOrDefault(x => x.position == tileData.position);
            if (blockData != null)
            {
                // Add BLOCK object on the grid
                GameObject block = Instantiate(blockPrefab, gridPosition, Quaternion.identity, grid.transform);
                grid.GetComponent<Grid>().occupied = true; // Mark grid as occupied

                // Paint the block with the appropriate color
                SpriteRenderer blockRenderer = block.GetComponent<SpriteRenderer>();
                if (blockRenderer != null && colorDict.ContainsKey(blockData.color))
                {
                    blockRenderer.color = colorDict[blockData.color];
                    block.GetComponent<Block>().color = blockData.color;
                }
            }
        }
        
        // Create slots parent
        GameObject slotParent = new GameObject("Slots");
        slotParent.transform.SetParent(levelParent.transform);
        
        // Instantiate slots (will be repositioned by CameraManager)
        SpawnSlots(slotParent.transform);
        
        // Adjust camera to fit all grids and slots
        if (cameraManager != null)
        {
            cameraManager.AdjustCamera();
        }
        else
        {
            // Try to find CameraManager if not assigned
            CameraManager foundManager = FindObjectOfType<CameraManager>();
            if (foundManager != null)
            {
                foundManager.AdjustCamera();
            }
            else
            {
                Debug.LogWarning("CameraManager not found! Camera will not be adjusted.");
            }
        }

        GameManager.levelParent = levelParent;
    }
    
    private void SpawnSlots(Transform parent)
    {
        if (levelData == null || slotPrefab == null) return;
        
        int numberOfSlots = levelData.numberOfSlots;
        
        // Calculate spacing between slots (assuming 1 unit spacing)
        float slotSpacing = 1f;
        float totalWidth = (numberOfSlots - 1) * slotSpacing;
        float startX = -totalWidth / 2f; // Start from center (0,0) temporarily
        
        // Instantiate slots at temporary positions (will be repositioned by CameraManager)
        for (int i = 0; i < numberOfSlots; i++)
        {
            float slotX = startX + i * slotSpacing;
            Vector3 slotPosition = new Vector3(slotX, 0f, 0f); // Temporary position
            GameObject newSlot = Instantiate(slotPrefab, slotPosition, Quaternion.identity, parent);
            newSlot.name = $"Slot_{i}";
            newSlot.GetComponent<Slot>().occupied = false;
            newSlot.GetComponent<Slot>().currentBlock = null;
            GameManager.slots.Add(newSlot.GetComponent<Slot>());
        }
    }
}
