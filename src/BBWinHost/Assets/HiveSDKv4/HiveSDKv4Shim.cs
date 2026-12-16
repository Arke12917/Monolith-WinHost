using System;
using System.Collections.Generic;
using UnityEngine;

namespace hive
{
    public enum ZoneType
    {
        SANDBOX = 0,
        DEV = 1,
        REAL = 2
    }

    public class ResultAPI
    {
        public enum ErrorCode { SUCCESS = 0 }
        public enum Code { Success = 0 }

        public ErrorCode errorCode = ErrorCode.SUCCESS;
        public Code code = Code.Success;
        public string errorMessage = "";
        public string message = "success";
        public long latencyMs = 0;

        public ResultAPI() { }
        public ResultAPI(int err, string msg) { errorMessage = msg; message = msg; }
        public ResultAPI(ErrorCode err, string msg) { errorCode = err; errorMessage = msg; message = msg; }
        public bool isSuccess() => errorCode == ErrorCode.SUCCESS;
        public bool needExit() => false;
        public override string ToString() => $"ResultAPI({errorCode}: {message})";
        public string toString() => ToString();
    }

    public class HIVEUnityPlugin : MonoBehaviour
    {
        public static void InitPlugin()
        {
            Debug.Log("[HiveSDKv4Shim] HIVEUnityPlugin.InitPlugin()");
        }
    }

    public class HiveUnityPlayerActivity
    {
    }

    public static class Configuration
    {
        public static string getConfiguration() => "{}";
        public static string getHiveSDKVersion() => "4.0.0";
        public static string getReferenceSDKVersion() => "4.0.0";
        public static string getAppId() => "";
        public static void setAppId(string appId) { }
        public static string getHiveCertificationKey() => "";
        public static void setHiveCertificationKey(string key) => Debug.Log("[HiveSDKv4Shim] setHiveCertificationKey");
        public static void setUseHercules(bool use) { }
        public static ZoneType getZone() => ZoneType.REAL;
        public static void setZone(ZoneType zone) => Debug.Log($"[HiveSDKv4Shim] setZone({zone})");
        public static string getServerId() => "";
        public static void setServerId(string serverId) { }
        public static string setGameLanguage(string lang) { Debug.Log($"[HiveSDKv4Shim] setGameLanguage({lang})"); return lang ?? "en"; }
    }

    public class AuthV4
    {
        public enum ProviderType
        {
            GUEST = 0,
            HIVE = 1,
            FACEBOOK = 2,
            GOOGLE = 3,
            QQ = 4,
            VK = 6,
            WECHAT = 7,
            APPLE = 8,
            SIGNIN_APPLE = 9,
            LINE = 10,
            WEVERSE = 12,
            GOOGLE_PLAY_GAMES = 14,
            HUAWEI = 15,
            STEAM = 18,
            CUSTOM = 98,
            AUTO = 99
        }

        public class AuthV4MaintenanceInfo { }

        public class ProviderInfo
        {
            public ProviderType providerType = ProviderType.GUEST;
            public string providerName = "GUEST";
            public string providerUserId = "100001";
            public string providerEmail = "";
        }

        public class ProfileInfo
        {
            public long playerId = 100001;
            public string playerName = "WinPlayer";
            public string playerImageUrl = "";
        }

        public class PlayerInfo : ProfileInfo
        {
            public string playerToken = "win_stub_token";
            public string did = "win_stub_did";
            public Dictionary<ProviderType, ProviderInfo> providerInfoData = new Dictionary<ProviderType, ProviderInfo>();
        }

        public delegate void onAuthV4Setup(ResultAPI result, bool isAutoSignIn, string did, List<ProviderType> providerTypeList);
        public delegate void onAuthV4Maintenance(ResultAPI result, List<AuthV4MaintenanceInfo> maintenanceInfoList);
        public delegate void onAuthV4SignIn(ResultAPI result, PlayerInfo playerInfo);
        public delegate void onAuthV4SignOut(ResultAPI result);
        public delegate void onAuthV4Connect(ResultAPI result, PlayerInfo playerInfo);
        public delegate void onAuthV4Disconnect(ResultAPI result);
        public delegate void onAuthV4GetProfile(ResultAPI result, List<PlayerInfo> profileList);

        public static void setup(onAuthV4Setup listener)
        {
            Debug.Log("[HiveSDKv4Shim] AuthV4.setup() -> immediate success");
            listener?.Invoke(new ResultAPI(0, "ok"), false, "win_stub_did", new List<ProviderType> { ProviderType.GUEST });
        }

        public static void checkMaintenance(bool showDialog, onAuthV4Maintenance listener)
        {
            Debug.Log("[HiveSDKv4Shim] AuthV4.checkMaintenance() -> no maintenance");
            listener?.Invoke(new ResultAPI(0, "ok"), new List<AuthV4MaintenanceInfo>());
        }

