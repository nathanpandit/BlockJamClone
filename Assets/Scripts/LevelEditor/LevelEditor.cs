using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEditor;

public class LevelEditor : Singleton<LevelEditor>
{
    [Header("Map Settings")]
    public Vector2Int mapSize;
    
    [Header("Editor Settings")]
    public PaintMode paintMode = PaintMode.Tile;
    public BlockColor selectedColor = BlockColor.Red;
    
    [Header("Level Settings")]
    public int level = 1;
    [Range(3, 100)]
    public int numberOfSlots = 3;
    
    [Header("Prefabs")]
    public Transform tileParent;
    public Tile tilePrefab;
    
    [Header("Colors")]
    public Color defaultTileColor = Color.white;
    
    private LevelData levelData = new LevelData();
    private float scroll;
    
    public Dictionary<BlockColor, Color> colorDict = new Dictionary<BlockColor, Color>
    {
        {BlockColor.Red, new Color32(255, 0, 0, 255)},
        {BlockColor.Orange, new Color32(255, 165, 0, 255)},
        {BlockColor.Blue, new Color32(60, 136, 170, 255)},
        {BlockColor.Purple, new Color32(160, 32, 240, 255)},
        {BlockColor.Green, Color.green},
        {BlockColor.Yellow, Color.yellow}
    };

    private void Start()
    {
        GenerateMap();
    }
    
    private void Update()
    {
        scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll != 0f)
        {
            // Zoom in/out for 2D camera
            Camera.main.orthographicSize = Mathf.Clamp(Camera.main.orthographicSize - scroll * 2f, 1f, 20f);
        }

        // Left click - Place/Paint
        if (Input.GetMouseButton(0) && !IsPointerOverUIObject())
        {
            HandleLeftClick();
        }
        // Right click - Erase
        else if (Input.GetMouseButton(1) && !IsPointerOverUIObject())
        {
            HandleRightClick();
        }

        // Keyboard shortcuts
        if (Input.GetKeyDown(KeyCode.S))
        {
            SaveData();
        }
        else if (Input.GetKeyDown(KeyCode.L))
        {
            LoadLevel();
        }
        else if (Input.GetKeyDown(KeyCode.R))
        {
            ResetLevel();
        }
        
