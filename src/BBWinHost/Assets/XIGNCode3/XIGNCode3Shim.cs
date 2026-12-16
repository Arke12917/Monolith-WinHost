using System;
using UnityEngine;

public class XIGNCode3CallBack : MonoBehaviour
{
    public delegate void HackDetectedHandler(string msg);
    public static event HackDetectedHandler HackDetected;

    private void Awake()
    {
        Debug.Log("[XIGNCode3Shim] XIGNCode3CallBack.Awake() (no-op on Windows)");
    }

    public static void Init() { }
    public static void Cleanup() { }
}
