using UnityEngine;
using TMPro; 
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement; 

public class ShipUIManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_Dropdown shipDropdown;
    public TMP_Text idText;
    public TMP_Text speedText;
    public TMP_Text statusText;
    
    [Header("Simulation Controls")]
    public Button toggleButton; // Start / Reset Button
    public TMP_Text buttonLabel;
    
    // --- NEW: Pause References ---
    public Button pauseButton;      // Drag your new Pause Button here
    public TMP_Text pauseButtonLabel; // Drag the Text inside the Pause Button here

    [Header("Camera References")]
    public OrbitShipCamera mainCameraScript;
    public MinimapCameraFollow minimapCameraScript;

    [Header("Settings")]
    public string defaultShipID = "Ship001";

    // Internal State
    private List<PhysicsShipController> allShips;
    private PhysicsShipController currentSelectedShip;
    private bool isSimulationRunning = false;
    private bool isPaused = false; // Track pause state

    void Start()
    {
        // 1. Find ships
        allShips = FindObjectsOfType<PhysicsShipController>().ToList();
        allShips = allShips.OrderBy(s => s.shipNameID).ToList();

        // 2. Setup UI
        PopulateDropdown();
        shipDropdown.onValueChanged.AddListener(OnDropdownChanged);

        // Setup Main Start/Reset Button
        if (toggleButton != null)
        {
            toggleButton.onClick.RemoveAllListeners();
            toggleButton.onClick.AddListener(HandleToggleButton);
        }

        // --- NEW: Setup Pause Button ---
        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(HandlePauseToggle);
            // Initially disable pause button until simulation starts
            pauseButton.interactable = false; 
        }

        // 3. Default state is STOPPED
        UpdateUIState();

        // 4. Select Default
        SelectDefaultShip();
    }

    void Update()
    {
        if (currentSelectedShip != null)
        {
            if(idText) idText.text = $"ID: {currentSelectedShip.shipNameID}";
            
            // If paused, show 0 speed or indicate paused visually
            float displaySpeed = isPaused ? 0f : currentSelectedShip.actualSpeedKmph;
            if(speedText) speedText.text = $"Speed: {displaySpeed:F1} km/h";

            // Update Status text
            if(statusText) 
            {
                string statusStr = currentSelectedShip.status;
                
                if(isPaused) statusStr = "PAUSED"; // Override status text if paused
                else if(!isSimulationRunning) statusStr = "STANDBY";

                statusText.text = $"Status: {statusStr}";
            }
        }
    }

    // --- BUTTON LOGIC ---
    void HandleToggleButton()
    {
        if (isSimulationRunning)
        {
            // STOP CLICKED -> RELOAD SCENE (Complete Reset)
            
            // CRITICAL FIX: Always unpause time before reloading scene, 
            // otherwise the reloaded scene starts frozen.
            Time.timeScale = 1f; 

            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        else
        {
            // START CLICKED -> Start moving ships
            isSimulationRunning = true;
            isPaused = false;
            Time.timeScale = 1f; // Ensure normal speed on start

            UpdateUIState();

            foreach (var ship in allShips)
            {
                ship.ToggleSimulation(true);
            }
        }
    }

    // --- NEW: PAUSE LOGIC ---
    void HandlePauseToggle()
    {
        if (!isSimulationRunning) return;

        isPaused = !isPaused;

        if (isPaused)
        {
            Time.timeScale = 0f; // Freezes Physics and FixedUpdate
        }
        else
        {
            Time.timeScale = 1f; // Resumes normal time
        }

        UpdateUIState();
    }

    void UpdateUIState()
    {
        // Update Start/Stop Button
        if (buttonLabel != null)
            buttonLabel.text = isSimulationRunning ? "STOP SIMULATION (RESET)" : "START SIMULATION";

        // Update Pause Button
        if (pauseButton != null)
        {
            // Only allow pausing if the simulation is actually running
            pauseButton.interactable = isSimulationRunning;

            if (pauseButtonLabel != null)
            {
                pauseButtonLabel.text = isPaused ? "RESUME" : "PAUSE";
            }
        }
    }

    // --- DROPDOWN LOGIC ---
    void PopulateDropdown()
    {
        shipDropdown.ClearOptions();
        List<string> options = new List<string>();
        foreach (var ship in allShips)
        {
            options.Add(ship.shipNameID);
        }
        shipDropdown.AddOptions(options);
    }

    void SelectDefaultShip()
    {
        int targetIndex = 0;
        for (int i = 0; i < allShips.Count; i++)
        {
            if (allShips[i].shipNameID == defaultShipID)
            {
                targetIndex = i;
                break;
            }
        }
        shipDropdown.value = targetIndex;
        OnDropdownChanged(targetIndex); 
    }

    public void OnDropdownChanged(int index)
    {
        if (index < 0 || index >= allShips.Count) return;

        currentSelectedShip = allShips[index];

        if (mainCameraScript != null)
            mainCameraScript.SetTarget(currentSelectedShip.transform);
            
        if (minimapCameraScript != null)
            minimapCameraScript.SetTarget(currentSelectedShip.transform);
    }
}