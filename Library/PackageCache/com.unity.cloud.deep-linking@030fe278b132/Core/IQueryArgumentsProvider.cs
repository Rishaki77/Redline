using System.Collections.Generic;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// Builds query-argument strings for deep link creation (encoding for the link-sharing API) for project, asset, and dataset resources.
    /// </summary>
    public interface IQueryArgumentsProvider
    {
        /// <summary>
        /// Invokes registered <see cref="QueryArgumentHandler{T}"/> instances for <see cref="DeepLinkResourceType.Project"/> to build the query string.
        /// </summary>
        /// <param name="projectDescriptor">The project descriptor used for link creation.</param>
        /// <param name="includeUniqueNames">Optional filter of handler unique names; when null, all handlers run.</param>
        /// <returns>The encoded query string, or null when no handlers apply.</returns>
        string GetQueryArguments(ProjectDescriptor projectDescriptor, List<string> includeUniqueNames = null);

        /// <summary>
        /// Invokes registered <see cref="QueryArgumentHandler{T}"/> instances for <see cref="DeepLinkResourceType.Asset"/> to build the query string.
        /// </summary>
        /// <param name="assetDescriptor">The asset descriptor used for link creation.</param>
        /// <param name="includeUniqueNames">Optional filter of handler unique names; when null, all handlers run.</param>
        /// <returns>The encoded query string, or null when no handlers apply.</returns>
        string GetQueryArguments(AssetDescriptor assetDescriptor, List<string> includeUniqueNames = null);

        /// <summary>
        /// Invokes registered <see cref="QueryArgumentHandler{T}"/> instances for <see cref="DeepLinkResourceType.Dataset"/> to build the query string.
        /// </summary>
        /// <param name="datasetDescriptor">The dataset descriptor used for link creation.</param>
        /// <param name="includeUniqueNames">Optional filter of handler unique names; when null, all handlers run.</param>
        /// <returns>The encoded query string, or null when no handlers apply.</returns>
        string GetQueryArguments(DatasetDescriptor datasetDescriptor, List<string> includeUniqueNames = null);
    }
}
