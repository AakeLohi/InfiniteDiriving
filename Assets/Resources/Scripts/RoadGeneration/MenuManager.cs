using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement; // For scene management
using TMPro;

public class MenuManager : MonoBehaviour
{
    // Array to hold references to all menus
    public GameObject[] menus;

    public GameObject mainMenu;

    public TextMeshProUGUI gamemodeDisplayText;

    // Game modes
    public enum GameMode
    {
        Infinite,
        Race
    }

    // Variable to hold the selected game mode
    private GameMode selectedGameMode;

    // Variable to hold the selected race level (if Race mode is chosen)
    private int selectedRaceLevel;

    void Start()
    {
        ActivateMenu(mainMenu.name);
        gamemodeDisplayText.text = "Selected: \n " + selectedGameMode.ToString();
    }

    // Function to turn on a menu by its name
    public void ActivateMenu(string menuName)
    {
        // First, deactivate all menus
        foreach (GameObject menu in menus)
        {
            menu.SetActive(false);
        }

        // Find and activate the menu with the specified name
        foreach (GameObject menu in menus)
        {
            if (menu.name == menuName)
            {
                menu.SetActive(true);
                return;
            }
        }

        Debug.LogWarning("Menu not found: " + menuName);
    }

    // Function to set the game mode
    public void SetGameMode(int mode)
    {
        selectedGameMode = (GameMode)mode;
        Debug.Log("Game mode set to: " + selectedGameMode.ToString());
        gamemodeDisplayText.text = "Selected: \n " + selectedGameMode.ToString();
    }

    // Function to set the selected race level (only for Race mode)
    public void SetRaceLevel(int level)
    {
        selectedRaceLevel = level;
        Debug.Log("Race level set to: " + selectedRaceLevel);
    }

    // Function to start the game based on the selected game mode
    public void StartGame()
    {
        string sceneName = "";

        switch (selectedGameMode)
        {
            case GameMode.Infinite:
                // For Infinite mode, load the Infinite mode scene
                sceneName = "InfiniteMode"; // Replace with your actual Infinite scene name
                break;

            case GameMode.Race:
                // For Race mode, load the selected race level scene
                // Assuming you have scenes named like "RaceLevel_1", "RaceLevel_2", etc.
                sceneName = "RaceLevel_" + selectedRaceLevel.ToString(); // Replace with your actual scene names
                break;

            default:
                Debug.LogError("Invalid game mode selected.");
                return;
        }

        // Load the selected scene
        SceneManager.LoadScene(sceneName);
    }
}