        // Color selection with number keys (1-6)
        int key;
        if (int.TryParse(Input.inputString, out key) && key >= 1 && key <= 6)
        {
            selectedColor = (BlockColor)(key - 1);
        }
    }
    
    private void HandleLeftClick()
    {
        // Convert mouse position to world coordinates (2D)
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f; // Ensure z is 0 for 2D
        
        // Try to find a tile at this position using 2D raycast
        RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero, 0.1f);
        
        if (hit.collider != null)
        {
            Tile tile = hit.collider.GetComponent<Tile>();
            if (tile != null)
            {
                if (paintMode == PaintMode.Block)
                {
                    // Paint block color on existing tile
                    PaintTile(tile);
                }
                return;
            }
        }
        
        // If no tile hit, try to place a new tile (Tile mode only)
        if (paintMode == PaintMode.Tile)
        {
            int finalX = Mathf.RoundToInt(mouseWorldPos.x);
            int finalY = Mathf.RoundToInt(mouseWorldPos.y);
            Vector2Int gridPos = new Vector2Int(finalX, finalY);
            
            // Check bounds and if tile already exists
            if (IsValidPosition(gridPos) && !levelData.tileData.Exists(x => x.position == gridPos))
            {
                CreateTile(gridPos);
            }
        }
    }
    
    private void HandleRightClick()
    {
        // Convert mouse position to world coordinates (2D)
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f; // Ensure z is 0 for 2D
        
        // Try to find a tile at this position using 2D raycast
        RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero, 0.1f);
        
        if (hit.collider != null)
        {
            Tile tile = hit.collider.GetComponent<Tile>();
            if (tile != null)
            {
                if (paintMode == PaintMode.Tile)
                {
                    // Delete tile
                    DeleteTile(tile);
                }
                else if (paintMode == PaintMode.Block)
                {
                    // Reset block color
                    ResetBlockColor(tile);
                }
            }
        }
    }
    
    private void CreateTile(Vector2Int position)
    {
        Tile newTile = Instantiate(tilePrefab, new Vector3(position.x, position.y, 0f), Quaternion.identity, tileParent);
        newTile.Initialize(position);
        newTile.SetColor(defaultTileColor);
        
        TileData tileData = new TileData();
        tileData.position = position;
        levelData.tileData.Add(tileData);
    }
    
    private void DeleteTile(Tile tile)
    {
        Vector2Int pos = tile.position;
        
        // Remove from level data
        levelData.tileData.RemoveAll(x => x.position == pos);
        levelData.blockData.RemoveAll(x => x.position == pos);
        
        // Destroy visual tile
        Destroy(tile.gameObject);
    }
    
    private void PaintTile(Tile tile)
    {
        Vector2Int pos = tile.position;
        
        // Update or create block data
        BlockData existingBlock = levelData.blockData.FirstOrDefault(x => x.position == pos);
        if (existingBlock != null)
        {
            existingBlock.color = selectedColor;
        }
        else
        {
            BlockData newBlock = new BlockData();
            newBlock.position = pos;
            newBlock.color = selectedColor;
            levelData.blockData.Add(newBlock);
        }
        
        // Update visual
        tile.SetColor(colorDict[selectedColor]);
    }
    
    private void ResetBlockColor(Tile tile)
    {
        Vector2Int pos = tile.position;
        
        // Remove block data (or set to default)
        levelData.blockData.RemoveAll(x => x.position == pos);
        
        // Reset visual to default
        tile.SetColor(defaultTileColor);
    }
    
    private bool IsValidPosition(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < mapSize.x && pos.y >= 0 && pos.y < mapSize.y;
    }
    
    private void GenerateMap()
    {
        if (tileParent) Destroy(tileParent.gameObject);
        tileParent = new GameObject("TileParent").transform;
        
        // Only reset levelData if it's empty or we're starting fresh
        bool isStartingFresh = (levelData == null || levelData.tileData == null || levelData.tileData.Count == 0);
        
        if (isStartingFresh)
        {
            levelData = new LevelData()
            {
                tileData = new List<TileData>(),
                blockData = new List<BlockData>(),
                mapSize = mapSize,
                numberOfSlots = numberOfSlots
            };
            
            // Create tile data for the entire map
            for (int x = 0; x < mapSize.x; x++)
            {
                for (int y = 0; y < mapSize.y; y++)
                {
                    TileData tileData = new TileData();
                    tileData.position = new Vector2Int(x, y);
                    levelData.tileData.Add(tileData);
                }
            }
        }
        
        // Ensure mapSize and numberOfSlots are synced
        levelData.mapSize = mapSize;
        levelData.numberOfSlots = numberOfSlots;
        
        // Create visual tiles for all tiles in levelData
        foreach (var tileData in levelData.tileData)
        {
            Tile newTile = Instantiate(tilePrefab, new Vector3(tileData.position.x, tileData.position.y, 0f), Quaternion.identity, tileParent);
            newTile.Initialize(tileData.position);
            
            // Check if this tile has a block color
            BlockData blockData = levelData.blockData.FirstOrDefault(x => x.position == tileData.position);
            if (blockData != null)
            {
                newTile.SetColor(colorDict[blockData.color]);
            }
            else
            {
                newTile.SetColor(defaultTileColor);
            }
        }
        
        // Setup camera for 2D (orthographic, positioned at z = -10 looking forward)
        Vector3 cameraCenter = new Vector3((float)mapSize.x / 2 - 0.5f, (float)mapSize.y / 2 - 0.5f, -10f);
        Camera.main.transform.position = cameraCenter;
        Camera.main.orthographicSize = Mathf.Max((float)mapSize.x / 2, (float)mapSize.y / 2) * 1.2f;
    }
    
    public void SaveData()
    {
        levelData.mapSize = mapSize;
        levelData.numberOfSlots = numberOfSlots;
        
        string saveData = JsonUtility.ToJson(levelData, true);
        string filePath = Application.dataPath + $"/Resources/Levels/Level_{level}.json";
        
        // Ensure directory exists
        string directory = System.IO.Path.GetDirectoryName(filePath);
        if (!System.IO.Directory.Exists(directory))
        {
            System.IO.Directory.CreateDirectory(directory);
        }
        
        System.IO.File.WriteAllText(filePath, saveData);
        Debug.Log($"Level {level} saved:\n{saveData}");

        #if UNITY_EDITOR
        AssetDatabase.Refresh();
        #endif
    }

    public void LoadLevel()
    {
        TextAsset jsonFile = Resources.Load<TextAsset>($"Levels/Level_{level}");
        if (!jsonFile)
        {
            Debug.Log("Creating new level...");
            // Reset to empty level
            levelData = new LevelData()
            {
                tileData = new List<TileData>(),
                blockData = new List<BlockData>(),
                mapSize = mapSize,
                numberOfSlots = numberOfSlots
            };
            GenerateMap();
            Debug.Log("New level generated!");
        }
        else
        {
            // Load the level data from JSON
            levelData = JsonUtility.FromJson<LevelData>(jsonFile.text);
            if (levelData == null)
            {
                Debug.LogError("Failed to parse level data!");
                return;
            }
            
            // Update inspector values from loaded data
            mapSize = levelData.mapSize;
            numberOfSlots = levelData.numberOfSlots;
            
            // Ensure lists are initialized
            if (levelData.tileData == null) levelData.tileData = new List<TileData>();
            if (levelData.blockData == null) levelData.blockData = new List<BlockData>();
            
            // Generate map with loaded data (this will create the visual tiles)
            GenerateMap();
            
            Debug.Log($"Level {level} loaded:\n{jsonFile.text}");
        }
    }

    public void ResetLevel()
    {
        // Reset to empty level
        levelData = new LevelData()
        {
            tileData = new List<TileData>(),
            blockData = new List<BlockData>(),
            mapSize = mapSize,
            numberOfSlots = numberOfSlots
        };
        GenerateMap();
    }
    
    private bool IsPointerOverUIObject() 
    {
        if (EventSystem.current == null)
        {
            return false;
        }
        PointerEventData eventDataCurrentPosition = new PointerEventData(EventSystem.current);
        eventDataCurrentPosition.position = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventDataCurrentPosition, results);
        return results.Count > 0;
    }
}
