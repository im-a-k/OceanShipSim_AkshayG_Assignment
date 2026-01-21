using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[RequireComponent(typeof(Rigidbody))]
public class PhysicsShipController : MonoBehaviour
{
    // --- ENUMS & SETTINGS ---
    public enum MovementAxis { PositiveX, NegativeX }

    [Header("Movement Configuration")]
    public MovementAxis moveAxis = MovementAxis.PositiveX;

    [Header("Identification")]
    public string shipNameID = "Ship001";
    public bool showLabel = true;

    [Header("Navigation")]
    public ShipPath assignedPath;
    public float waypointReachDistance = 20f;
    [Tooltip("Distance from a waypoint where the ship starts slowing down.")]
    public float slowdownDistance = 60f; // New variable for tuning

    [Header("Speed Settings")]
    [Tooltip("Input Scale: 100 = 1 km/h.")]
    public float speedInputValue = 100f; 

    [Header("Acceleration & Turning")]
    public float accelerationRate = 2.0f; 
    public float engineTorque = 50f;
    public float turnSpeed = 2.0f;

    [Header("Stability")]
    public float maxVerticalSpeed = 1.5f;

    [Header("UI Smoothing")]
    public float speedSmoothingFactor = 2.0f; 

    [Header("Status")]
    public string status = "Anchored"; 
    public float actualSpeedKmph; 

    // Internal Variables
    private Rigidbody rb;
    private List<Buoyancy> childBuoyancyScripts;
    private bool isSimulating = false;
    private float currentRampSpeedKmph = 0f;
    private int currentPathIndex = 0;
    private bool isParking = false;
    private bool hasFinishedPath = false;
    private TextMesh labelMesh;

    // Reset Variables
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        initialPosition = transform.position;
        initialRotation = transform.rotation;

