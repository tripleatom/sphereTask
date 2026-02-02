using UnityEngine;
using System.IO.Ports;
using System;
using System.Threading;

public class ArduinoController : MonoBehaviour
{
    private SerialPort serialPort;
    private Thread readThread;
    private bool isReading = true;
    private bool isTaskStarted = false;

    private const int BAUD_RATE = 115200;
    private const string PORT_NAME = "COM3";

    void Start()
    {
        try
        {
            serialPort = new SerialPort(PORT_NAME, BAUD_RATE)
            {
                ReadTimeout = 1000,
                WriteTimeout = 1000,
                DtrEnable = true,
                RtsEnable = true
            };

            serialPort.Open();
            Thread.Sleep(2000); // allow Arduino to reset

            Debug.Log($"Connected to Arduino on {PORT_NAME}");

            readThread = new Thread(ReadArduino);
            readThread.Start();
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to connect to Arduino: {e.Message}");
        }
    }

    // ----------------------------- READ ARDUINO -----------------------------

    void ReadArduino()
    {
        while (isReading && serialPort != null && serialPort.IsOpen)
        {
            try
            {
                if (serialPort.BytesToRead > 0)
                {
                    string msg = serialPort.ReadLine();
                    Debug.Log($"Arduino: {msg}");
                }
            }
            catch { } // ignore timeouts
        }
    }

    // ----------------------------- COMMANDS -----------------------------

    public void StartTask()
    {
        if (!serialPort.IsOpen) return;

        WriteByte('A');
        isTaskStarted = true;
        Debug.Log("Arduino task started");
    }

    public void StopTask()
    {
        if (!serialPort.IsOpen) return;

        WriteByte('Z');
        isTaskStarted = false;
        Debug.Log("Arduino task stopped");
    }

    public void OpenLeftValve(int durationMs)
    {
        if (!isTaskStarted)
        {
            Debug.LogWarning("Task not started; cannot open left valve.");
            return;
        }

        WriteByte('L');
        Thread.Sleep(20); // ensure Arduino is ready
        Write16i(durationMs);

        Debug.Log($"Left valve opened for {durationMs} ms");
    }

    public void OpenRightValve(int durationMs)
    {
        if (!isTaskStarted)
        {
            Debug.LogWarning("Task not started; cannot open right valve.");
            return;
        }

        WriteByte('R');
        Thread.Sleep(20);
        Write16i(durationMs);

        Debug.Log($"Right valve opened for {durationMs} ms");
    }

    // ----------------------------- WRITE HELPERS -----------------------------

    private void WriteByte(char c)
    {
        byte[] b = { (byte)c };
        serialPort.Write(b, 0, 1);
    }

    private void Write16i(int value)
    {
        byte lo = (byte)(value & 0xFF);
        byte hi = (byte)((value >> 8) & 0xFF);

        byte[] bytes = { lo, hi };
        serialPort.Write(bytes, 0, 2);

        Debug.Log($"Writing bytes: [{lo}, {hi}] for value {value}");
    }

    // ----------------------------- SHUTDOWN -----------------------------

    void OnDestroy()
    {
        isReading = false;

        if (readThread != null && readThread.IsAlive)
            readThread.Join(200);

        if (serialPort != null && serialPort.IsOpen)
        {
            WriteByte('Z');
            serialPort.Close();
        }
    }

    void OnApplicationQuit()
    {
        OnDestroy();
    }
}
