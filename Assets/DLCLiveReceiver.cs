using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

/// <summary>
/// Connects to the Python DLC Live socket (localhost:6000), receives newline-delimited JSON arrays:
/// [center_x, center_y, heading, head_angle]
/// and exposes them as public fields for other scripts (e.g. sphere controller) to consume.
/// </summary>
public class DlcLiveReceiver : MonoBehaviour
{
    [Header("Connection Settings")]
    public string host = "127.0.0.1";
    public int port = 6000;

    [Header("Latest Pose Data")]
    [Tooltip("World X,Z position from DLC")] public Vector3 animalPosition;
    [Tooltip("Body heading in degrees")] public float heading;
    [Tooltip("Head angle offset in degrees")] public float headAngle;

    private TcpClient client;
    private Thread receiveThread;
    private StreamReader reader;
    private bool running;

    void Start()
    {
        Connect();
    }

    void OnDestroy()
    {
        Disconnect();
    }

    /// <summary>
    /// Open TCP connection and start background receive loop.
    /// </summary>
    void Connect()
    {
        try
        {
            client = new TcpClient(host, port);
            reader = new StreamReader(client.GetStream());
            running = true;
            receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            receiveThread.Start();
            Debug.Log("DLC Live: Connected to " + host + ":" + port);
        }
        catch (Exception e)
        {
            Debug.LogError("DLC Live: Failed to connect - " + e.Message);
        }
    }

    /// <summary>
    /// Close socket and stop thread.
    /// </summary>
    void Disconnect()
    {
        running = false;
        if (receiveThread != null && receiveThread.IsAlive)
        {
            receiveThread.Join(500);
        }
        if (reader != null) reader.Close();
        if (client != null) client.Close();
    }

    /// <summary>
    /// Runs on a background thread: reads each JSON line and parses it.
    /// </summary>
    void ReceiveLoop()
    {
        while (running)
        {
            try
            {
                string line = reader.ReadLine();
                if (line == null) break;

                // Wrap in an object for JsonUtility
                string wrapped = "{\"values\":" + line + "}";
                var data = JsonUtility.FromJson<Wrapper>(wrapped);
                var v = data.values;
                if (v.Length >= 4)
                {
                    // x, y, heading, head_angle
                    animalPosition = new Vector3(v[0], transform.position.y, v[1]);
                    heading = v[2];
                    headAngle = v[3];
                }
            }
            catch (Exception e)
            {
                Debug.LogError("DLC Live ReceiveLoop error: " + e.Message);
                break;
            }
        }
        running = false;
        Debug.Log("DLC Live: ReceiveLoop exiting");
    }

    [Serializable]
    private class Wrapper { public float[] values; }

    void Update()
    {
        // Optional: you can visualize or forward this data here.
        // e.g. move sphere, update UI.
    }
}
