using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }  // Singleton reference
    
    public GameObject cameraPrefab; // Assign in Inspector
    private GameObject selectedCar;
    
    public GameObject SelectedCar => selectedCar; // Public property to get the selected car
    public GameObject CameraInstance { get; private set; } // Public property to get the camera

    void Awake()
    {
        // Ensure there is only one instance of the GameManager
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);  // Optional: keeps the GameManager alive across scenes
        }
        else
        {
            Destroy(gameObject); // Destroy duplicate instances
        }
    }

    void Start()
    {
        // Retrieve the car prefab name from PlayerPrefs
        string carPrefabName = PlayerPrefs.GetString("SelectedCar", "DefaultCar"); // Default fallback

        // Load the prefab from Resources
        GameObject carPrefab = Resources.Load<GameObject>("Prefabs/Cars/" + carPrefabName);
        if (carPrefab == null)
        {
            Debug.LogError("Car prefab not found: " + carPrefabName);
            return;
        }

        // Instantiate the car at a default position
        selectedCar = Instantiate(carPrefab, Vector3.zero, Quaternion.identity);

        // Spawn and configure the camera
        SetupCamera();
    }

    void SetupCamera()
    {
        if (cameraPrefab == null)
        {
            Debug.LogError("Camera Prefab is not assigned in GameManager!");
            return;
        }

        // Instantiate the camera
        CameraInstance = Instantiate(cameraPrefab);

        // Find the Cinemachine Virtual Camera component
        CinemachineVirtualCamera virtualCam = CameraInstance.GetComponentInChildren<CinemachineVirtualCamera>();
        if (virtualCam == null)
        {
            Debug.LogError("Cinemachine Virtual Camera not found in Camera Prefab!");
            return;
        }

        // Set the Cinemachine Follow and LookAt targets
        virtualCam.Follow = selectedCar.transform;
        virtualCam.LookAt = selectedCar.transform;
    }
}
