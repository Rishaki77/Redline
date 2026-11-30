using System;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Serializable payload capturing the version control state of the open Unity project
    /// at share time: VCS type, remote URL, branch, HEAD reference, repository name and
    /// the project sub-path within the workspace.
    /// </summary>
    /// <remarks>
    /// All string values are stored raw (not percent-encoded). Consumers that need
    /// URL-safe representations should call <see cref="Uri.EscapeDataString"/> at
    /// serialization time.
    /// Use with <see cref="EditorVcsQueryUtility"/> to populate and with a
    /// <see cref="QueryArgumentHandler{T}"/> registered on an
    /// <see cref="IQueryArgumentsProcessor"/> to include in deep links.
    /// </remarks>
    [Serializable]
    internal class EditorVcsQueryState
    {
        /// <summary>
        /// Default unique name for <see cref="QueryArgumentHandler{T}"/> registration.
        /// </summary>
        public const string HandlerUniqueName = "Editor VCS info";

        /// <summary>
        /// Identifier of the detected version control system.
        /// Known values: <c>"git"</c>, <c>"uvcs"</c>. Empty when no VCS is detected.
        /// </summary>
        public string Vcs { get; set; }

        /// <summary>
        /// Remote repository URL (raw, not percent-encoded).
        /// For Git this is <c>remote.origin.url</c>; for UVCS this is the
        /// <c>repo@server@unity</c> connection string.
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// Current branch name (raw, not percent-encoded).
        /// </summary>
        public string Branch { get; set; }

        /// <summary>
        /// Short commit or changeset identifier.
        /// For Git: abbreviated SHA-1 from <c>git rev-parse --short HEAD</c>.
        /// For UVCS: changeset number extracted from the <c>cs:NNN</c> field.
        /// </summary>
        public string Head { get; set; }

        /// <summary>
        /// Repository name. For UVCS this is the <c>repo@server</c> segment.
        /// Empty for Git.
        /// </summary>
        public string Repo { get; set; }

        /// <summary>
        /// Path of the Unity project directory relative to the VCS workspace root
        /// (raw, not percent-encoded). Empty when the project is at the workspace root.
        /// </summary>
        public string ProjectPath { get; set; }

        /// <summary>
        /// Returns a new instance with all properties set to <see cref="string.Empty"/>.
        /// </summary>
        public static EditorVcsQueryState CreateEmpty() => new EditorVcsQueryState
        {
            Vcs = string.Empty,
            Url = string.Empty,
            Branch = string.Empty,
            Head = string.Empty,
            Repo = string.Empty,
            ProjectPath = string.Empty
        };
    }
}
