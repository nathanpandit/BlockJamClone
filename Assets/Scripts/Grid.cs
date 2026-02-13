using System;
using UnityEngine;

public class Grid : MonoBehaviour
{
    public int x, y;
    public bool occupied;
    public bool isExit;
    
    public override bool Equals(object obj)
    {
        if (obj is Grid other)
        {
            return x == other.x && y == other.y;
        }
        return false;
    }
    
    public override int GetHashCode()
    {
        return HashCode.Combine(x, y);
    }

    public override string ToString()
    {
        return $"({x}, {y})";
    }
}
