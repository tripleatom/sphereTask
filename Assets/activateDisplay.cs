using UnityEngine;

public class DisplayManager : MonoBehaviour
{
    public GameObject main_camera;
    void Awake()
    {
        Debug.Log("displays connected: " + Display.displays.Length);
        if (Display.displays.Length > 1)
        {
            for (int i = 1; i < Display.displays.Length; i++)
            {
                Display.displays[i].Activate();
            }

        }
        if (Display.displays.Length == 1)
        {
            main_camera.GetComponent<Camera>().targetDisplay = 0;
            //photodiode.targetDisplay = 0;
            //Debug.Log(main_camera.GetComponent<Camera>().enabled);
            //Display.displays[0].Activate();
        }
    }
}