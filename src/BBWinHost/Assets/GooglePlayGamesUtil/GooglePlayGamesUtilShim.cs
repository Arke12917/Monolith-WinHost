using UnityEngine;

public class GoogleDeviceUtilities
{
    public static bool IsGooglePlayGames => true;
    public static bool IsChromeOS => false;
    public static bool HasKeyboard => true;

    public static void CopyToClipboard(string text)
    {
        GUIUtility.systemCopyBuffer = text ?? "";
    }

    public static string GetFromClipboard()
    {
        return GUIUtility.systemCopyBuffer ?? "";
    }
}

public class GooglePlayGamesInputor
{
}
