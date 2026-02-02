using UnityEngine;
using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;

/// <summary>
/// Handles TCP connection to DLC processor and data parsing
/// Updated to receive signal value from Python processor
/// </summary>
public class DLCConnectionManager : MonoBehaviour
{
    [Header("Connection Settings")]
    public string host = "127.0.0.1";
    public int port = 6000;

    // Events for data updates
    public System.Action<DLCData> OnDataReceived;
    public System.Action<string> OnConnectionStatusChanged;

    // Connection state
    private TcpClient client;
    private Thread receiveThread;
    private StreamReader reader;
    private bool isConnected = false;
    private string connectionStatus = "Not Connected";

    // Thread-safe data exchange
    private readonly object dataLock = new object();
    private DLCData latestData;
    private bool hasNewData = false;

    public bool IsConnected => isConnected;
    public string ConnectionStatus => connectionStatus;

    void Update()
    {
        // Check for new data from background thread
        if (hasNewData)
        {
            lock (dataLock)
            {
                if (hasNewData)
                {
                    // Set timestamp in main thread where Time.time is available
                    var dataWithTimestamp = latestData;
                    dataWithTimestamp.timestamp = Time.time;

                    //Debug.Log($"DLC Data: X={dataWithTimestamp.centerX:F2}, Y={dataWithTimestamp.centerY:F2}, Heading={dataWithTimestamp.heading:F1}°, Signal={dataWithTimestamp.signal:F3}");

                    OnDataReceived?.Invoke(dataWithTimestamp);
                    hasNewData = false;
                }
            }
        }
    }

    public void Connect()
    {
        if (isConnected)
        {
            Debug.Log("Already connected to DLC");
            return;
        }

        try
        {
            client = new TcpClient();
            client.Connect(host, port);
            reader = new StreamReader(client.GetStream());

            isConnected = true;
            UpdateConnectionStatus($"Connected to {host}:{port}");

            // Start receive thread
            receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            receiveThread.Start();

            Debug.Log($"Connected to DLC at {host}:{port}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to connect to DLC: {e.Message}");
            UpdateConnectionStatus($"Connection failed: {e.Message}");
            isConnected = false;
        }
    }

    public void Disconnect()
    {
        if (!isConnected) return;

        isConnected = false;
        UpdateConnectionStatus("Disconnecting...");

        try
        {
            if (receiveThread != null && receiveThread.IsAlive)
            {
                receiveThread.Join(1000); // Wait up to 1 second
            }

            if (reader != null)
            {
                reader.Close();
                reader = null;
            }

            if (client != null)
            {
                client.Close();
                client = null;
            }

            UpdateConnectionStatus("Disconnected");
            Debug.Log("Disconnected from DLC");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error during disconnect: {e.Message}");
        }
    }

    private void UpdateConnectionStatus(string status)
    {
        connectionStatus = status;
        OnConnectionStatusChanged?.Invoke(status);
    }

    private void ReceiveLoop()
    {
        Debug.Log("Starting DLC receive loop...");

        while (isConnected)
        {
            try
            {
                if (client == null || !client.Connected)
                {
                    Debug.Log("TCP client disconnected");
                    break;
                }

                string line = reader.ReadLine();
                if (line == null)
                {
                    Debug.Log("Received null line, connection closed");
                    break;
                }

                ParseDLCData(line);
            }
            catch (Exception e)
            {
                if (isConnected) // Only log if we didn't intentionally disconnect
                {
                    Debug.LogError($"DLC ReceiveLoop error: {e.Message}");
                }
                break;
            }
        }

        isConnected = false;
        UpdateConnectionStatus("Connection lost");
        Debug.Log("DLC ReceiveLoop exiting");
    }

    private void ParseDLCData(string jsonLine)
    {
        try
        {
            // Remove brackets and split by comma
            jsonLine = jsonLine.Trim('[', ']');
            string[] parts = jsonLine.Split(',');

            if (parts.Length >= 4)
            {
                var data = new DLCData
                {
                    centerX = float.Parse(parts[0]),
                    centerY = float.Parse(parts[1]),
                    heading = float.Parse(parts[2]),
                    headAngle = float.Parse(parts[3]),
                    signal = parts.Length >= 5 ? float.Parse(parts[4]) : 0f,  // NEW: Parse signal if available
                    timestamp = 0f // Will be set in main thread
                };

                // Thread-safe update
                lock (dataLock)
                {
                    latestData = data;
                    hasNewData = true;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Failed to parse DLC data '{jsonLine}': {e.Message}");
        }
    }

    // NEW: Public method to get signal value
    public float GetSignalValue()
    {
        lock (dataLock)
        {
            return latestData.signal;
        }
    }

    // NEW: Public method to get latest data
    public DLCData GetLatestData()
    {
        lock (dataLock)
        {
            return latestData;
        }
    }

    void OnDestroy()
    {
        Disconnect();
    }

    void OnApplicationQuit()
    {
        Disconnect();
    }
}

/// <summary>
/// Data structure for DLC pose data
/// Updated to include signal value from Python processor
/// </summary>
[System.Serializable]
public struct DLCData
{
    public float centerX;
    public float centerY;
    public float heading;
    public float headAngle;
    public float signal;      // NEW: Signal value from Python processor (0.0 to 1.0)
    public float timestamp;
}