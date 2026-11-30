using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Unity.Cloud.DeepLinking;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Detects the active version control system for the open Unity project and captures
    /// its current state into an <see cref="EditorVcsQueryState"/> instance.
    /// </summary>
    /// <remarks>
    /// Supports Git and Unity Version Control (UVCS / PlasticSCM). Detection is attempted
    /// in order: Git first, then UVCS.
    /// </remarks>
    internal static class EditorVcsQueryUtility
    {
        const string k_CmDefaultPathMac = "/usr/local/bin/cm";
        const string k_CmDefaultPathLinux = "/usr/bin/cm";
        const string k_CmDefaultPathWin = @"C:\Program Files\PlasticSCM5\client\cm.exe";

        static readonly Regex s_UvcsChangesetRegex = new Regex(@"cs:(\d+)", RegexOptions.Compiled);

        static EditorVcsQueryState s_CachedInfo;
        static bool s_HasDetected;

        /// <summary>
        /// Builds a <see cref="QueryArgumentHandler{T}"/> that detects VCS state on share
        /// and forwards it to the consumer on consume.
        /// </summary>
        /// <param name="onConsumed">Optional callback invoked with deserialized VCS info when a link
        /// is consumed. There is no default apply action — VCS info is informational for the receiver.</param>
        /// <returns>A <see cref="QueryArgumentHandler{EditorVcsQueryState}"/> registered with <see cref="EditorVcsQueryState.HandlerUniqueName"/>.</returns>
        public static QueryArgumentHandler<EditorVcsQueryState> CreateQueryArgumentHandler(
            Action<EditorVcsQueryState> onConsumed = null)
        {
            return new QueryArgumentHandler<EditorVcsQueryState>(
                EditorVcsQueryState.HandlerUniqueName,
                Detect,
                data =>
                {
                    if (data == null)
                        return;
                    onConsumed?.Invoke(data);
                });
        }

        /// <summary>
        /// Detects the active VCS for the current Unity project.
        /// Git is attempted first; if not detected, UVCS is attempted.
        /// The result is cached until <see cref="ClearCache"/> is called or the Editor
        /// reloads the domain (script recompilation, play mode, etc.).
        /// </summary>
        /// <returns>
        /// A populated <see cref="EditorVcsQueryState"/> when a supported VCS is detected;
        /// <see langword="null"/> otherwise.
        /// </returns>
        public static EditorVcsQueryState Detect()
        {
            if (s_HasDetected)
                return s_CachedInfo;

            s_CachedInfo = DetectGit() ?? DetectUvcs();
            s_HasDetected = true;
            return s_CachedInfo;
        }

        /// <summary>
        /// Clears the cached VCS detection result so the next call to <see cref="Detect"/>
        /// re-runs the detection.
        /// </summary>
        public static void ClearCache()
        {
            s_CachedInfo = null;
            s_HasDetected = false;
        }

        /// <summary>
        /// Returns <see langword="true"/> when <paramref name="info"/> describes a Git remote
        /// whose URL embeds HTTP credentials (e.g. <c>https://user:&lt;token&gt;@host/repo.git</c>).
        /// Used by callers that produce shareable deep links to refuse leaking those credentials
        /// to anyone the link is shared with.
        /// </summary>
        /// <remarks>
        /// Only HTTP and HTTPS Git URLs are considered: SSH and SCP-style remotes (<c>git@host:path</c>
        /// or <c>ssh://user@host/path</c>) use SSH key authentication and cannot carry a password.
        /// UVCS connection strings (<c>repo@orgId@unity</c>) are also exempt — <c>cm</c> does not
        /// emit credentials in them.
        /// </remarks>
        /// <param name="info">VCS state to inspect, typically from <see cref="Detect"/>.</param>
        public static bool HasEmbeddedHttpCredentials(EditorVcsQueryState info)
        {
            if (info == null || info.Vcs != "git" || string.IsNullOrEmpty(info.Url))
                return false;

            if (!Uri.TryCreate(info.Url, UriKind.Absolute, out var uri))
                return false;

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                return false;

            return !string.IsNullOrEmpty(uri.UserInfo);
        }

        /// <summary>
        /// Attempts to detect a Git repository at or above the current project directory.
        /// </summary>
        /// <returns>
        /// A populated <see cref="EditorVcsQueryState"/> with <see cref="EditorVcsQueryState.Vcs"/> set to
        /// <c>"git"</c> when a Git remote is configured; <see langword="null"/> otherwise.
        /// </returns>
        public static EditorVcsQueryState DetectGit()
        {
            var url = RunCommand("git", "config --get remote.origin.url");
            if (string.IsNullOrEmpty(url))
                return null;

            var toplevel = RunCommand("git", "rev-parse --show-toplevel");
            var projectPath = RemoveProjectDirectory(toplevel);

            var info = EditorVcsQueryState.CreateEmpty();
            info.Vcs = "git";
            info.Url = url;
            info.Branch = RunCommand("git", "rev-parse --abbrev-ref HEAD") ?? string.Empty;
            info.Head = RunCommand("git", "rev-parse --short HEAD") ?? string.Empty;
            info.ProjectPath = projectPath;
            return info;
        }

        /// <summary>
        /// Attempts to detect a UVCS (Unity Version Control / PlasticSCM) workspace.
        /// </summary>
        /// <returns>
        /// A populated <see cref="EditorVcsQueryState"/> with <see cref="EditorVcsQueryState.Vcs"/> set to
        /// <c>"uvcs"</c> when a UVCS workspace is active; <see langword="null"/> otherwise.
        /// </returns>
        public static EditorVcsQueryState DetectUvcs()
        {
            var cmPath = ResolveCmPath();
            if (cmPath == null)
                return null;

            var status = RunCommand(cmPath, "status --header");
            if (string.IsNullOrEmpty(status) || status.Contains("is not in a workspace"))
                return null;

            // UVCS status --header format: "<branch>@<repo>@<server>\n  cs:NNN ..."
            var parts = status.Split('@');
            if (parts.Length < 3)
                return null;

            var branch = parts[0].Trim();
            var repo = parts[1].Trim();
            var server = parts[2].Trim();

            var csMatch = s_UvcsChangesetRegex.Match(parts.Length > 3 ? parts[3] : status);
            var head = csMatch.Success ? csMatch.Groups[1].Value : string.Empty;

            var workspacePath = RunCommand(cmPath, "gwp . --format={wkpath}");
            var projectPath = RemoveProjectDirectory(workspacePath);

            var info = EditorVcsQueryState.CreateEmpty();
            info.Vcs = "uvcs";
            info.Url = $"{repo}@{server}@unity";
            info.Branch = branch;
            info.Head = head;
            info.Repo = $"{repo}@{server}";
            info.ProjectPath = projectPath;
            return info;
        }

        /// <summary>
        /// Resolves the path to the UVCS <c>cm</c> executable, checking the default install
        /// location first, then the Unity Hub external-modules location.
        /// </summary>
        /// <returns>The path to the <c>cm</c> executable, or <see langword="null"/> when not found.</returns>
        internal static string ResolveCmPath()
        {
#if UNITY_EDITOR_WIN
            var defaultPath = k_CmDefaultPathWin;
#elif UNITY_EDITOR_LINUX
            var defaultPath = k_CmDefaultPathLinux;
#else
            var defaultPath = k_CmDefaultPathMac;
#endif
            if (File.Exists(defaultPath))
                return defaultPath;

#if UNITY_EDITOR_WIN
            var username = Environment.GetEnvironmentVariable("USERNAME")
                        ?? Environment.GetEnvironmentVariable("USER")
                        ?? string.Empty;
            var fallback = $@"C:\Users\{username}\AppData\Roaming\UnityHub\external-modules\plastic\client\cm.exe";
#elif UNITY_EDITOR_LINUX
            var home = Environment.GetEnvironmentVariable("HOME") ?? string.Empty;
            var fallback = Path.Combine(home, ".config", "unityhub",
                "external-modules", "plastic", "client", "cm");
#else
            var home = Environment.GetEnvironmentVariable("HOME") ?? string.Empty;
            var fallback = Path.Combine(home, "Library", "Application Support",
                "UnityHub", "external-modules", "plastic", "client", "cm");
#endif
            return File.Exists(fallback) ? fallback : null;
        }

        /// <summary>
        /// Runs an external command synchronously and returns trimmed stdout,
        /// or <see langword="null"/> on failure or non-zero exit code.
        /// </summary>
        /// <param name="command">Executable name or full path.</param>
        /// <param name="arguments">Command-line arguments string.</param>
        internal static string RunCommand(string command, string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo(command)
                {
                    Arguments = arguments,
                    WorkingDirectory = Directory.GetCurrentDirectory(),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var process = new Process())
                {
                    process.StartInfo = startInfo;
                    process.Start();

                    // Read stdout before WaitForExit to avoid pipe deadlock.
                    var stdout = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    if (process.ExitCode != 0)
                        return null;

                    return stdout.TrimEnd('\r', '\n', ' ');
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // Executable not found — expected when VCS tool is not installed.
                return null;
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"Unity Deep Linking: VCS command '{command} {arguments}' failed: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Returns the path of the Unity project directory relative to
        /// <paramref name="workspaceRoot"/>. Returns <see cref="string.Empty"/>
        /// when the project is at the workspace root or when <paramref name="workspaceRoot"/>
        /// is null or empty.
        /// </summary>
        /// <param name="workspaceRoot">Absolute path to the VCS workspace root.</param>
        internal static string RemoveProjectDirectory(string workspaceRoot)
        {
            if (string.IsNullOrEmpty(workspaceRoot))
                return string.Empty;

            var projectDir = Directory.GetCurrentDirectory();

#if UNITY_EDITOR_WIN
            var normalizedRoot = workspaceRoot.Replace('/', '\\');
            var normalizedProject = projectDir.Replace('/', '\\');
            var comparison = StringComparison.OrdinalIgnoreCase;
#else
            var normalizedRoot = workspaceRoot;
            var normalizedProject = projectDir;
            var comparison = StringComparison.Ordinal;
#endif
            if (!normalizedProject.StartsWith(normalizedRoot, comparison))
                return string.Empty;

            var relative = normalizedProject
                .Substring(normalizedRoot.Length)
                .Trim(Path.DirectorySeparatorChar);

            return relative;
        }
    }
}
