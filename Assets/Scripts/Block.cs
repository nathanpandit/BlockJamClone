using DG.Tweening;
using UnityEngine;

public class Block : MonoBehaviour
{
    private BoxCollider2D collider;
    public BlockColor color;

    /// <summary>
    /// Returns true when this block's transform is being animated (moving to slot, rearranging, etc.)
    /// </summary>
    public bool isMoving => DOTween.IsTweening(transform);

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
