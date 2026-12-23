using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    /// <summary>
    /// What this package could establish about one setup step. <see cref="Unknown"/> and
    /// <see cref="No"/> are deliberately different values: a step that could not be read must never
    /// be drawn as a step the user failed to do.
    /// </summary>
    public enum TombstackSetupAnswer
    {
        Unknown,
        No,
        Yes,
    }

    /// <summary>How far through setup this project actually is, as seen from outside the SDK.</summary>
    public struct TombstackSetupSnapshot
    {
        /// <summary>The SDK is present in the project.</summary>
        public bool SdkInstalled;

        /// <summary>Someone is signed in to a Tombstack account on this machine.</summary>
        public TombstackSetupAnswer SignedIn;
        /// <summary>Email of that account, empty when unread. Shown so a shared machine is obvious.</summary>
        public string AccountEmail;

        /// <summary>This project is bound to a game in the Hub.</summary>
        public TombstackSetupAnswer ProjectLinked;
        /// <summary>Name of that game, empty when unread.</summary>
        public string LinkedGame;

        /// <summary>The config asset carries an issued SDK token rather than the placeholder.</summary>
        public TombstackSetupAnswer ConfigHasToken;
        /// <summary>Project path of the config asset, null when there is none.</summary>
        public string ConfigPath;

        /// <summary>
        /// A built game would find that same config asset at load. False here is the difference
        /// between "linked" and "actually reporting" — see <see cref="TombstackSetupState"/>.
        /// </summary>
        public TombstackSetupAnswer RuntimeCanLoadConfig;

        /// <summary>Everything needed for the next Play Mode session to reach the dashboard.</summary>
        public bool ReadyToReport =>
            SdkInstalled &&
            ConfigHasToken == TombstackSetupAnswer.Yes &&
            RuntimeCanLoadConfig != TombstackSetupAnswer.No;
    }

    /// <summary>
    /// Reads how far setup has got, so the CLICKME hub and the documentation can say where setup
    /// stands instead of four steps that look identical whether or not they were done.
    ///
    /// <para>Everything here is best effort and read-only. This assembly references nothing — that is
    /// what lets it describe a project where the SDK is absent — so the SDK is questioned through
    /// reflection over its <b>public</b> editor surface. Any member that has moved, any exception,
    /// any editor still compiling, all land on <see cref="TombstackSetupAnswer.Unknown"/>, which
    /// renders exactly like the old unconditional "not done yet". Being wrong is the one outcome
    /// this must not have: a checklist that lies is worse than one that cannot tick.</para>
    /// </summary>
    public static class TombstackSetupState
    {
        private const string SESSION_TYPE = "AnkleBreaker.Tombstack.Editor.TombstackSession";
        private const string SETTINGS_TYPE = "AnkleBreaker.Tombstack.Editor.TombstackProjectSettingsSO";
        private const string CONFIG_WRITER_TYPE = "AnkleBreaker.Tombstack.Editor.TombstackConfigWriter";

        /// <summary>
        /// The SDK boots by calling <c>Resources.Load&lt;TombstackConfigSO&gt;("TombstackConfig")</c>,
        /// so the asset has to be named this and sit at the root of a folder called Resources. A
        /// config anywhere else is the quietest failure in the whole setup: everything looks linked
        /// and nothing is ever sent.
        /// </summary>
        private const string CONFIG_RESOURCE_NAME = "TombstackConfig";

        // An inspector repaints many times a second and this walks the AssetDatabase, so the answer
        // is cached — briefly, because the user is expected to go and change it in another window
        // and come straight back.
        private const double CACHE_SECONDS = 2.0;

        private static TombstackSetupSnapshot _cached;
        private static double _cachedAt = double.NegativeInfinity;

        /// <summary>Current setup state, cached for a couple of seconds.</summary>
        public static TombstackSetupSnapshot Read()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now - _cachedAt < CACHE_SECONDS) return _cached;

            _cached = Probe();
            _cachedAt = now;
            return _cached;
        }

        /// <summary>Drops the cache, for the moment right after an install or a link.</summary>
        public static void Refresh() => _cachedAt = double.NegativeInfinity;

        private static TombstackSetupSnapshot Probe()
        {
            var state = new TombstackSetupSnapshot
            {
                SdkInstalled = TombstackPlugin.IsInstalled,
                AccountEmail = string.Empty,
                LinkedGame = string.Empty,
            };

            // Without the SDK there is nobody to ask, and the answers stay Unknown rather than No:
            // an editor token from another project may well exist on this machine.
            if (!state.SdkInstalled) return state;

            var sdk = FindSdkEditorAssembly();
            if (sdk == null) return state;

            ReadAccount(sdk, ref state);
            ReadLink(sdk, ref state);
            ReadConfig(sdk, ref state);
            return state;
        }

        // -- The probes ------------------------------------------------------

        private static void ReadAccount(Assembly sdk, ref TombstackSetupSnapshot state)
        {
            try
            {
                var type = sdk.GetType(SESSION_TYPE);
                if (type == null) return;

                var signedIn = type.GetProperty("IsSignedIn", BindingFlags.Public | BindingFlags.Static);
                if (signedIn == null) return;

                bool value = (bool)signedIn.GetValue(null);
                state.SignedIn = value ? TombstackSetupAnswer.Yes : TombstackSetupAnswer.No;

                // The token next to it is a credential and is never read here — the email is what
                // tells a user whether the account signed in is the one they meant.
                var email = type.GetProperty("Email", BindingFlags.Public | BindingFlags.Static);
                if (value && email != null) state.AccountEmail = (string)email.GetValue(null) ?? string.Empty;
            }
            catch (Exception)
            {
                state.SignedIn = TombstackSetupAnswer.Unknown;
            }
        }

        private static void ReadLink(Assembly sdk, ref TombstackSetupSnapshot state)
        {
            try
            {
                var type = sdk.GetType(SETTINGS_TYPE);
                if (type == null) return;

                // ScriptableSingleton<T>.instance is inherited, and inherited statics are invisible
                // to GetProperty without FlattenHierarchy.
                var instanceProp = type.GetProperty("instance",
                    BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                var settings = instanceProp?.GetValue(null);
                if (settings == null) return;

                var linked = type.GetProperty("IsLinked", BindingFlags.Public | BindingFlags.Instance);
                if (linked == null) return;

                bool value = (bool)linked.GetValue(settings);
                state.ProjectLinked = value ? TombstackSetupAnswer.Yes : TombstackSetupAnswer.No;

                var game = type.GetProperty("GameName", BindingFlags.Public | BindingFlags.Instance);
                if (value && game != null) state.LinkedGame = (string)game.GetValue(settings) ?? string.Empty;
            }
            catch (Exception)
            {
                state.ProjectLinked = TombstackSetupAnswer.Unknown;
            }
        }

        private static void ReadConfig(Assembly sdk, ref TombstackSetupSnapshot state)
        {
            UnityEngine.Object config = null;

            try
            {
                var type = sdk.GetType(CONFIG_WRITER_TYPE);
                if (type == null) return;

                var find = type.GetMethod("FindConfig", BindingFlags.Public | BindingFlags.Static,
                    null, Type.EmptyTypes, null);
                config = find?.Invoke(null, null) as UnityEngine.Object;
                if (config != null) state.ConfigPath = AssetDatabase.GetAssetPath(config);

                var hasToken = type.GetMethod("HasSdkToken", BindingFlags.Public | BindingFlags.Static,
                    null, Type.EmptyTypes, null);
                if (hasToken != null)
                {
                    state.ConfigHasToken = (bool)hasToken.Invoke(null, null)
                        ? TombstackSetupAnswer.Yes
                        : TombstackSetupAnswer.No;
                }
            }
            catch (Exception)
            {
                state.ConfigHasToken = TombstackSetupAnswer.Unknown;
                return;
            }

            if (config == null) return;
            state.RuntimeCanLoadConfig = CanRuntimeLoad(state.ConfigPath);
        }

        /// <summary>
        /// Asks the question the way the game will: an untyped <c>Resources.Load</c> of the name the
        /// SDK hard-codes. Comparing what comes back against the asset the editor edits is what
        /// separates "there is a config" from "the build will get <i>this</i> config" — a project
        /// with the asset outside Resources, renamed, or duplicated fails here and nowhere else.
        /// </summary>
        private static TombstackSetupAnswer CanRuntimeLoad(string editedConfigPath)
        {
            try
            {
                var loaded = Resources.Load(CONFIG_RESOURCE_NAME);
                if (loaded == null) return TombstackSetupAnswer.No;
                return AssetDatabase.GetAssetPath(loaded) == editedConfigPath
                    ? TombstackSetupAnswer.Yes
                    : TombstackSetupAnswer.No;
            }
            catch (Exception)
            {
                return TombstackSetupAnswer.Unknown;
            }
        }

        // -- Plumbing --------------------------------------------------------

        private static Assembly FindSdkEditorAssembly()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetName().Name == TombstackPlugin.EditorAssemblyName) return assembly;
            return null;
        }
    }
}
