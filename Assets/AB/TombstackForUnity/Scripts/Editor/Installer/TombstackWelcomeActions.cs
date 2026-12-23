using UnityEditor;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    internal static class TombstackWelcomeActions
    {
        private const string Menu = "Tools/AnkleBreaker/Tombstack For Unity/";

        /// <summary>The AnkleBreaker Welcome ships with the Tombstack SDK, not with this package:
        /// its menu exists once the SDK is installed and compiled.</summary>
        public const string SdkWelcomeMenu = "Tools/AnkleBreaker/Tombstack/Welcome";

        [InitializeOnLoadMethod]
        private static void RegisterOpeners()
        {
            TombstackWindows.WelcomeOpener = OpenWelcome;
            TombstackWindows.WelcomeCloser = null;
            TombstackWindows.WelcomeIsOpenProbe = null;
        }

        /// <summary>The SDK's Welcome when it is there, the SDK setup otherwise: whoever asks for
        /// the Welcome before installing the SDK needs the install first.</summary>
        private static void OpenWelcome()
        {
            if (UnityEditor.Menu.GetEnabled(SdkWelcomeMenu) && EditorApplication.ExecuteMenuItem(SdkWelcomeMenu)) return;
            TombstackDependencyWindow.ShowWindow();
        }

        [MenuItem(Menu + "Install or Update SDK", priority = 20)]
        private static void InstallSdk() => TombstackPluginInstaller.InstallLatest();

        [MenuItem(Menu + "Install or Update SDK", true)]
        private static bool CanInstallSdk() => TombstackPlugin.IsUnityVersionSupported && !TombstackPluginInstaller.IsBusy;

        [MenuItem(Menu + "Open Demo Scene", priority = 21)]
        private static void OpenDemo() => TombstackDemoScene.Open();

        [MenuItem(Menu + "Quick Start", priority = 30)]
        private static void QuickStart() => TombstackWindows.OpenDocumentation("quick-start");

        [MenuItem(Menu + "Installation Guide", priority = 31)]
        private static void Installation() => TombstackWindows.OpenDocumentation("installation");

        [MenuItem(Menu + "Demo Guide", priority = 32)]
        private static void DemoGuide() => TombstackWindows.OpenDocumentation("demo-scene");
    }
}
