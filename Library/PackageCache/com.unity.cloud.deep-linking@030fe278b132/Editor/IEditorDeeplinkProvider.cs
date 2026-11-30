using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Cloud.Common;
using Unity.Cloud.DeepLinking;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Editor-focused deep linking: creation of sharable Editor deeplink, consumption of <c>com.unity.editor://…</c> links,
    /// and helpers for the linked Unity Cloud project.
    /// </summary>
    public interface IEditorDeeplinkProvider
    {
        /// <summary>
        /// Creates an Editor deeplink with an Editor handler namespace.
        /// </summary>
        /// <param name="handlerNamespace">Handler namespace segment (must match <c>DeeplinkHandler</c>).</param>
        /// <param name="project">When null, an unscoped project descriptor is used.</param>
        /// <param name="includeUniqueNames">Optional query-handler unique names passed to the cloud API.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task that resolves to a Hub share <see cref="Uri"/> on <c>link.unity.com</c>.</returns>
        Task<Uri> CreateEditorDeeplinkAsync(
            string handlerNamespace,
            ProjectDescriptor? project = null,
            List<string> includeUniqueNames = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves a link URI against cloud endpoints and returns <see cref="DeepLinkInfo"/>.
        /// </summary>
        /// <param name="uri">The received link URI used to retrieve <see cref="DeepLinkInfo"/>.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="ForbiddenException">Thrown if the current user has no permission over the returned <see cref="DeepLinkInfo.ResourceId"/>.</exception>
        /// <returns>A task that resolves to <see cref="DeepLinkInfo"/>, or <see langword="null"/> when the link cannot be resolved.</returns>
        Task<DeepLinkInfo> GetEditorDeeplinkInfoAsync(Uri uri, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves a link token against cloud endpoints and returns <see cref="DeepLinkInfo"/>.
        /// </summary>
        /// <param name="linkTokenId">Token id fragment from an Editor deeplink.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="ForbiddenException">Thrown if the current user has no permission over the returned <see cref="DeepLinkInfo.ResourceId"/>.</exception>
        /// <returns>A task that resolves to <see cref="DeepLinkInfo"/>, or <see langword="null"/> when the link cannot be resolved.</returns>
        Task<DeepLinkInfo> GetEditorDeeplinkInfoAsync(TokenId linkTokenId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Resolves the token in an Editor deeplink and applies registered query arguments.
        /// </summary>
        /// <param name="editorDeeplink">The Editor deeplink URI forwarded to a <c>DeeplinkHandler</c> handler.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task that resolves to <see cref="DeepLinkInfo"/> when consumed, or <see langword="null"/> when the link is not consumed.</returns>
        Task<DeepLinkInfo> TryConsumeEditorDeeplinkAsync(Uri editorDeeplink, CancellationToken cancellationToken = default);

        /// <summary>
        /// Builds a <see cref="ProjectDescriptor"/> from the open Editor project's Unity Cloud linkage when available.
        /// </summary>
        /// <param name="descriptor">When this method returns <see langword="true"/>, the linked cloud project descriptor; otherwise the default value.</param>
        /// <returns><see langword="true"/> when the open project is linked to Unity Cloud; otherwise <see langword="false"/>.</returns>
        bool TryCreateProjectDescriptorFromLinkedCloudProject(out ProjectDescriptor descriptor);
    }
}
