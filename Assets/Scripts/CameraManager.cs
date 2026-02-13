using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Padding around the level content")]
    public float padding = 1f;
    
    [Tooltip("Offset from bottom of screen for slots (as fraction of screen height)")]
    [Range(0f, 0.5f)]
    public float bottomOffsetFraction = 0.1f;
    
    private Camera mainCamera;
    
    private void Awake()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            mainCamera = FindObjectOfType<Camera>();
        }
    }
    
    public void AdjustCamera()
    {
        if (mainCamera == null)
        {
            Debug.LogError("Camera not found!");
            return;
        }
        
        // Find all grids and slots
        Grid[] grids = FindObjectsOfType<Grid>();
        Slot[] slots = FindObjectsOfType<Slot>();
        
        if (grids.Length == 0)
        {
            Debug.LogWarning("No grids found!");
            return;
        }
        
        // Calculate bounds of grids only (for centering)
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;
        
        // Process grids
        foreach (Grid grid in grids)
        {
            Vector3 position = grid.transform.position;
            minX = Mathf.Min(minX, position.x);
            maxX = Mathf.Max(maxX, position.x);
            minY = Mathf.Min(minY, position.y);
            maxY = Mathf.Max(maxY, position.y);
        }

        foreach (Grid grid in grids)
        {
            if (grid.y == minY)
            {
                grid.isExit = true;
            }
        }
        
        // Calculate center point based on grids
        float centerX = (minX + maxX) / 2f;
        float centerY = (minY + maxY) / 2f;
        
        // Calculate required size for grids
        float gridWidth = maxX - minX + padding * 2f;
        float gridHeight = maxY - minY + padding * 2f;
        
        // Account for slots width (they'll be positioned at bottom)
        float slotSpacing = 1f;
        float slotsWidth = slots.Length > 0 ? (slots.Length - 1) * slotSpacing + padding * 2f : 0f;
        float width = Mathf.Max(gridWidth, slotsWidth);
        
        // Height needs to account for grids + space for slots at bottom
        // We'll add extra space at bottom for slots (will be calculated after camera positioning)
        float height = gridHeight;
        
        // Calculate aspect ratio
        float aspectRatio = (float)Screen.width / Screen.height;
        
        // Calculate orthographic size needed
        // For orthographic camera: orthographicSize represents half the vertical size
        // Horizontal size = orthographicSize * aspectRatio * 2
        float requiredOrthographicSizeForHeight = height / 2f;
        float requiredOrthographicSizeForWidth = width / (aspectRatio * 2f);
        
        // Take the larger value to ensure everything fits
        float requiredOrthographicSize = Mathf.Max(requiredOrthographicSizeForHeight, requiredOrthographicSizeForWidth);
        
        // Set initial camera position and size (based on grids)
        mainCamera.transform.position = new Vector3(centerX, centerY, mainCamera.transform.position.z);
        mainCamera.orthographicSize = requiredOrthographicSize;
        
        // Reposition slots at bottom-middle with offset
        RepositionSlots(slots);
        
        // Recalculate bounds including repositioned slots to ensure everything fits
        if (slots.Length > 0)
        {
            // Recalculate bounds including repositioned slots
            minX = float.MaxValue;
            maxX = float.MinValue;
            minY = float.MaxValue;
            maxY = float.MinValue;
            
            // Process grids
            foreach (Grid grid in grids)
            {
                Vector3 position = grid.transform.position;
                minX = Mathf.Min(minX, position.x);
                maxX = Mathf.Max(maxX, position.x);
                minY = Mathf.Min(minY, position.y);
                maxY = Mathf.Max(maxY, position.y);
            }
            
            // Process repositioned slots
            foreach (Slot slot in slots)
            {
                Vector3 position = slot.transform.position;
                minX = Mathf.Min(minX, position.x);
                maxX = Mathf.Max(maxX, position.x);
                minY = Mathf.Min(minY, position.y);
                maxY = Mathf.Max(maxY, position.y);
            }
            
            // Recalculate size
            width = maxX - minX + padding * 2f;
            height = maxY - minY + padding * 2f;
            
            // Recalculate orthographic size
            requiredOrthographicSizeForHeight = height / 2f;
            requiredOrthographicSizeForWidth = width / (aspectRatio * 2f);
            requiredOrthographicSize = Mathf.Max(requiredOrthographicSizeForHeight, requiredOrthographicSizeForWidth);
            
            // Recalculate center
            centerX = (minX + maxX) / 2f;
            centerY = (minY + maxY) / 2f;
            
            // Update camera
            mainCamera.transform.position = new Vector3(centerX, centerY, mainCamera.transform.position.z);
            mainCamera.orthographicSize = requiredOrthographicSize;
            
            // Reposition slots again with new camera position
            RepositionSlots(slots);
        }
    }
    
    private void RepositionSlots(Slot[] slots)
    {
        if (slots.Length == 0 || mainCamera == null) return;
        
        // Calculate bottom position with offset
        // Bottom of screen in world coordinates
        float bottomY = mainCamera.transform.position.y - mainCamera.orthographicSize;
        
        // Calculate offset based on screen height
        float screenHeightInWorld = mainCamera.orthographicSize * 2f;
        float offsetY = screenHeightInWorld * bottomOffsetFraction;
        
        float targetY = bottomY + offsetY;
        float centerX = mainCamera.transform.position.x;
        
        // Calculate spacing between slots
        float slotSpacing = 1f;
        float totalWidth = (slots.Length - 1) * slotSpacing;
        float startX = centerX - totalWidth / 2f;
        
        // Reposition slots
        for (int i = 0; i < slots.Length; i++)
        {
            float slotX = startX + i * slotSpacing;
            slots[i].transform.position = new Vector3(slotX, targetY, slots[i].transform.position.z);
        }
    }
}
