using UnityEngine;
using System.IO.Ports;
using System;
using System.Threading;

/// <summary>
/// Manages Arduino connection with manual connect/disconnect
/// Separates connection management from the controller logic
/// </summary>
public class ArduinoConnectionManager : MonoBehaviour
{
    [Header("Serial Port Settings")]
    public string portName = "COM3";
    public int baudRate = 115200;

    [Header("Status")]
    public bool isConnected = false;
    public bool isTaskStarted = false;

    // Serial port
    private SerialPort serialPort;
    private Thread readThread;
    private bool isReading = false;

    // Events
    public event Action<string> OnMessageReceived;
    public event Action<bool> OnConnectionChanged;

    void Awake()
    {
        // Don't connect automatically!
    }

    // ----------------------------- CONNECTION MANAGEMENT -----------------------------

    public bool Connect()
    {
        if (isConnected)
        {
            Debug.LogWarning("[Arduino] Already connected");
            return true;
        }

        try
        {
            serialPort = new SerialPort(portName, baudRate)
            {
                ReadTimeout = 1000,
                WriteTimeout = 1000,
                DtrEnable = true,
                RtsEnable = true
            };

            serialPort.Open();
            Thread.Sleep(2000); // Allow Arduino to reset

            isConnected = true;
            isReading = true;

            // Start read thread
            readThread = new Thread(ReadArduino);
            readThread.Start();

            Debug.Log($"[Arduino] ✓ Connected to {portName} at {baudRate} baud");
            OnConnectionChanged?.Invoke(true);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Arduino] ✗ Failed to connect: {e.Message}");
            isConnected = false;
            OnConnectionChanged?.Invoke(false);
            return false;
        }
    }

    public void Disconnect()
    {
        if (!isConnected)
        {
            Debug.LogWarning("[Arduino] Not connected");
            return;
        }

        try
        {
            // Stop task if running
            if (isTaskStarted)
            {
                StopTask();
            }

            // Stop reading thread
            isReading = false;
            if (readThread != null && readThread.IsAlive)
            {
                readThread.Join(500);
            }

            // Close port
            if (serialPort != null && serialPort.IsOpen)
            {
                serialPort.Close();
            }

            isConnected = false;
            Debug.Log("[Arduino] Disconnected");
            OnConnectionChanged?.Invoke(false);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Arduino] Error disconnecting: {e.Message}");
        }
    }

    // ----------------------------- READ THREAD -----------------------------

    void ReadArduino()
    {
        while (isReading && serialPort != null && serialPort.IsOpen)
        {
            try
            {
                if (serialPort.BytesToRead > 0)
                {
                    string msg = serialPort.ReadLine();
                    Debug.Log($"[Arduino] Received: {msg}");
                    OnMessageReceived?.Invoke(msg);
                }
            }
            catch (TimeoutException)
            {
                // Normal timeout, continue
            }
            catch (Exception e)
            {
                Debug.LogError($"[Arduino] Read error: {e.Message}");
            }
        }
    }

    // ----------------------------- TASK COMMANDS -----------------------------

    public void StartTask()
    {
        if (!isConnected)
        {
            Debug.LogWarning("[Arduino] Not connected - cannot start task");
            return;
        }

        if (!serialPort.IsOpen)
        {
            Debug.LogWarning("[Arduino] Port not open - cannot start task");
            return;
        }

        WriteByte('A');
        isTaskStarted = true;
        Debug.Log("[Arduino] Task started (sent 'A')");
    }

    public void StopTask()
    {
        if (!isConnected)
        {
            Debug.LogWarning("[Arduino] Not connected - cannot stop task");
            return;
        }

        if (!serialPort.IsOpen)
        {
            Debug.LogWarning("[Arduino] Port not open - cannot stop task");
            return;
        }

        WriteByte('Z');
        isTaskStarted = false;
        Debug.Log("[Arduino] Task stopped (sent 'Z')");
    }

    // ----------------------------- VALVE COMMANDS -----------------------------

    public void OpenLeftValve(int durationMs)
    {
        if (!isConnected)
        {
            Debug.LogWarning("[Arduino] Not connected - cannot open left valve");
            return;
        }

        if (!serialPort.IsOpen)
        {
            Debug.LogWarning("[Arduino] Port not open - cannot open left valve");
            return;
        }

        if (!isTaskStarted)
        {
            Debug.LogWarning("[Arduino] Task not started - cannot open left valve");
            return;
        }

        WriteByte('L');
        Thread.Sleep(20);
        Write16i(durationMs);

        Debug.Log($"[Arduino] Left valve opened for {durationMs}ms (sent 'L' + bytes)");
    }

    public void OpenRightValve(int durationMs)
    {
        if (!isConnected)
        {
            Debug.LogWarning("[Arduino] Not connected - cannot open right valve");
            return;
        }

        if (!serialPort.IsOpen)
        {
            Debug.LogWarning("[Arduino] Port not open - cannot open right valve");
            return;
        }

        if (!isTaskStarted)
        {
            Debug.LogWarning("[Arduino] Task not started - cannot open right valve");
            return;
        }

        WriteByte('R');
        Thread.Sleep(20);
        Write16i(durationMs);

        Debug.Log($"[Arduino] Right valve opened for {durationMs}ms (sent 'R' + bytes)");
    }

    // ----------------------------- TEST COMMANDS -----------------------------

    public void TestLeftValve(int durationMs)
    {
        if (!isConnected || !serialPort.IsOpen)
        {
            Debug.LogWarning("[Arduino] Cannot test - not connected");
            return;
        }

        // For testing, temporarily start task, send command, then stop
        Debug.Log("[Arduino] TEST: Sending left valve test pulse");

        // Start task
        WriteByte('A');
        Thread.Sleep(50);

        // Send valve command
        WriteByte('L');
        Thread.Sleep(20);
        Write16i(durationMs);

        // Stop task after a delay
        Thread.Sleep(durationMs + 100);
        WriteByte('Z');

        Debug.Log($"[Arduino] TEST: Left valve pulse {durationMs}ms complete");
    }

    public void TestRightValve(int durationMs)
    {
        if (!isConnected || !serialPort.IsOpen)
        {
            Debug.LogWarning("[Arduino] Cannot test - not connected");
            return;
        }

        // For testing, temporarily start task, send command, then stop
        Debug.Log("[Arduino] TEST: Sending right valve test pulse");

        // Start task
        WriteByte('A');
        Thread.Sleep(50);

        // Send valve command
        WriteByte('R');
        Thread.Sleep(20);
        Write16i(durationMs);

        // Stop task after a delay
        Thread.Sleep(durationMs + 100);
        WriteByte('Z');

        Debug.Log($"[Arduino] TEST: Right valve pulse {durationMs}ms complete");
    }

    public void SendTestPulse()
    {
        if (!isConnected || !serialPort.IsOpen)
        {
            Debug.LogWarning("[Arduino] Cannot send test pulse - not connected");
            return;
        }

        Debug.Log("[Arduino] TEST: Sending simple test command ('T')");
        WriteByte('T');
    }

    // ----------------------------- WRITE HELPERS -----------------------------

    private void WriteByte(char c)
    {
        if (serialPort == null || !serialPort.IsOpen)
        {
            Debug.LogWarning($"[Arduino] Cannot write '{c}' - port not open");
            return;
        }

        try
        {
            byte[] b = { (byte)c };
            serialPort.Write(b, 0, 1);
            Debug.Log($"[Arduino] Sent byte: '{c}' (0x{((byte)c):X2})");
        }
        catch (Exception e)
        {
            Debug.LogError($"[Arduino] Write error: {e.Message}");
        }
    }

    private void Write16i(int value)
    {
        if (serialPort == null || !serialPort.IsOpen)
        {
            Debug.LogWarning($"[Arduino] Cannot write value {value} - port not open");
            return;
        }

        try
        {
            byte lo = (byte)(value & 0xFF);
            byte hi = (byte)((value >> 8) & 0xFF);

            byte[] bytes = { lo, hi };
            serialPort.Write(bytes, 0, 2);

            Debug.Log($"[Arduino] Sent 16-bit value: {value} as bytes [{lo}, {hi}]");
        }
        catch (Exception e)
        {
            Debug.LogError($"[Arduino] Write error: {e.Message}");
        }
    }

    // ----------------------------- UTILITY -----------------------------

    public string GetStatus()
    {
        if (!isConnected) return "Disconnected";
        if (!serialPort.IsOpen) return "Connected but port closed";
        if (isTaskStarted) return "Connected - Task Running";
        return "Connected - Task Stopped";
    }

    // ----------------------------- CLEANUP -----------------------------

    void OnDestroy()
    {
        Disconnect();
    }

    void OnApplicationQuit()
    {
        Disconnect();
    }
}