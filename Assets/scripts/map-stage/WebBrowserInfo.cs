using System.Runtime.InteropServices;
using UnityEngine;

// ブラウザ（unityroom）で動いている時の、画面の向き・端末の種類・全画面の可否を調べる。
// 中身は Assets/Plugins/WebGL/KotobaWeb.jslib。
// エディタでは、Game ビューの縦横を画面の向きとして扱う。
public static class WebBrowserInfo
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int KotobaWeb_IsPortrait();
    [DllImport("__Internal")] private static extern int KotobaWeb_IsTouchDevice();
    [DllImport("__Internal")] private static extern int KotobaWeb_CanFullscreen();
#endif

    // 端末を縦向きに持っているかどうか。
    public static bool IsPortrait
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return KotobaWeb_IsPortrait() == 1;
#else
            return Screen.height > Screen.width;
#endif
        }
    }

    // スマホやタブレットのように、指で操作する端末かどうか。
    public static bool IsTouchDevice
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return KotobaWeb_IsTouchDevice() == 1;
#else
            return Application.isMobilePlatform;
#endif
        }
    }

    // 全画面にできるかどうか。iPhone の Safari などは false になる。
    public static bool CanFullscreen
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return KotobaWeb_CanFullscreen() == 1;
#else
            return true;
#endif
        }
    }
}
