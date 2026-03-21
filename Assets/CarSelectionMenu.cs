using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class CarSelectionMenu : MonoBehaviour
{
    [Header("Carousel Settings")]
    public float itemSpacing = 300f;
    public float moveSpeed = 10f;
    public Transform carPrefabsParent;

    [Header("Events")]
    public UnityEvent<int> onCarChange;  // Event that passes the selected index

    private int currentIndex = 0;
    private Vector3 targetPosition;
    private List<string> carNames = new List<string>();  // Stores car prefab names

    void Start()
    {
        targetPosition = carPrefabsParent.localPosition;
        InitializeSelectionItems();
        LoadSelectedCar();
    }

    private void Update()
    {
        carPrefabsParent.localPosition = Vector3.Lerp(carPrefabsParent.localPosition, targetPosition, Time.deltaTime * moveSpeed);
    }

    private void InitializeSelectionItems()
    {
        carNames.Clear(); // Clear previous names

        // Load all car prefabs from Resources
        GameObject[] carPrefabs = Resources.LoadAll<GameObject>("Prefabs/Cars");

        if (carPrefabs.Length == 0)
        {
            Debug.LogError("No car prefabs found in Resources/Prefabs/Cars/");
            return;
        }

        int childCount = carPrefabs.Length;

        for (int i = 0; i < childCount; i++)
        {
            carPrefabsParent.GetChild(i).transform.localPosition = new Vector3(i * itemSpacing, 0, 0);

            carNames.Add(carPrefabs[i].name); // Store the actual prefab name
        }
    }


    private void LoadSelectedCar()
    {
        // Get the saved car name
        string savedCarName = PlayerPrefs.GetString("SelectedCar", carNames[0]); 

        // Find the index of the saved car name
        int savedIndex = carNames.IndexOf(savedCarName);
        if (savedIndex != -1)
        {
            currentIndex = savedIndex;
            UpdateTargetPosition();
        }
    }

    public void CycleLeft()
    {
        currentIndex--;
        if (currentIndex < 0)
        {
            currentIndex = carPrefabsParent.childCount - 1;
        }
        UpdateTargetPosition();
    }

    public void CycleRight()
    {
        currentIndex++;
        if (currentIndex >= carPrefabsParent.childCount)
        {
            currentIndex = 0;
        }
        UpdateTargetPosition();
    }

    public void SelectCar()
    {
        int index = currentIndex;
        if (index < 0 || index >= carNames.Count)
        {
            Debug.LogError("Invalid car index selected: " + index);
            return;
        }

        currentIndex = index;
        UpdateTargetPosition();

        // Save the selected car name in PlayerPrefs
        PlayerPrefs.SetString("SelectedCar", carNames[currentIndex]);
        PlayerPrefs.Save();

        Debug.Log("Car selected: " + carNames[currentIndex]);
    }

    private void UpdateTargetPosition()
    {
        targetPosition = new Vector3(-currentIndex * itemSpacing, carPrefabsParent.localPosition.y, carPrefabsParent.localPosition.z);
        
        // Invoke event and pass the selected car index
        onCarChange.Invoke(currentIndex);
    }
}
