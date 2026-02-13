using UnityEngine;

public class Tile : MonoBehaviour
{
    public Vector2Int position { get; private set; }
    
    private Renderer tileRenderer;
    private Collider2D tileCollider;
    
    private void Awake()
    {
        tileRenderer = GetComponent<Renderer>();
        if (tileRenderer == null)
        {
            tileRenderer = GetComponentInChildren<Renderer>();
        }
        
        tileCollider = GetComponent<Collider2D>();
        if (tileCollider == null)
        {
            tileCollider = GetComponentInChildren<Collider2D>();
        }
        
        // If no collider exists, add a box collider 2D
        if (tileCollider == null)
        {
            tileCollider = gameObject.AddComponent<BoxCollider2D>();
        }
    }
    
    public void Initialize(Vector2Int pos)
    {
        position = pos;
    }
    
    public void SetColor(Color color)
    {
        if (tileRenderer != null)
        {
            if (tileRenderer.material != null)
            {
                tileRenderer.material.color = color;
            }
            else
            {
                // Create a new material if none exists
                Material newMaterial = new Material(Shader.Find("Standard"));
                newMaterial.color = color;
                tileRenderer.material = newMaterial;
            }
        }
    }
}

