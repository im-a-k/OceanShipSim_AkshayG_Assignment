using UnityEngine;

public class OrbitShipCamera : MonoBehaviour
{
    [Header("Targeting")]
    public Transform target;
    [Tooltip("How far the camera stays from the ship center.")]
    public float distance = 30f;
    public Vector3 targetOffset = new Vector3(0, 5, 0); // Focus slightly above the water

    [Header("Rotation Settings")]
    public float rotationSpeed = 5.0f;
    public float minYAngle = 5f;   // Don't go below water
    public float maxYAngle = 80f;  // Don't go directly overhead (gimbal lock prev)

    [Header("Zoom Settings")]
    public float minFOV = 20f;
    public float maxFOV = 90f;
    public float zoomSensitivity = 10f;

    // Internal angles
    private float currentX = 0f;
    private float currentY = 20f; // Start looking slightly down
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        
        // Initialize angles based on current camera rotation if needed, 
        // or just start at a default angle behind the ship.
        Vector3 angles = transform.eulerAngles;
        currentX = angles.y;
        currentY = angles.x;
    }

    void LateUpdate()
    {
        if (target == null) return;

        HandleInput();

        // 1. Calculate Rotation
        // We create a rotation based on Mouse X (Horizontal) and Mouse Y (Vertical)
        Quaternion rotation = Quaternion.Euler(currentY, currentX, 0);

        // 2. Calculate Position
        // Position = Target + Offset - (Rotation * Distance away)
        // This math effectively "orbits" the position around the target
        Vector3 negDistance = new Vector3(0.0f, 0.0f, -distance);
        Vector3 position = rotation * negDistance + (target.position + targetOffset);

        transform.rotation = rotation;
        transform.position = position;
    }

    void HandleInput()
    {
        // ROTATION: Only rotate if Right Mouse Button is held
        // (This allows you to use the mouse for UI without spinning the camera)
        if (Input.GetMouseButton(1)) 
        {
            currentX += Input.GetAxis("Mouse X") * rotationSpeed;
            currentY -= Input.GetAxis("Mouse Y") * rotationSpeed;

            // Clamp vertical look so we don't flip upside down or go underwater
            currentY = Mathf.Clamp(currentY, minYAngle, maxYAngle);
        }

        // ZOOM: Change Field of View
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            cam.fieldOfView -= scroll * zoomSensitivity;
            cam.fieldOfView = Mathf.Clamp(cam.fieldOfView, minFOV, maxFOV);
        }
    }

    // Function for the UI to call
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }
}