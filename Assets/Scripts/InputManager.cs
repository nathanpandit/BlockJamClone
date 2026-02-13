using UnityEngine;

public class InputManager : Singleton<InputManager>
{
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log("Mouse is hit!");
    
            Vector2 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);
    
            if (hit.collider != null)
            {
                Debug.Log("Raycast hit: " + hit.transform.name);
                Block block = hit.transform.gameObject.GetComponent<Block>();
                if (block != null)
                {
                    GameManager.performBlockMovement(block);
                }
            }
        }
    }
}
