#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine;

namespace Swiping.Core
{
    public static class WebGLRuntimeBootstrap
    {
        [DllImport("__Internal")]
        private static extern void DisableWebGLContextMenu();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeWebGLRuntime()
        {
            // Bước 1: Chặn menu chuột phải của trình duyệt để không ngắt quãng thao tác giữ chuột phải vẽ kỹ năng
            DisableWebGLContextMenu();
        }
    }
}
#endif
