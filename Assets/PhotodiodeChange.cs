using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PhotodiodeDisplay : MonoBehaviour
{
    public enum AgentSource
    {
        MouseHeadAgent,
        FakeAnimalTester
        // add more here if you add other classes with PhotodiodeValue
    }

    [Header("Which agent to read PhotodiodeValue from")]
    public AgentSource source = AgentSource.MouseHeadAgent;

    private Image _image;

    void Awake()
    {
        _image = GetComponent<Image>();
    }

    void Update()
    {
        float gray = 0f;

        // choose which static to read
        switch (source)
        {
            case AgentSource.MouseHeadAgent:
                gray = MouseHeadAgent.PhotodiodeValue;
                break;

            //case AgentSource.FakeAnimalTester:
            //    gray = FakeAnimalTester.PhotodiodeValue;
            //    break;
        }

        gray = Mathf.Clamp01(gray);
        _image.color = new Color(gray, gray, gray, 1f);
    }
}
