using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// An interface that provides application activation interoperability.
    /// </summary>
    public interface IApplicationActivator
    {
        /// <summary>
        /// Activates an <see cref="IDataset"/> instance in an external application.
        /// </summary>
        /// <param name="targetApp">The `AppName` or full URL identifying the external app to activate.</param>
        /// <param name="datasetDescriptor">The <see cref="DatasetDescriptor"/> instance to share.</param>
        /// <remarks>
        /// To share state data, use <see cref="ActivateFromDeepLink(string, Uri)"/> instead with an existing URI, or create a new URI using <see cref="IDeepLinkProvider.CreateDeepLinkAsync(DatasetDescriptor, List{string})"/>.
        /// </remarks>
        /// <returns>
        /// A task.
        /// </returns>
        Task ActivateDataset(string targetApp, DatasetDescriptor datasetDescriptor);

        /// <summary>
        /// Activates an <see cref="IProject"/> instance in an external application.
        /// </summary>
        /// <param name="targetApp">The `AppName` or full URL identifying the external app to activate.</param>
        /// <param name="projectDescriptor">The <see cref="ProjectDescriptor"/> instance to share.</param>
        /// <remarks>
        /// To share state data, use <see cref="ActivateFromDeepLink(string, Uri)"/> instead with an existing URI, or create a new URI using <see cref="IDeepLinkProvider.CreateDeepLinkAsync(ProjectDescriptor, List{string})"/>.
        /// </remarks>
        /// <returns>
        /// A task.
        /// </returns>
        Task ActivateProject(string targetApp, ProjectDescriptor projectDescriptor);

        /// <summary>
        /// Activates an <see cref="IAsset"/> instance in an external application.
        /// </summary>
        /// <param name="targetApp">The `AppName` or full URL identifying the external app to activate.</param>
        /// <param name="assetDescriptor">The <see cref="AssetDescriptor"/> instance to share.</param>
        /// <remarks>
        /// To share state data, use <see cref="ActivateFromDeepLink(string, Uri)"/> instead with an existing URI, or create a new URI using <see cref="IDeepLinkProvider.CreateDeepLinkAsync(AssetDescriptor, List{string})"/>.
        /// </remarks>
        /// <returns>
        /// A task.
        /// </returns>
        Task ActivateAsset(string targetApp, AssetDescriptor assetDescriptor);

        /// <summary>
        /// Activates an external application from a given deep link URI.
        /// </summary>
        /// <param name="targetApp">The `AppName` or full URL identifying the external app to activate.</param>
        /// <param name="uri">A deep link generated URI.</param>
        /// <exception cref="UnauthorizedAccessException">Thrown if the URI parameter doesn't match expected schemas and is flagged as a security threat or if the user has no access to the external resource this URI links to.</exception>
        void ActivateFromDeepLink(string targetApp, Uri uri);

    }
}
