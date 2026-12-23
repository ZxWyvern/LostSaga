using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace AnkleBreaker.TombstackForUnity.Installer.Editor
{
    /// <summary>How the installed SDK compares to the newest published version.</summary>
    public enum TombstackUpdateStatus
    {
        /// <summary>No check has completed yet in this session.</summary>
        Unknown,
        /// <summary>The SDK is not in this project at all.</summary>
        NotInstalled,
        UpToDate,
        UpdateAvailable,
        /// <summary>The installed copy is newer than the newest published tag — a tarball from the
        /// download page runs ahead of the git tags often enough that this is a normal state, not
        /// an anomaly. Never offer to "update" someone backwards.</summary>
        Ahead,
        CheckFailed
    }

    /// <summary>Outcome of one update check. A value type so callers can keep it around safely.</summary>
    public readonly struct TombstackUpdateCheckResult
    {
        public readonly TombstackUpdateStatus Status;
        public readonly string InstalledVersion;
        /// <summary>Newest published version, normalized ("0.19.1").</summary>
        public readonly string LatestVersion;
        /// <summary>The git ref to install, exactly as the repository spells it ("v0.19.1").</summary>
        public readonly string LatestTag;
        public readonly string Error;

        public TombstackUpdateCheckResult(TombstackUpdateStatus status, string installedVersion,
            string latestVersion, string latestTag, string error)
        {
            Status = status;
            InstalledVersion = installedVersion;
            LatestVersion = latestVersion;
            LatestTag = latestTag;
            Error = error;
        }
    }

    /// <summary>
    /// Asks GitHub which SDK version is newest and compares it to what is installed.
    ///
    /// <para><b>Tags, not releases.</b> The obvious endpoint — <c>/releases/latest</c> — answers
    /// v0.9.0 for this repository, because releases stopped being cut long before the SDK stopped
    /// shipping. The tag list is what tracks it, so this reads the tags and takes the highest
    /// semver among them rather than trusting list order.</para>
    ///
    /// <para>Results are cached in EditorPrefs for <see cref="CacheHours"/> hours: the GitHub API
    /// allows 60 unauthenticated calls an hour per IP, and a checker that burns them on every
    /// domain reload would start answering "check failed" exactly when a user needs it most.
    /// <see cref="Check"/> with <c>force</c> bypasses the cache for explicit "check now" clicks.</para>
    /// </summary>
    public static class TombstackUpdateChecker
    {
        private const string KEY_VERSION = "AB.TombstackForUnity.Cache.LatestVersion";
        private const string KEY_TAG = "AB.TombstackForUnity.Cache.LatestTag";
        private const string KEY_TIME = "AB.TombstackForUnity.Cache.CheckedUtc";

        private const double CacheHours = 6.0;
        private const int TimeoutSeconds = 10;

        private static UnityWebRequest _request;
        private static readonly List<Action<TombstackUpdateCheckResult>> PendingCallbacks =
            new List<Action<TombstackUpdateCheckResult>>();

        /// <summary>A request is in flight right now.</summary>
        public static bool IsChecking => _request != null;

        /// <summary>Result of the last completed check this session, or null if none ran.</summary>
        public static TombstackUpdateCheckResult? LastResult { get; private set; }

        /// <summary>Raised on the main thread whenever a check completes, cached or live.</summary>
        public static event Action<TombstackUpdateCheckResult> Completed;

        /// <summary>Checks for a newer SDK version.</summary>
        /// <param name="force">Ignore the cache — use for an explicit user-initiated check.</param>
        /// <param name="callback">Invoked once, on the main thread, when the result is known.</param>
        public static void Check(bool force = false, Action<TombstackUpdateCheckResult> callback = null)
        {
            if (!force && TryReadCache(out string cachedVersion, out string cachedTag))
            {
                Deliver(Compare(cachedVersion, cachedTag), callback);
                return;
            }

            if (callback != null) PendingCallbacks.Add(callback);
            if (_request != null) return; // already in flight; this callback rides along

            var request = UnityWebRequest.Get(TombstackPlugin.TagsApiUrl);
            // GitHub rejects requests without a User-Agent outright.
            request.SetRequestHeader("User-Agent", "AnkleBreaker-TombstackForUnity");
            request.SetRequestHeader("Accept", "application/vnd.github+json");
            request.timeout = TimeoutSeconds;

            _request = request;
            request.SendWebRequest();
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            var request = _request;
            if (request == null)
            {
                EditorApplication.update -= Poll;
                return;
            }
            if (!request.isDone) return;

            EditorApplication.update -= Poll;
            _request = null;

            try
            {
                if (request.result != UnityWebRequest.Result.Success)
                {
                    DeliverToAll(Failed(DescribeTransportError(request)));
                    return;
                }

                string tag = HighestTag(request.downloadHandler.text);
                if (string.IsNullOrEmpty(tag))
                {
                    DeliverToAll(Failed("GitHub answered, but the response carried no version tag."));
                    return;
                }

                string version = NormalizeVersion(tag);
                WriteCache(version, tag);
                DeliverToAll(Compare(version, tag));
            }
            catch (Exception e)
            {
                DeliverToAll(Failed("Could not read the GitHub response: " + e.Message));
            }
            finally
            {
                request.Dispose();
            }
        }

        private static string DescribeTransportError(UnityWebRequest request)
        {
            if (request.responseCode == 403)
                return "GitHub rate limit reached (60 requests per hour). Try again later.";
            if (request.responseCode == 404)
                return "The SDK repository could not be read.";
            return string.IsNullOrEmpty(request.error) ? "Network request failed." : request.error;
        }

        // -- Result assembly -------------------------------------------------

        private static TombstackUpdateCheckResult Compare(string latestVersion, string latestTag)
        {
            TombstackPlugin.Refresh();
            string installed = TombstackPlugin.InstalledVersion;

            if (!TombstackPlugin.IsInstalled)
                return new TombstackUpdateCheckResult(TombstackUpdateStatus.NotInstalled, null,
                    latestVersion, latestTag, null);

            // A copy dropped into Assets/ carries no version. Reporting "up to date" would be a
            // guess; reporting "update available" would be a lie. Say what is actually known.
            if (string.IsNullOrEmpty(installed))
                return new TombstackUpdateCheckResult(TombstackUpdateStatus.Unknown, null,
                    latestVersion, latestTag,
                    "This copy of the SDK is not managed by Package Manager, so its version cannot be read.");

            int order = CompareVersions(installed, latestVersion);
            var status = order < 0 ? TombstackUpdateStatus.UpdateAvailable
                : order > 0 ? TombstackUpdateStatus.Ahead
                : TombstackUpdateStatus.UpToDate;

            return new TombstackUpdateCheckResult(status, installed, latestVersion, latestTag, null);
        }

        private static TombstackUpdateCheckResult Failed(string error)
        {
            TombstackPlugin.Refresh();
            return new TombstackUpdateCheckResult(TombstackUpdateStatus.CheckFailed,
                TombstackPlugin.InstalledVersion, null, null, error);
        }

        private static void DeliverToAll(TombstackUpdateCheckResult result)
        {
            LastResult = result;

            // Copy and clear first: a callback is free to start another check, and it must not land
            // in the list we are currently walking.
            var callbacks = PendingCallbacks.ToArray();
            PendingCallbacks.Clear();
            foreach (var callback in callbacks) SafeInvoke(callback, result);

            Completed?.Invoke(result);
        }

        private static void Deliver(TombstackUpdateCheckResult result,
            Action<TombstackUpdateCheckResult> callback)
        {
            LastResult = result;
            SafeInvoke(callback, result);
            Completed?.Invoke(result);
        }

        private static void SafeInvoke(Action<TombstackUpdateCheckResult> callback,
            TombstackUpdateCheckResult result)
        {
            if (callback == null) return;
            try
            {
                callback(result);
            }
            catch (Exception e)
            {
                // One window throwing while it repaints must not swallow the result for the others.
                Debug.LogException(e);
            }
        }

        // -- Cache -----------------------------------------------------------

        private static bool TryReadCache(out string version, out string tag)
        {
            version = EditorPrefs.GetString(KEY_VERSION, string.Empty);
            tag = EditorPrefs.GetString(KEY_TAG, string.Empty);

            if (string.IsNullOrEmpty(version)) return false;

            string stamp = EditorPrefs.GetString(KEY_TIME, string.Empty);
            if (!DateTime.TryParse(stamp, null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out DateTime checkedUtc))
                return false;

            double age = (DateTime.UtcNow - checkedUtc).TotalHours;
            // A negative age means the clock moved backwards; treat the entry as unusable rather
            // than as valid for the next six hours plus however far the clock jumped.
            return age >= 0 && age < CacheHours;
        }

        private static void WriteCache(string version, string tag)
        {
            EditorPrefs.SetString(KEY_VERSION, version ?? string.Empty);
            EditorPrefs.SetString(KEY_TAG, tag ?? string.Empty);
            EditorPrefs.SetString(KEY_TIME, DateTime.UtcNow.ToString("O"));
        }

        /// <summary>Forgets the cached version so the next check goes to the network.</summary>
        public static void ClearCache()
        {
            EditorPrefs.DeleteKey(KEY_VERSION);
            EditorPrefs.DeleteKey(KEY_TAG);
            EditorPrefs.DeleteKey(KEY_TIME);
        }

        // -- Parsing ---------------------------------------------------------

        [Serializable]
        private class TagDto
        {
#pragma warning disable 0649 // assigned by JsonUtility
            public string name;
#pragma warning restore 0649
        }

        [Serializable]
        private class TagListDto
        {
#pragma warning disable 0649
            public TagDto[] items;
#pragma warning restore 0649
        }

        /// <summary>
        /// Highest version tag in a GitHub tag-list payload, or null when it holds none.
        ///
        /// <para>GitHub returns tags newest-commit-first, which usually — but not always — puts the
        /// highest version at the top: a patch cut on an older line lands ahead of the release it
        /// does not supersede. Comparing every tag costs nothing and removes the guess.</para>
        /// </summary>
        public static string HighestTag(string json)
        {
            string best = null;
            foreach (string tag in ReadTagNames(json))
            {
                if (!LooksLikeVersion(tag)) continue;
                if (best == null || CompareVersions(NormalizeVersion(tag), NormalizeVersion(best)) > 0)
                    best = tag;
            }
            return best;
        }

        private static List<string> ReadTagNames(string json)
        {
            var names = new List<string>();
            if (string.IsNullOrEmpty(json)) return names;

            // JsonUtility cannot parse a top-level array, so the payload is wrapped in an object.
            try
            {
                var list = JsonUtility.FromJson<TagListDto>("{\"items\":" + json + "}");
                if (list?.items != null)
                {
                    foreach (var item in list.items)
                        if (item != null && !string.IsNullOrEmpty(item.name)) names.Add(item.name);
                    if (names.Count > 0) return names;
                }
            }
            catch (Exception)
            {
                // Fall through to the manual read below.
            }

            // Manual read. "name" appears once per tag object and nowhere else in the payload —
            // the nested commit object carries "sha" and "url", not "name".
            const string needle = "\"name\"";
            int at = 0;
            while ((at = json.IndexOf(needle, at, StringComparison.Ordinal)) >= 0)
            {
                at += needle.Length;
                int colon = json.IndexOf(':', at);
                if (colon < 0) break;
                int open = json.IndexOf('"', colon + 1);
                if (open < 0) break;
                int close = json.IndexOf('"', open + 1);
                if (close < 0) break;
                names.Add(json.Substring(open + 1, close - open - 1));
                at = close + 1;
            }
            return names;
        }

        /// <summary>A tag this package is willing to install: "v1.2.3" or "1.2.3", nothing else.</summary>
        private static bool LooksLikeVersion(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return false;
            int i = (tag[0] == 'v' || tag[0] == 'V') ? 1 : 0;
            return i < tag.Length && char.IsDigit(tag[i]);
        }

        /// <summary>Strips a leading "v" and any build metadata, leaving a comparable version.</summary>
        public static string NormalizeVersion(string version)
        {
            if (string.IsNullOrEmpty(version)) return version;
            version = version.Trim();
            if (version.Length > 1 && (version[0] == 'v' || version[0] == 'V')) version = version.Substring(1);
            int plus = version.IndexOf('+');
            return plus >= 0 ? version.Substring(0, plus) : version;
        }

        /// <summary>
        /// Orders two semver strings: negative when <paramref name="a"/> is older, 0 when equal,
        /// positive when newer. Pre-release suffixes (1.2.3-rc1) sort below their release, as semver
        /// requires — otherwise an rc would forever look like an available "update".
        /// </summary>
        public static int CompareVersions(string a, string b)
        {
            SplitVersion(NormalizeVersion(a), out int[] aNums, out string aPre);
            SplitVersion(NormalizeVersion(b), out int[] bNums, out string bPre);

            for (int i = 0; i < 3; i++)
            {
                if (aNums[i] != bNums[i]) return aNums[i] < bNums[i] ? -1 : 1;
            }

            bool aIsPre = !string.IsNullOrEmpty(aPre);
            bool bIsPre = !string.IsNullOrEmpty(bPre);
            if (aIsPre && !bIsPre) return -1;
            if (!aIsPre && bIsPre) return 1;
            if (!aIsPre) return 0;

            return string.CompareOrdinal(aPre, bPre);
        }

        private static void SplitVersion(string version, out int[] numbers, out string prerelease)
        {
            numbers = new int[3];
            prerelease = null;
            if (string.IsNullOrEmpty(version)) return;

            int dash = version.IndexOf('-');
            if (dash >= 0)
            {
                prerelease = version.Substring(dash + 1);
                version = version.Substring(0, dash);
            }

            var parts = version.Split('.');
            for (int i = 0; i < 3 && i < parts.Length; i++)
                int.TryParse(parts[i], out numbers[i]);
        }
    }
}
