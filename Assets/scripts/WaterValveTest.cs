using UnityEngine;
using UnityEngine.InputSystem; // Add this

public class BehaviorTaskManager : MonoBehaviour
{
    private ArduinoController arduino;

    void Start()
    {
        arduino = GetComponent<ArduinoController>();

        if (arduino == null)
        {
            Debug.LogError("ArduinoController component not found!");
            return;
        }

        // Wait a frame for Arduino to initialize, then start task
        Invoke("StartArduinoTask", 0.5f);
    }

    void StartArduinoTask()
    {
        arduino.StartTask();
    }

    void Update()
    {
        if (arduino == null) return;

        // Press L to open left valve for 250ms
        if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
        {
            arduino.OpenLeftValve(250);
        }

        // Press R to open right valve for 500ms
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            arduino.OpenRightValve(500);
        }

    }
}