        rb.useGravity = true; 
        if (rb.mass < 500f) rb.mass = 500f;

        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (showLabel) CreateIDLabel();
        RefreshBuoyancyComponents();
    }

    void CreateIDLabel()
    {
        GameObject labelObj = new GameObject("ID_Label");
        labelObj.transform.parent = this.transform;
        labelObj.transform.localPosition = new Vector3(0, 15, 0);
        labelMesh = labelObj.AddComponent<TextMesh>();
        labelMesh.text = shipNameID;
        labelMesh.characterSize = 0.5f;
        labelMesh.fontSize = 60;
        labelMesh.anchor = TextAnchor.MiddleCenter;
        labelMesh.alignment = TextAlignment.Center;
        labelMesh.color = Color.white;
    }

    void RefreshBuoyancyComponents()
    {
        childBuoyancyScripts = GetComponentsInChildren<Buoyancy>().ToList();
    }

    void FixedUpdate()
    {
        float rawPhysicsSpeed = rb.linearVelocity.magnitude * 3.6f;
        actualSpeedKmph = Mathf.Lerp(actualSpeedKmph, rawPhysicsSpeed, Time.fixedDeltaTime * speedSmoothingFactor);

        if (!isSimulating || hasFinishedPath)
        {
            status = "Anchored";
            currentRampSpeedKmph = Mathf.MoveTowards(currentRampSpeedKmph, 0, accelerationRate * Time.fixedDeltaTime);
            
            if(rb.linearVelocity.magnitude < 1f) rb.linearDamping = 2f; 
            else rb.linearDamping = 0.5f;
            
            UpdateLabelRotation();
            return;
        }

        if (childBuoyancyScripts == null || childBuoyancyScripts.Count == 0) RefreshBuoyancyComponents();
        bool isInWater = false;
        if (childBuoyancyScripts != null)
        {
            foreach (var b in childBuoyancyScripts)
            {
                if (b.GetNormalizedHeightOfSphereBelowSurface() > 0.05f) 
                {
                    isInWater = true;
                    break;
                }
            }
        }

        if (isInWater)
        {
            MoveAlongPath();
            status = isParking ? "Anchoring" : "Cruising";
            rb.linearDamping = 0.05f;
        }
        else
        {
            status = "Airborne";
        }

        if (rb.linearVelocity.y > maxVerticalSpeed)
        {
            Vector3 clampedVel = rb.linearVelocity;
            clampedVel.y = maxVerticalSpeed;
            rb.linearVelocity = clampedVel;
        }

        UpdateLabelRotation();
    }

    void UpdateLabelRotation()
    {
        if (labelMesh != null && Camera.main != null)
        {
            labelMesh.transform.rotation = Camera.main.transform.rotation;
        }
    }

    void MoveAlongPath()
    {
        if (assignedPath == null || assignedPath.waypoints.Count == 0) return;

        // --- 1. SETUP TARGET ---
        Transform targetWaypoint = assignedPath.waypoints[currentPathIndex];
        float distance = Vector3.Distance(transform.position, targetWaypoint.position);
        
        Vector3 myForwardVector = (moveAxis == MovementAxis.PositiveX) ? transform.right : -transform.right;
        Vector3 toTarget = targetWaypoint.position - transform.position;
        float dot = Vector3.Dot(myForwardVector, toTarget.normalized);

        // --- 2. WAYPOINT SWITCHING ---
        if (distance < waypointReachDistance || (distance < 50f && dot < 0))
        {
            currentPathIndex++;
            if (currentPathIndex >= assignedPath.waypoints.Count)
            {
                hasFinishedPath = true;
                return;
            }
        }
        
        isParking = (currentPathIndex == assignedPath.waypoints.Count - 1);

        // --- 3. STEERING ---
        Vector3 directionToTarget = (targetWaypoint.position - transform.position).normalized;
        directionToTarget.y = 0; 

        if (directionToTarget != Vector3.zero)
        {
            Quaternion lookRot = Quaternion.LookRotation(directionToTarget);
            Quaternion finalRot;

            if (moveAxis == MovementAxis.PositiveX)
                finalRot = lookRot * Quaternion.Euler(0, -90, 0);
            else 
                finalRot = lookRot * Quaternion.Euler(0, 90, 0);

            rb.MoveRotation(Quaternion.Slerp(rb.rotation, finalRot, turnSpeed * Time.fixedDeltaTime));
        }

        // --- 4. SPEED CONTROL (UPDATED) ---
        float maxGoalKmph = speedInputValue / 100f;

        // Logic A: Approaching FINAL waypoint (Parking) -> Reduce by 50%
        if (isParking && distance < slowdownDistance)
        {
            maxGoalKmph = maxGoalKmph * 0.1f; // 50% speed
        }
        // Logic B: Approaching NORMAL waypoint (Turning) -> Reduce by 30%
        else if (!isParking && distance < slowdownDistance)
        {
            maxGoalKmph = maxGoalKmph * 0.8f; // 70% speed (30% reduction)
        }

        // Apply Speed Ramp
        currentRampSpeedKmph = Mathf.MoveTowards(currentRampSpeedKmph, maxGoalKmph, accelerationRate * Time.fixedDeltaTime);
        float targetMps = currentRampSpeedKmph / 3.6f;

        // --- 5. APPLY FORCE ---
        Vector3 targetVelocity = myForwardVector * targetMps;
        targetVelocity.y = rb.linearVelocity.y; 
        
        Vector3 velocityError = targetVelocity - rb.linearVelocity;
        velocityError.y = 0; 

        rb.AddForce(velocityError * engineTorque, ForceMode.Acceleration);
    }

    public void ToggleSimulation(bool state)
    {
        isSimulating = state;
        
        if (state)
        {
            hasFinishedPath = false;
            currentPathIndex = 0;
            currentRampSpeedKmph = 0;
            rb.linearDamping = 0.05f; 
        }
        else
        {
            transform.position = initialPosition;
            transform.rotation = initialRotation;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            hasFinishedPath = false;
            currentPathIndex = 0;
            currentRampSpeedKmph = 0;
            status = "Anchored";
            actualSpeedKmph = 0f;
        }
    }
}