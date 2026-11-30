using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Cloud.AppLinking;
using Unity.Cloud.AppLinking.Runtime;
using Unity.Cloud.Common;
using Unity.Cloud.Common.Runtime;
using Unity.Cloud.DeepLinking.Source;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Creates Editor Deeplinks <c>https://link.unity.com/hub/…</c> and consumes
    /// <c>com.unity.editor://editor/{handlerNamespace}/{token}</c> URIs in the Editor.
    /// Implements <see cref="IEditorDeeplinkProvider"/> by composing <see cref="DeepLinkInfoHttpDataSource"/> with Editor-typical HTTP and URL wiring.
    /// </summary>
    /// <remarks>
    /// To receive <c>com.unity.editor://editor/{handlerNamespace}/*</c> in the Editor, decorate a public static method with
    /// <c>DeeplinkHandlerAttribute</c> (Unity 6.3+). See Unity documentation for
    /// <a href="https://docs.unity3d.com/6000.3/Documentation/ScriptReference/DeeplinkHandlerAttribute.html">DeeplinkHandlerAttribute</a>.
    /// Static <see cref="DeeplinkHandlerAttribute"/> entry points must obtain an <see cref="IEditorDeeplinkProvider"/> instance (for example from a session or window) to call <see cref="TryConsumeEditorDeeplinkAsync(System.Uri,System.Threading.CancellationToken)"/>.
    /// </remarks>
    public sealed class EditorDeeplinkProvider : IEditorDeeplinkProvider
    {
        /// <summary>
        /// Canonical all-zero GUID string used for organization and project ids when an editor share link must not be tied
        /// to a real Unity Cloud project (same as <see cref="Guid.Empty"/> <c>D</c> format). Matches <see cref="ProjectId.None"/>.
        /// </summary>
        internal const string UnscopedCloudResourceId = "00000000-0000-0000-0000-000000000000";

        /// <summary>
        /// <see cref="ProjectDescriptor"/> with all-zero GUID organization and project ids for both segments,
        /// for use with <see cref="CreateEditorDeeplinkAsync(string,System.Nullable{ProjectDescriptor},System.Collections.Generic.List{string},System.Threading.CancellationToken)"/> when <c>project</c> is null (no specific cloud project).
        /// </summary>
        internal static ProjectDescriptor DefaultProjectDescriptor { get; } =
            new ProjectDescriptor(new OrganizationId(UnscopedCloudResourceId), new ProjectId(UnscopedCloudResourceId));

        /// <summary>
        /// Default hostname for Hub share URLs built by this assembly (<c>link.unity.com</c>).
        /// </summary>
        internal const string DefaultHubHost = "link.unity.com";

        readonly DeepLinkInfoHttpDataSource m_DeepLinkInfoHttpDataSource;
        readonly IQueryArgumentsProcessor m_QueryArgumentsProcessor;

        /// <summary>
        /// Creates an Editor deep link provider that shares the same cloud link–sharing and query-argument wiring as typical Editor tooling.
        /// </summary>
        /// <param name="serviceHttpClient">HTTP client for link-sharing API calls.</param>
        /// <param name="serviceHostResolver">Resolves service host URLs.</param>
        /// <param name="queryArgumentsProcessor">Query registration and consumption.</param>
        /// <param name="queryArgumentsProvider">Query arguments string provider.</param>
        public EditorDeeplinkProvider(
            IServiceHttpClient serviceHttpClient,
            IServiceHostResolver serviceHostResolver,
            IQueryArgumentsProcessor queryArgumentsProcessor,
            IQueryArgumentsProvider queryArgumentsProvider)
        {
            m_QueryArgumentsProcessor = queryArgumentsProcessor;

            var client = serviceHttpClient.WithApiSourceHeadersFromAssembly(typeof(EditorDeeplinkProvider).Assembly);
            m_DeepLinkInfoHttpDataSource = new DeepLinkInfoHttpDataSource(
                client,
                serviceHostResolver,
                queryArgumentsProvider);
        }

        /// <summary>
        /// Builds a <see cref="ProjectDescriptor"/> from Unity Cloud organization and project genesis ids.
        /// </summary>
        /// <param name="organizationGenesisId">Organization genesis id (GUID string).</param>
        /// <param name="projectGenesisId">Project genesis id (GUID string).</param>
        internal static ProjectDescriptor CreateProjectDescriptorFromCloudProject(
            string organizationGenesisId,
            string projectGenesisId)
        {
            if (string.IsNullOrWhiteSpace(organizationGenesisId))
                throw new ArgumentException("Organization id must be non-empty.", nameof(organizationGenesisId));
            if (string.IsNullOrWhiteSpace(projectGenesisId))
                throw new ArgumentException("Project id must be non-empty.", nameof(projectGenesisId));

            return new ProjectDescriptor(
                new OrganizationId(organizationGenesisId.Trim()),
                new ProjectId(projectGenesisId.Trim()));
        }

        /// <summary>
        /// Builds a <see cref="ProjectDescriptor"/> from the open Editor project's Unity Cloud linkage when available.
        /// </summary>
        /// <param name="descriptor">When this method returns <see langword="true"/>, the linked cloud project descriptor; otherwise the default value.</param>
        /// <returns><see langword="true"/> when the open project is linked to Unity Cloud; otherwise <see langword="false"/>.</returns>
        public bool TryCreateProjectDescriptorFromLinkedCloudProject(out ProjectDescriptor descriptor)
        {
            return TryCreateProjectDescriptorFromLinkedCloudProjectCore(out descriptor);
        }

        static bool TryCreateProjectDescriptorFromLinkedCloudProjectCore(out ProjectDescriptor descriptor)
        {
            descriptor = default;
            var org = CloudProjectSettings.organizationId;
            var project = CloudProjectSettings.projectId;
            if (string.IsNullOrWhiteSpace(org) || string.IsNullOrWhiteSpace(project))
                return false;
            descriptor = CreateProjectDescriptorFromCloudProject(org, project);
            return true;
        }

        /// <summary>
        /// Creates an Editor deeplink with an Editor handler namespace.
        /// </summary>
        /// <param name="handlerNamespace">Handler namespace segment (must match <c>DeeplinkHandler</c>).</param>
        /// <param name="project">When null, an unscoped project descriptor is used.</param>
        /// <param name="includeUniqueNames">Optional query-handler unique names passed to the cloud API.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task that resolves to a Hub share <see cref="Uri"/> on <c>link.unity.com</c>.</returns>
        public async Task<Uri> CreateEditorDeeplinkAsync(
            string handlerNamespace,
            ProjectDescriptor? project = null,
            List<string> includeUniqueNames = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(handlerNamespace))
                throw new ArgumentException("Handler namespace must be non-empty.", nameof(handlerNamespace));

            var descriptor = project ?? DefaultProjectDescriptor;
            cancellationToken.ThrowIfCancellationRequested();
            var createdCloudLink = await m_DeepLinkInfoHttpDataSource.CreateDeepLinkAsync(descriptor, includeUniqueNames);
            return BuildEditorDeeplinkUri(createdCloudLink, handlerNamespace, descriptor);
        }

        /// <summary>
        /// Resolves a link URI against cloud endpoints and returns <see cref="DeepLinkInfo"/>.
        /// </summary>
        /// <param name="uri">The received link URI used to retrieve <see cref="DeepLinkInfo"/>.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="ForbiddenException">Thrown if the current user has no permission over the returned <see cref="DeepLinkInfo.ResourceId"/>.</exception>
        /// <returns>A task that resolves to <see cref="DeepLinkInfo"/>, or <see langword="null"/> when the link cannot be resolved.</returns>
        public async Task<DeepLinkInfo> GetEditorDeeplinkInfoAsync(Uri uri, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var deepLinkInfoSource = await m_DeepLinkInfoHttpDataSource.GetDeepLinkInfoAsync(uri);
            return ToDeepLinkInfoOrNull(deepLinkInfoSource);
        }

        /// <summary>
        /// Resolves a link token against cloud endpoints and returns <see cref="DeepLinkInfo"/>.
        /// </summary>
        /// <param name="linkTokenId">Token id fragment from an Editor deeplink.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="ForbiddenException">Thrown if the current user has no permission over the returned <see cref="DeepLinkInfo.ResourceId"/>.</exception>
        /// <returns>A task that resolves to <see cref="DeepLinkInfo"/>, or <see langword="null"/> when the link cannot be resolved.</returns>
        public async Task<DeepLinkInfo> GetEditorDeeplinkInfoAsync(TokenId linkTokenId, CancellationToken cancellationToken = default)
        {
            return await GetEditorDeeplinkInfoFromDataSourceAsync(m_DeepLinkInfoHttpDataSource, linkTokenId, cancellationToken);
        }

        static DeepLinkInfo ToDeepLinkInfoOrNull(DeepLinkInfoSource source) =>
            source == null ? null : new DeepLinkInfo(source);

        static async Task<DeepLinkInfo> GetEditorDeeplinkInfoFromDataSourceAsync(
            DeepLinkInfoHttpDataSource deepLinkInfoHttpDataSource,
            TokenId linkTokenId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var deepLinkInfoSource = await deepLinkInfoHttpDataSource.GetDeepLinkInfoAsync(linkTokenId);
            return ToDeepLinkInfoOrNull(deepLinkInfoSource);
        }

        /// <summary>
        /// Builds a Hub editor deep link URL on <see cref="DefaultHubHost"/>.
        /// </summary>
        internal static Uri BuildEditorDeeplinkWithoutCloudProjectUri(string handlerNamespace, TokenId linkToken)
        {
            if (string.IsNullOrWhiteSpace(handlerNamespace))
                throw new ArgumentException("Handler namespace must be non-empty.", nameof(handlerNamespace));
            ThrowIfInvalidPathSegment(nameof(handlerNamespace), handlerNamespace);
            var tokenString = linkToken.ToString();
            if (string.IsNullOrWhiteSpace(tokenString))
                throw new ArgumentException("Link token must be non-empty.", nameof(linkToken));
            ThrowIfInvalidPathSegment(nameof(linkToken), tokenString);

            var url = $"https://{DefaultHubHost}/hub/editor/{handlerNamespace}/{tokenString}";
            return new Uri(url, UriKind.Absolute);
        }

        /// <summary>
        /// Builds a Hub share URL scoped to a Unity Cloud–connected project on <see cref="DefaultHubHost"/>.
        /// </summary>
        internal static Uri BuildEditorDeeplinkWithCloudProjectUri(
            string cloudProjectId,
            string handlerNamespace,
            TokenId linkToken)
        {
            if (string.IsNullOrWhiteSpace(cloudProjectId))
                throw new ArgumentException("Cloud project id must be non-empty.", nameof(cloudProjectId));
            if (string.IsNullOrWhiteSpace(handlerNamespace))
                throw new ArgumentException("Handler namespace must be non-empty.", nameof(handlerNamespace));
            ThrowIfInvalidPathSegment(nameof(cloudProjectId), cloudProjectId);
            ThrowIfInvalidPathSegment(nameof(handlerNamespace), handlerNamespace);
            var tokenString = linkToken.ToString();
            if (string.IsNullOrWhiteSpace(tokenString))
                throw new ArgumentException("Link token must be non-empty.", nameof(linkToken));
            ThrowIfInvalidPathSegment(nameof(linkToken), tokenString);

            var url = $"https://{DefaultHubHost}/hub/project/{cloudProjectId}/{handlerNamespace}/{tokenString}";
            return new Uri(url, UriKind.Absolute);
        }

        static Uri BuildEditorDeeplinkUri(
            Uri createdCloudLink,
            string handlerNamespace,
            ProjectDescriptor projectDescriptor)
        {
            if (!LinkUtils.TryExtractArguments(createdCloudLink, out var tokenId, out _))
                throw new InvalidOperationException($"Could not read link token from created URI: {createdCloudLink}");

            if (projectDescriptor.Equals(DefaultProjectDescriptor))
                return BuildEditorDeeplinkWithoutCloudProjectUri(handlerNamespace, tokenId);

            var cloudProjectId = projectDescriptor.ProjectId.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(cloudProjectId))
                throw new InvalidOperationException("Scoped project descriptor must include a non-empty project id for Hub /hub/project/… URLs.");

            return BuildEditorDeeplinkWithCloudProjectUri(cloudProjectId, handlerNamespace, tokenId);
        }

        /// <summary>
        /// Resolves the token in an Editor deeplink and applies registered query arguments.
        /// </summary>
        /// <param name="editorDeeplink">The Editor deeplink URI forwarded to a <c>DeeplinkHandler</c> handler.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task that resolves to <see cref="DeepLinkInfo"/> when consumed, or <see langword="null"/> when the link is not consumed.</returns>
        public async Task<DeepLinkInfo> TryConsumeEditorDeeplinkAsync(
            Uri editorDeeplink,
            CancellationToken cancellationToken = default)
        {
            return await TryConsumeEditorDeeplinkCoreAsync(editorDeeplink, m_DeepLinkInfoHttpDataSource, m_QueryArgumentsProcessor, cancellationToken);
        }

        static async Task<DeepLinkInfo> TryConsumeEditorDeeplinkCoreAsync(
            Uri editorDeeplink,
            DeepLinkInfoHttpDataSource deepLinkInfoHttpDataSource,
            IQueryArgumentsProcessor queryArgumentsProcessor,
            CancellationToken cancellationToken)
        {
            if (deepLinkInfoHttpDataSource == null)
                throw new ArgumentNullException(nameof(deepLinkInfoHttpDataSource));

            if (!TryGetTokenIdFromEditorDeeplink(editorDeeplink, out var tokenId))
                return null;

            var deepLinkInfo = await GetEditorDeeplinkInfoFromDataSourceAsync(deepLinkInfoHttpDataSource, tokenId, cancellationToken);
            if (deepLinkInfo == null)
                return null;

            if (deepLinkInfo.ResourceType == DeepLinkResourceType.Project &&
                TryGetProjectIdFromProjectDeepLinkResourceId(deepLinkInfo.ResourceId, out var deepLinkProjectId) &&
                !IsProjectDeepLinkAllowedForOpenEditor(deepLinkProjectId))
            {
                UnityEngine.Debug.LogWarning(
                    "Editor deep link was not consumed because its cloud project id does not match the open Unity project (or the Editor project is not linked to Unity Cloud). " +
                    $"Link project id: \"{deepLinkProjectId}\". Open project cloud id: \"{CloudProjectSettings.projectId}\".");
                return null;
            }

            if (queryArgumentsProcessor != null && !string.IsNullOrEmpty(deepLinkInfo.QueryArguments))
                queryArgumentsProcessor.Process(deepLinkInfo);

            return deepLinkInfo;
        }

        /// <summary>
        /// Extracts the link token from an Editor deeplink URI forwarded to a <c>DeeplinkHandler</c> handler.
        /// </summary>
        internal static bool TryGetTokenIdFromEditorDeeplink(Uri editorDeeplink, out TokenId tokenId)
        {
            tokenId = TokenId.None;
            if (editorDeeplink == null || string.IsNullOrEmpty(editorDeeplink.AbsolutePath))
                return false;

            var segments = editorDeeplink.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length < 2)
                return false;

            var last = segments[segments.Length - 1];
            if (string.IsNullOrEmpty(last))
                return false;

            tokenId = new TokenId(last);
            return true;
        }

        static bool TryGetProjectIdFromProjectDeepLinkResourceId(ResourceId resourceId, out string projectIdSegment)
        {
            projectIdSegment = null;
            var raw = (string)resourceId;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            var idx = raw.IndexOf(',');
            if (idx <= 0 || idx >= raw.Length - 1)
                return false;

            projectIdSegment = raw.Substring(idx + 1).Trim();
            return !string.IsNullOrWhiteSpace(projectIdSegment);
        }

        static bool IsUnscopedCloudResourceId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            if (string.Equals(value.Trim(), UnscopedCloudResourceId, StringComparison.OrdinalIgnoreCase))
                return true;
            return Guid.TryParse(value, out var g) && g == Guid.Empty;
        }

        static bool CloudProjectIdsMatch(string deepLinkProjectId, string linkedCloudProjectId)
        {
            if (string.IsNullOrWhiteSpace(deepLinkProjectId) || string.IsNullOrWhiteSpace(linkedCloudProjectId))
                return false;
            if (string.Equals(deepLinkProjectId.Trim(), linkedCloudProjectId.Trim(), StringComparison.OrdinalIgnoreCase))
                return true;
            return Guid.TryParse(deepLinkProjectId, out var a) &&
                Guid.TryParse(linkedCloudProjectId, out var b) &&
                a == b;
        }

        static bool IsProjectDeepLinkAllowedForOpenEditor(string deepLinkProjectId)
        {
            if (IsUnscopedCloudResourceId(deepLinkProjectId))
                return true;

            var linked = CloudProjectSettings.projectId;
            if (string.IsNullOrWhiteSpace(linked))
                return false;

            return CloudProjectIdsMatch(deepLinkProjectId, linked);
        }

        static void ThrowIfInvalidPathSegment(string paramName, string value)
        {
            if (value.IndexOf('/') >= 0 || value.IndexOf('\\') >= 0 || value.IndexOf('?', StringComparison.Ordinal) >= 0)
                throw new ArgumentException("Value must not contain '/', '\\', or '?'.", paramName);
        }
    }
}
