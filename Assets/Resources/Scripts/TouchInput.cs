using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IProvidesInputVector
{
    public Vector2 GetInputVector();
}

public class TouchInput : MonoBehaviour, IProvidesInputVector
{
    // Singleton instance
    public static TouchInput Instance { get; private set; }

    private Vector2 input;
    private bool isBraking;
    private Vector2 inputVector;

    private Vector2 steerStartPos;
    private Vector2 accelStartPos;
    private Vector2 touchStartPos;

    public AnimationCurve steerInputValueCurve;

    [SerializeField] private Vector2 sensitivity;
    [SerializeField] private bool useSingleFingerMode = true;

    [SerializeField] private float keyboardLerpSpeed = 5f; // Speed for lerping keyboard input

    private Vector2 keyboardInputVector; // Keeps track of keyboard input separately

    void Awake()
    {
        // Singleton pattern ensures only one instance of TouchInput exists
        if (Instance == null)
        {
            Instance = this; // Set this as the instance
            DontDestroyOnLoad(gameObject); // Optional: Keep instance between scene loads
        }
        else
        {
            Destroy(gameObject); // Destroy this instance if one already exists
        }
    }

    // Update is called once per frame
    void Update()
    {
        HandleInput();
    }

    void HandleInput()
    {
        inputVector = Vector2.zero; // Reset input vector

        if (Input.touchCount == 1 && useSingleFingerMode)
        {
            // Single finger input mode (center screen functionality)
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                touchStartPos = touch.position;
            }
            else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
            {
                Vector2 delta = touch.position - touchStartPos;

                // Steering and acceleration combined
                float sensitivityAdjustedDeltaX = delta.x * sensitivity.x;
                float sensitivityAdjustedDeltaY = delta.y * sensitivity.y;

                inputVector.x = Mathf.Clamp(sensitivityAdjustedDeltaX / (Screen.width / 2), -1, 1);
                inputVector.y = Mathf.Clamp(sensitivityAdjustedDeltaY / (Screen.height / 2), -1, 1);
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                inputVector = Vector2.zero; // Reset on touch end
            }
        }
        else if (Input.touchCount > 0 && !useSingleFingerMode)
        {
            // Multi-finger input mode (separate steering and acceleration)
            foreach (Touch touch in Input.touches)
            {
                if (touch.position.x < Screen.width / 2) // Left side for steering
                {
                    if (touch.phase == TouchPhase.Began)
                    {
                        steerStartPos = touch.position;
                    }
                    else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                    {
                        Vector2 delta = touch.position - steerStartPos;
                        float sensitivityAdjustedDeltaX = delta.x * sensitivity.x;
                        inputVector.x = Mathf.Clamp(sensitivityAdjustedDeltaX / (Screen.width / 2), -1, 1);
                    }
                }
                else if (touch.position.x >= Screen.width / 2) // Right side for acceleration
                {
                    if (touch.phase == TouchPhase.Began)
                    {
                        accelStartPos = touch.position;
                    }
                    else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                    {
                        Vector2 delta = touch.position - accelStartPos;
                        float sensitivityAdjustedDeltaY = delta.y * sensitivity.y;
                        inputVector.y = Mathf.Clamp(sensitivityAdjustedDeltaY / (Screen.height / 2), -1, 1);
                    }
                }
            }
        }
        else
        {
            // Reset input if no touches detected
            inputVector = Vector2.zero;
        }

        // Handle keyboard input with lerping
        float keyboardInputX = Input.GetAxisRaw("Horizontal");
        float keyboardInputY = Input.GetAxisRaw("Vertical");

        // Gradually lerp towards the keyboard input
        keyboardInputVector.x = Mathf.Lerp(keyboardInputVector.x, keyboardInputX, Time.deltaTime * keyboardLerpSpeed);
        keyboardInputVector.y = Mathf.Lerp(keyboardInputVector.y, keyboardInputY, Time.deltaTime * keyboardLerpSpeed);

        // Combine touch and keyboard input
        inputVector.x = Mathf.Clamp(inputVector.x + keyboardInputVector.x, -1f, 1f);
        inputVector.x = inputVector.x * steerInputValueCurve.Evaluate(Mathf.Abs(inputVector.x));
        inputVector.y = Mathf.Clamp(inputVector.y + keyboardInputVector.y, -1f, 1f);

        isBraking = Input.GetKey(KeyCode.Space);
    }

    public Vector2 GetInputVector()
    {
        return inputVector;
    }

    public bool IsBraking()
    {
        return isBraking;
    }
}
