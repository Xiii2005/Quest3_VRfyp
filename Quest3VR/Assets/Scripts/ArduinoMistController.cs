using System;
using UnityEngine;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System.IO.Ports;
#endif

public class ArduinoMistController : MonoBehaviour
{
    public enum ScentChannel { Ocean = 0, Flower = 1, Wood = 2, Mint = 3, Narcissus = 4, Jasmine = 5 }

    [Header("Serial Settings")]
    [SerializeField] private string portName = "COM3";
    [SerializeField] private int baudRate = 9600;

    [Header("Multi-Channel Firmware Interface")]
    [SerializeField] private bool multiChannelReady;
    [SerializeField] private string oceanFiveSecondCommand = "OCEAN_5S";

    [SerializeField] private string woodFiveSecondCommand = "WOOD_5S";
    [SerializeField] private string mintFiveSecondCommand = "MINT_5S";
    [SerializeField] private string narcissusFiveSecondCommand = "NARCISSUS_5S";
    [SerializeField] private string jasmineFiveSecondCommand = "JASMINE_5S";
    [SerializeField] private ScentChannel testScent = ScentChannel.Ocean;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private SerialPort serialPort;
    private string receiveBuffer = "";
    private float serialReadyTime;
#endif

    private void Start()
    {
        OpenSerialPort();
    }

    private void Update()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        ReadArduinoMessages();
#endif
    }

    private void OpenSerialPort()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        try
        {
            serialPort = new SerialPort(portName, baudRate)
            {
                NewLine = "\n",
                ReadTimeout = 20,
                WriteTimeout = 100,
                DtrEnable = true
            };

            serialPort.Open();

            // Nano打开串口时通常会重启，等待其初始化完成
            serialReadyTime = Time.realtimeSinceStartup + 2f;

            Debug.Log($"Arduino connected: {portName}");
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                $"Cannot open Arduino on {portName}: " +
                exception.Message
            );
        }
#else
        Debug.LogWarning(
            "Direct COM control is only enabled in Windows Editor/Windows build."
        );
#endif
    }

    public event Action<string> MessageReceived;
    private float lastMistCommand = float.NegativeInfinity;

    public void DiffuseForFiveSeconds()
    {
        if (!TryDiffuseForFiveSeconds(out string result))
            Debug.LogWarning("Mist request skipped: " + result, this);
    }

    public bool TryDiffuseForFiveSeconds(out string result)
    {
        result = "scent_channel_required";
        return false;
    }

    public bool TryDiffuseForFiveSeconds(ScentChannel channel, out string result)
    {
        if (!multiChannelReady)
        {
            result = "multi_channel_not_configured";
            return false;
        }
        string command;
        switch (channel)
        {
            case ScentChannel.Ocean: command = oceanFiveSecondCommand; break;
            case ScentChannel.Flower: result = "specific_flower_scent_required"; return false;
            case ScentChannel.Wood: command = woodFiveSecondCommand; break;
            case ScentChannel.Mint: command = mintFiveSecondCommand; break;
            case ScentChannel.Narcissus: command = narcissusFiveSecondCommand; break;
            case ScentChannel.Jasmine: command = jasmineFiveSecondCommand; break;
            default: result = "unknown_scent_channel"; return false;
        }
        if (string.IsNullOrWhiteSpace(command))
        {
            result = "channel_command_not_configured";
            return false;
        }
        if (command.Contains("\n") || command.Contains("\r"))
        {
            result = "channel_command_must_be_one_line";
            return false;
        }
        return TrySendMistCommand(command.Trim(), out result);
    }

    private bool TrySendMistCommand(string command, out string result)
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (serialPort == null || !serialPort.IsOpen)
        {
            result = "serial_not_connected";
            return false;
        }
        if (Time.realtimeSinceStartup < serialReadyTime)
        {
            result = "device_starting";
            return false;
        }
        if (Time.realtimeSinceStartup - lastMistCommand < 5f)
        {
            result = "device_busy";
            return false;
        }
        try
        {
            serialPort.WriteLine(command);
            lastMistCommand = Time.realtimeSinceStartup;
            result = "command_sent";
            Debug.Log("Sent to Arduino: " + command);
            return true;
        }
        catch (Exception exception)
        {
            result = "serial_write_failed";
            Debug.LogWarning("Mist command failed: " + exception.Message, this);
            return false;
        }
#else
        result = "serial_not_supported_on_platform";
        return false;
#endif
    }

    public void StopMist()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (serialPort != null && serialPort.IsOpen)
        {
            serialPort.WriteLine("STOP");
        }
#endif
    }

    [ContextMenu("TEST: Diffuse For 5 Seconds")]
    private void TestDiffuse()
    {
        if (!TryDiffuseForFiveSeconds(testScent, out string result))
            Debug.LogWarning("Mist request skipped: " + result, this);
    }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private void ReadArduinoMessages()
    {
        if (serialPort == null || !serialPort.IsOpen)
            return;

        try
        {
            if (serialPort.BytesToRead <= 0)
                return;

            receiveBuffer += serialPort.ReadExisting();

            int newlineIndex;

            while ((newlineIndex = receiveBuffer.IndexOf('\n')) >= 0)
            {
                string message = receiveBuffer
                    .Substring(0, newlineIndex)
                    .Trim();

                receiveBuffer = receiveBuffer
                    .Substring(newlineIndex + 1);

                if (!string.IsNullOrEmpty(message))
                {
                    Debug.Log("Arduino: " + message);
                    MessageReceived?.Invoke(message);
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Serial read warning: " + exception.Message);
        }
    }
#endif

    private void OnDestroy()
    {
        CloseSerialPort();
    }

    private void OnApplicationQuit()
    {
        CloseSerialPort();
    }

    private void CloseSerialPort()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (serialPort == null)
            return;

        try
        {
            if (serialPort.IsOpen)
            {
                serialPort.WriteLine("STOP");
                serialPort.Close();
            }
        }
        catch
        {
            // Unity退出时不再抛出额外错误
        }

        serialPort = null;
#endif
    }
}