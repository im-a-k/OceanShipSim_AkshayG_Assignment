using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
public class ShipPath : MonoBehaviour
{
    public Color pathColor = Color.yellow;
    public List<Transform> waypoints = new List<Transform>();
    
    // Whitelist logic (from previous request)
    public List<PhysicsShipController> allowedShips = new List<PhysicsShipController>();

    public bool IsShipAllowed(PhysicsShipController ship)
    {
        if (allowedShips.Count == 0) return true;
        return allowedShips.Contains(ship);
    }

    void Start()
    {
        SetupLineRenderer();
    }

    void SetupLineRenderer()
    {
        LineRenderer lr = GetComponent<LineRenderer>();
        lr.positionCount = waypoints.Count;
        lr.startWidth = 2f; // Thick enough to see on map
        lr.endWidth = 2f;
        
        // Material setup (Simple flat color)
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = pathColor;
        lr.endColor = pathColor;

        // Set Positions
        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] != null)
                lr.SetPosition(i, waypoints[i].position);
        }

        // Set Layer to Minimap
        int minimapLayer = LayerMask.NameToLayer("Minimap");
        if (minimapLayer != -1) gameObject.layer = minimapLayer;
    }
    
    // Keep Gizmos for Editor view
    void OnDrawGizmos() { /* ... existing gizmo code ... */ }
}