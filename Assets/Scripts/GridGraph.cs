using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using System.Linq;

public class GridGraph
{
    private Dictionary<Grid, HashSet<Grid>> adjacencyList;

    public GridGraph()
    {
        adjacencyList = new Dictionary<Grid, HashSet<Grid>>();
    }

    // Add a vertex to the graph
    public void AddVertex(Grid vertex)
    {
        if (!adjacencyList.ContainsKey(vertex))
        {
            adjacencyList[vertex] = new HashSet<Grid>();
            
            // Connect to adjacent vertices if they exist
            ConnectToAdjacentVertices(vertex);
        }
    }

    // Connect a vertex to all existing adjacent vertices
    private void ConnectToAdjacentVertices(Grid vertex)
    {
        // Check all existing vertices in the graph
        foreach (Grid existingVertex in adjacencyList.Keys)
        {
            if (existingVertex == vertex) continue;
            
            // Check if they are adjacent (differ by 1 in exactly one coordinate)
            int deltaX = Mathf.Abs(vertex.x - existingVertex.x);
            int deltaY = Mathf.Abs(vertex.y - existingVertex.y);
            
            // Adjacent if: (deltaX == 1 && deltaY == 0) OR (deltaX == 0 && deltaY == 1)
            if ((deltaX == 1 && deltaY == 0) || (deltaX == 0 && deltaY == 1))
            {
                // Add bidirectional edge
                adjacencyList[vertex].Add(existingVertex);
                adjacencyList[existingVertex].Add(vertex);
            }
        }
    }

    // Get all neighbors of a vertex
    public HashSet<Grid> GetNeighbors(Grid vertex)
    {
        if (adjacencyList.ContainsKey(vertex))
        {
            return adjacencyList[vertex];
        }
        return new HashSet<Grid>();
    }

    // Check if a vertex exists
    public bool HasVertex(Grid vertex)
    {
        return adjacencyList.ContainsKey(vertex);
    }

    // Get all vertices in the graph
    public IEnumerable<Grid> GetAllVertices()
    {
        return adjacencyList.Keys;
    }

    // Dijkstra's algorithm to find shortest path to any exit
    public List<Grid> FindPathToExit(Grid start)
{
    // Dictionary to store the shortest distance to each grid
    Dictionary<Grid, float> distances = new Dictionary<Grid, float>();
    // Dictionary to store the previous grid in the optimal path
    Dictionary<Grid, Grid> previous = new Dictionary<Grid, Grid>();
    // Priority queue (using List for simplicity)
    List<Grid> unvisited = new List<Grid>();

    // Initialize distances
    foreach (Grid vertex in adjacencyList.Keys)
    {
        distances[vertex] = float.PositiveInfinity;
        previous[vertex] = null;
        unvisited.Add(vertex);
    }
    distances[start] = 0;

    while (unvisited.Count > 0)
    {
        // Find vertex with minimum distance
        Grid current = null;
        float minDistance = float.PositiveInfinity;
        foreach (Grid vertex in unvisited)
        {
            if (distances[vertex] < minDistance)
            {
                minDistance = distances[vertex];
                current = vertex;
            }
        }

        if (current == null || float.IsPositiveInfinity(distances[current]))
        {
            break; // No path found
        }

        // If we reached an UNOCCUPIED exit grid, reconstruct the path
        if (current.isExit && !current.occupied)
        {
            return ReconstructPath(previous, current);
        }

        unvisited.Remove(current);

        // Check all neighbors
        foreach (Grid neighbor in GetNeighbors(current))
        {
            if (!unvisited.Contains(neighbor))
            {
                continue;
            }

            // Skip occupied neighbors (can't move TO occupied grids)
            // BUT we can move FROM occupied grids (like the start)
            if (neighbor.occupied)
            {
                continue;
            }

            // Calculate new distance (all edges have weight 1)
            float altDistance = distances[current] + 1;

            if (altDistance < distances[neighbor])
            {
                distances[neighbor] = altDistance;
                previous[neighbor] = current;
            }
        }
    }

    // No path found
    return null;
}


private List<Grid> ReconstructPath(Dictionary<Grid, Grid> previous, Grid end)
    {
        List<Grid> path = new List<Grid>();
        Grid current = end;

        while (current != null)
        {
            path.Add(current);
            current = previous[current];
        }

        path.Reverse(); // Reverse to get path from start to end
        return path;
    }

    // Print the graph (for debugging)
    public void PrintGraph()
    {
        foreach (var kvp in adjacencyList)
        {
            Debug.Log($"Vertex {kvp.Key}: Connected to [{string.Join(", ", kvp.Value)}]");
        }
    }
}