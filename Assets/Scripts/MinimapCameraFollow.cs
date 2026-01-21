using UnityEngine;

public class MinimapCameraFollow : MonoBehaviour
{
    [Header("Targeting")]
    public Transform target; // The ship to follow

    [Header("Settings")]
    [Tooltip("How high the camera is above the ship.")]
    public float height = 200f;
    
    [Tooltip("Pushes the camera ahead on the X-axis.")]
    public float xOffset = 350f; // New Offset Variable

    [Tooltip("Smoothness of the follow movement.")]
    public float smoothSpeed = 10f;

    void LateUpdate()
    {
        if (target == null) return;

        // 1. Calculate Target Position 
        // We add 'xOffset' to the target's X position to keep the camera ahead.
        Vector3 desiredPosition = new Vector3(target.position.x + xOffset, height, target.position.z);

        // 2. Smoothly Move towards that offset position
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;

        // 3. FORCE ROTATION (X: 90, Y: -90, Z: 0)
        transform.rotation = Quaternion.Euler(90f, -90f, 0f);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        
        // OPTIONAL: Snap immediately to the new target so we don't see the camera fly across the map
        if (target != null)
        {
            Vector3 startPos = new Vector3(target.position.x + xOffset, height, target.position.z);
            transform.position = startPos;
        }
    }
}