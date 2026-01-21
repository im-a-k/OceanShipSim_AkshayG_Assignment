using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

[RequireComponent(typeof(Rigidbody))]
public class BuoyancyBalancer : MonoBehaviour
{
    [Header("Water Settings")]
    public WaterSurface targetSurface;

    [Header("Balance Configuration")]
    [Tooltip("Add points here to represent the hull shape (e.g., Bow, Stern, Port, Starboard).")]
    public List<Vector3> buoyancyOffsets = new List<Vector3>() 
    { 
        new Vector3(0, 0, 5),  // Bow
        new Vector3(0, 0, -5), // Stern
        new Vector3(2, 0, 0),  // Right
        new Vector3(-2, 0, 0)  // Left
    };

    [Header("Buoyancy Settings (Applies to all points)")]
    public float sphereRadius = 0.5f;
    public float dragMultiplier = 1f;
    public float surfaceTension = 5f;

    // Internal list to keep track of created floaters
    private List<GameObject> floaters = new List<GameObject>();

    void Start()
    {
        if (targetSurface == null)
        {
            Debug.LogError("BuoyancyBalancer: Please assign a Water Surface.");
            return;
        }

        CreateVirtualFloaters();
    }

    void CreateVirtualFloaters()
    {
        Rigidbody mainShipRb = GetComponent<Rigidbody>();

        // 1. Create a container for organization
        GameObject container = new GameObject("Buoyancy_Floaters");
        container.transform.parent = this.transform;
        container.transform.localPosition = Vector3.zero;
        container.transform.localRotation = Quaternion.identity;

        // 2. Loop through offsets and create a floater for each
        foreach (Vector3 offset in buoyancyOffsets)
        {
            GameObject floater = new GameObject($"Floater_{offset}");
            floater.transform.parent = container.transform;
            floater.transform.localPosition = offset;
            
            // A. Add Rigidbody (Required by the original Buoyancy script)
            Rigidbody floaterRb = floater.AddComponent<Rigidbody>();
            floaterRb.mass = 0.1f; // Very light so it doesn't weigh down the ship
            floaterRb.linearDamping = 0f;
            floaterRb.angularDamping = 0f;
            
            // B. Add the Original Buoyancy Script
            Buoyancy buoyancyScript = floater.AddComponent<Buoyancy>();
            
            // C. Copy settings to the new script
            buoyancyScript.targetSurface = targetSurface;
            buoyancyScript.sphereRadiusApproximation = sphereRadius;
            buoyancyScript.dragMultiplier = dragMultiplier;
            buoyancyScript.surfaceTensionDamping = surfaceTension;
            // Disable debug to save performance, or enable if you want to see them
            buoyancyScript.drawDebug = false; 

            // D. Connect to Main Ship using FixedJoint
            // This transfers the buoyancy force from the floater to the main ship
            FixedJoint joint = floater.AddComponent<FixedJoint>();
            joint.connectedBody = mainShipRb;

            floaters.Add(floater);
        }
    }

    // visual aid to see where the points will be generated
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        foreach (Vector3 offset in buoyancyOffsets)
        {
            // Convert local offset to world position for drawing
            Vector3 drawPos = transform.TransformPoint(offset);
            Gizmos.DrawWireSphere(drawPos, sphereRadius);
        }
    }
}