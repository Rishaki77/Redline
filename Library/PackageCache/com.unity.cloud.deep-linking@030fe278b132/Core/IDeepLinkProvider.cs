using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// An interface that provides deep link generation and consumption from cloud endpoints.
    /// </summary>
    public interface IDeepLinkProvider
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
        /// <example>
        /// <code source="../Samples/Documentation/Scripting/DeepLinkProviderExample.cs" region="ConsumeLink"/>
        /// </example>
        Task<DeepLinkInfo> GetDeepLinkInfoAsync(Uri uri);

        /// <summary>
        /// Creates a task that results in a <see cref="DeepLinkInfo"/> after completion.
        /// </summary>
        /// <remarks>
        /// The `linkTokenId` argument corresponing to the token id fragment of a deeplink.
        /// </remarks>
        /// <param name="linkTokenId">The received token id that will be used on cloud endpoints to retrieve the <see cref="DeepLinkInfo"/> instance.</param>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="ForbiddenException">Thrown if current user has no permission over the expected returned `deepLinkInfo.ResourceId`.</exception>
        /// <returns>
        /// A task that results in a <see cref="DeepLinkInfo"/> after completion.
        /// </returns>
        Task<DeepLinkInfo> GetDeepLinkInfoAsync(TokenId linkTokenId);

        /// <summary>
        /// Returns a cloud generated URI from a given <see cref="ProjectDescriptor"/>
        /// </summary>
        /// <param name="projectDescriptor">The <see cref="ProjectDescriptor"/> instance to share as a link.</param>
        /// <param name="includeUniqueNames">The filtered list of unique name of <see cref="QueryArgumentHandler{T}"/> to invoke. If no value is provided, all will be invoked.</param>
        /// <returns>
        /// A task that results in a URI after completion.
        /// </returns>
        Task<Uri> CreateDeepLinkAsync(ProjectDescriptor projectDescriptor, List<string> includeUniqueNames = null);

        /// <summary>
        /// Returns a cloud generated URI from a given <see cref="AssetDescriptor"/>
        /// </summary>
        /// <param name="assetDescriptor">The <see cref="AssetDescriptor"/> instance to share as a link.</param>
        /// <param name="includeUniqueNames">The filtered list of unique name of <see cref="QueryArgumentHandler{T}"/> to invoke. If no value is provided, all will be invoked.</param>
        /// <returns>
        /// A task that results in a URI after completion.
        /// </returns>
        Task<Uri> CreateDeepLinkAsync(AssetDescriptor assetDescriptor, List<string> includeUniqueNames = null);

        /// <summary>
        /// Returns a cloud generated URI from a given <see cref="DatasetDescriptor"/>
        /// </summary>
        /// <param name="datasetDescriptor">The <see cref="DatasetDescriptor"/> instance to share as a link.</param>
        /// <param name="includeUniqueNames">The filtered list of unique name of <see cref="QueryArgumentHandler{T}"/> to invoke. If no value is provided, all will be invoked.</param>
        /// <returns>
        /// A task that results in a URI after completion.
        /// </returns>
        Task<Uri> CreateDeepLinkAsync(DatasetDescriptor datasetDescriptor, List<string> includeUniqueNames = null);

    }
}
