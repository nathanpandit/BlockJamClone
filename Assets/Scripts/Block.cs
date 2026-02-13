using UnityEngine;

public class Block : MonoBehaviour
{
    private BoxCollider2D collider;
    public BlockColor color;
    void Awake()
    {
        collider = GetComponent<BoxCollider2D>();
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