        public static bool isAutoSignIn() => false;
        public static PlayerInfo getPlayerInfo() => new PlayerInfo();
        public static void signIn(ProviderType providerType, onAuthV4SignIn listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
        public static void showSignIn(onAuthV4SignIn listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
        public static void signInWithAuthKey(string authKey, onAuthV4SignIn listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
        public static void signOut(onAuthV4SignOut listener) => listener?.Invoke(new ResultAPI(0, "ok"));
        public static void connect(ProviderType providerType, onAuthV4Connect listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
        public static void disconnect(ProviderType providerType, onAuthV4Disconnect listener) => listener?.Invoke(new ResultAPI(0, "ok"));
        public static void getProfile(List<long> playerIdList, onAuthV4GetProfile listener) => listener?.Invoke(new ResultAPI(0, "ok"), new List<PlayerInfo>());

        public class Helper
        {
            public delegate void onAuthV4Helper(ResultAPI result, PlayerInfo playerInfo);

            public static void signIn(onAuthV4Helper listener)
            {
                Debug.Log("[HiveSDKv4Shim] AuthV4.Helper.signIn() -> immediate success");
                listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
            }

            public static void signOut(onAuthV4Helper listener)
            {
                Debug.Log("[HiveSDKv4Shim] AuthV4.Helper.signOut() -> immediate success");
                listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
            }

            public static void connect(ProviderType providerType, onAuthV4Helper listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
            public static void showConflict(onAuthV4Helper listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
            public static void disconnect(ProviderType providerType, onAuthV4Helper listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
            public static void playerDelete(onAuthV4Helper listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PlayerInfo());
        }
    }

    public class IAPV4
    {
        public enum IAPV4Type { GOOGLE_PLAYSTORE = 0, APPLE_APPSTORE = 1 }

        public class IAPV4Product
        {
            public string marketPid = "";
            public string currency = "USD";
            public double price = 0;
            public string displayPrice = "$0.00";
            public string title = "";
            public string productDescription = "";
        }

        public class IAPV4Receipt
        {
            public IAPV4Type type = IAPV4Type.GOOGLE_PLAYSTORE;
            public string marketPid = "";
            public string iapPayload = "";
            public string bypassInfo = "";
        }

        public delegate void onIAPV4MarketConnect(ResultAPI result, List<IAPV4Type> iapTypeList);
        public delegate void onIAPV4ProductInfo(ResultAPI result, List<IAPV4Product> iapV4ProductList, int balance);
        public delegate void onIAPV4Purchase(ResultAPI result, IAPV4Receipt iapV4Receipt);
        public delegate void onIAPV4Restore(ResultAPI result, List<IAPV4Receipt> iapV4ReceiptList);
        public delegate void onIAPV4TransactionFinish(ResultAPI result, string marketPid);

        public static void marketConnect(onIAPV4MarketConnect listener) => listener?.Invoke(new ResultAPI(0, "ok"), new List<IAPV4Type>());
        public static void getProductInfo(onIAPV4ProductInfo listener) => listener?.Invoke(new ResultAPI(0, "ok"), new List<IAPV4Product>(), 0);
        public static void purchase(string marketPid, string iapPayload, onIAPV4Purchase listener) { }
        public static void restore(onIAPV4Restore listener) => listener?.Invoke(new ResultAPI(0, "ok"), new List<IAPV4Receipt>());
        public static void transactionFinish(string marketPid, onIAPV4TransactionFinish listener) => listener?.Invoke(new ResultAPI(0, "ok"), marketPid);
    }

    public class LocalPush
    {
        public int noticeId;
        public string title = "";
        public string msg = "";
        public long after;
        public string groupId = "";
    }

    public class PushSetting
    {
        public bool useForegroundRemotePush;
        public bool useForegroundLocalPush;
        public bool useRemotePush;
        public bool useLocalPush;
        public PushSetting() { }
        public PushSetting(bool fgRemote, bool fgLocal)
        {
            useForegroundRemotePush = fgRemote;
            useForegroundLocalPush = fgLocal;
        }
    }

    public class RemotePush
    {
        public bool isAgreeNotice;
        public bool isAgreeNight;
        public RemotePush() { }
        public RemotePush(bool notice, bool night)
        {
            isAgreeNotice = notice;
            isAgreeNight = night;
        }
    }

    public class Push
    {
        public delegate void onPushSetting(ResultAPI result, PushSetting setting);
        public delegate void onRemotePush(ResultAPI result, RemotePush remotePush);
        public delegate void onLocalPush(ResultAPI result, LocalPush localPush);

        public static void requestPushPermission() { }
        public static void setForegroundPush(PushSetting setting, onPushSetting listener) => listener?.Invoke(new ResultAPI(0, "ok"), setting ?? new PushSetting());
        public static void getForegroundPush(onPushSetting listener) => listener?.Invoke(new ResultAPI(0, "ok"), new PushSetting());
        public static void getRemotePush(onRemotePush listener) => listener?.Invoke(new ResultAPI(0, "ok"), new RemotePush());
        public static void setRemotePush(RemotePush remotePush, onRemotePush listener) => listener?.Invoke(new ResultAPI(0, "ok"), remotePush ?? new RemotePush());
        public static void registerLocalPush(LocalPush localPush, onLocalPush listener) => listener?.Invoke(new ResultAPI(0, "ok"), localPush ?? new LocalPush());
        public static void unregisterLocalPush(int noticeId) { }
        public static void unregisterAllLocalPushes() { }
    }

    public class SocialV4
    {
        public enum ViewType { USER_PROFILE = 0, INQUIRY = 1, NOTICE = 2 }
        public static void showProfile(long playerId, Action<ResultAPI> listener) => listener?.Invoke(new ResultAPI(0, "ok"));
        public static void showInquiry(Action<ResultAPI> listener) => listener?.Invoke(new ResultAPI(0, "ok"));
    }

    public class Analytics
    {
        public static string CONSENT_TYPE_AD_STORAGE = "ad_storage";
        public static string CONSENT_TYPE_AD_USER_DATA = "ad_user_data";
        public static string CONSENT_TYPE_AD_PERSONALIZATION = "ad_personalization";
        public static string CONSENT_TYPE_ANALYTICS_STORAGE = "analytics_storage";
        public static string CONSENT_GRANTED = "granted";
        public static string CONSENT_DENIED = "denied";

        public static bool sendAnalyticsLog(object logData) => true;
        public static void setEnableTracker(string name, bool isEnable) { }
        public static void sendEvent(string eventName) { }
        public static void sendTutorialComplete() { }
    }
}
