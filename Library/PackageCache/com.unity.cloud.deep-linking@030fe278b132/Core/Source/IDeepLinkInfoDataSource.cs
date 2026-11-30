using System;
using System.Threading.Tasks;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking.Source
{
    /// <summary>
    /// An interface that provides deep link generation and consumption from cloud endpoints.
    /// </summary>
    interface IDeepLinkInfoDataSource
    {
        /// <summary>
        /// Creates a task that results in a <see cref="DeepLinkInfo"/> after completion.
        /// </summary>
        /// <param name="uri">The received link, in URI format, that will be used on cloud endpoints to retrieve the <see cref="DeepLinkInfo"/> instance.</param>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="ForbiddenException">Thrown if current user has no permission over the expected returned `deepLinkInfo.ResourceId`.</exception>
        /// <returns>
        /// A task that results in a <see cref="DeepLinkInfo"/> after completion.
        /// </returns>
        Task<DeepLinkInfoSource> GetDeepLinkInfoAsync(Uri uri);

        /// <summary>
        /// Creates a task that results in a <see cref="DeepLinkInfo"/> after completion.
        /// </summary>
        /// <remarks>
        /// The `linkTokenId` argument provided can either be a URL string, or the token id fragment.
        /// </remarks>
        /// <param name="linkTokenId">The received token id that will be used on cloud endpoints to retrieve the <see cref="DeepLinkInfo"/> instance.</param>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="ForbiddenException">Thrown if current user has no permission over the expected returned `deepLinkInfo.ResourceId`.</exception>
        /// <returns>
        /// A task that results in a <see cref="DeepLinkInfo"/> after completion.
        /// </returns>
        Task<DeepLinkInfoSource> GetDeepLinkInfoAsync(TokenId linkTokenId);
    }
}
