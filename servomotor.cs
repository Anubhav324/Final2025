using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public class ServoKeypressStable : MonoBehaviour
{
    [Header("Servo angle (logical)")]
    [Tooltip("Logical current angle in degrees (0-180).")]
    [Range(0, 360)]
    public int currentAngle = 90;
    public int minAngle = 0;
    public int maxAngle = 360;
    [Tooltip("Degrees changed per key press.")]
    public int stepDegrees = 5;

    [Header("Visual")]
    [Tooltip("Axis to rotate locally (X/Y/Z). Use the axis that moves your servo arm.")]
    public Vector3 rotationAxis = Vector3.right; // rotate around local X by default
    private Quaternion initialLocalRotation;

    [Header("Raspberry Pi (TCP)")]
    public string raspberryIP = "192.168.137.156";
    public int port = 5005;
    public bool sendToPi = true;

    // internals
    private int lastSentAngle = int.MinValue;
    public bool logToConsole = true;

    void Start()
    {
        // store original local rotation so we always apply relative rotation (prevents Unity flipping eulers)
        initialLocalRotation = transform.localRotation;

        // clamp initial angle and apply visually
        currentAngle = Mathf.Clamp(currentAngle, minAngle, maxAngle);
        ApplyVisualFromLogicalAngle();
    }

    void Update()
    {
        // single-step on key down (no hold)
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Keypad8))
        {
            ChangeAngleBy(stepDegrees);
        }
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            ChangeAngleBy(-stepDegrees);
        }
    }

    void ChangeAngleBy(int delta)
    {
        int newAngle = Mathf.Clamp(currentAngle + delta, minAngle, maxAngle);
        if (newAngle == currentAngle) return;
        currentAngle = newAngle;

        ApplyVisualFromLogicalAngle();

        if (logToConsole) Debug.Log($"[Unity] Logical angle -> {currentAngle}");

        if (sendToPi && currentAngle != lastSentAngle)
        {
            lastSentAngle = currentAngle;
            SendAngleToPiNonBlocking(currentAngle);
        }
    }

    // Apply rotation relative to the initial local rotation to avoid quaternion/euler flip issues
    void ApplyVisualFromLogicalAngle()
    {
        // Build a quaternion that represents rotation around the chosen local axis by currentAngle degrees
        Quaternion axisRot = Quaternion.AngleAxis(currentAngle, rotationAxis.normalized);
        transform.localRotation = initialLocalRotation * axisRot;
    }

    void SendAngleToPiNonBlocking(int angle)
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                using (var client = new TcpClient())
                {
                    client.SendTimeout = 500;
                    client.ReceiveTimeout = 500;
                    client.Connect(raspberryIP, port);
                    using (var stream = client.GetStream())
                    {
                        string msg = angle.ToString() + "\n";
                        byte[] data = Encoding.ASCII.GetBytes(msg);
                        stream.Write(data, 0, data.Length);
                        stream.Flush();
                    }
                }
                if (logToConsole) Debug.Log($"[Unity] Sent -> {angle}");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Unity] Failed to send to Pi: " + e.Message);
            }
        });
    }

    // Helper to set from other scripts/inspector
    public void SetAngle(int angle)
    {
        angle = Mathf.Clamp(angle, minAngle, maxAngle);
        if (angle == currentAngle) return;
        currentAngle = angle;
        ApplyVisualFromLogicalAngle();
    }
}