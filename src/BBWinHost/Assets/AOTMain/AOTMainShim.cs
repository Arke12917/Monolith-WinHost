using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GameAOT
{
    public enum SDKType
    {
        TSISDK = 0,
        UGSDK = 1,
        HIVE_SDK = 2
    }

    public enum TAEnv
    {
        TEST = 0,
        LIVE = 1,
        GBT = 2,
        TC_CN = 3
    }

    public class WindowTitleSetter
    {
        public static void SetWindowTitle(string title)
        {
            Debug.Log($"[AOTMainShim] SetWindowTitle: {title}");
        }
    }

    public class AOT : MonoBehaviour
    {
        public static string s_UpdateDir;
        public static string s_UpdateVersionMd5Path;
        public static string s_PackageDir;
        public static Assembly s_Assembly;
        public static bool s_GameDebug = false;
        public static bool s_EnableTsiTrack = false;
        public static bool s_Use_TSI_Cdn = false;
        public static bool s_Use_GH_Cdn = true;
        public static bool s_EnableTATrack = false;
        public static bool s_ShowLogin = true;
        public static bool s_EnablePublishGM = true;
        public static bool s_InternalRelease = false;
        public static bool s_IsUnderReview = false;
        public static Dictionary<string, string> s_FileHashInfos { get; set; } = new Dictionary<string, string>();

        public static SDKType GetSDKType() => SDKType.HIVE_SDK;
        public static TAEnv GetTAEnv() => TAEnv.GBT;

        public static void LoadGameUpdateDll(AssetBundle bundle)
        {
            Debug.Log("[AOTMainShim] LoadGameUpdateDll (no-op, already loaded by HostBootstrap)");
        }

        public static void LoadAotDlls(AssetBundle bundle)
        {
            Debug.Log("[AOTMainShim] LoadAotDlls (no-op, running on Mono)");
        }

        public static void LoadHotUpdateDll(AssetBundle bundle)
        {
            Debug.Log("[AOTMainShim] LoadHotUpdateDll (no-op, already loaded by HostBootstrap)");
        }

        public static string GetBundleHashInfo(string bundle)
        {
            if (s_FileHashInfos != null && s_FileHashInfos.TryGetValue(bundle, out var h))
                return h;
            return "";
        }
    }
}

public class DontDestroyOnLoad : UnityEngine.MonoBehaviour
{
    private void Awake()
    {
        UnityEngine.Object.DontDestroyOnLoad(gameObject);
    }
}
