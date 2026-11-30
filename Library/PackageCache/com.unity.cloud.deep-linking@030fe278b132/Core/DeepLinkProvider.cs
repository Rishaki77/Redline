using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Cloud.Common;
using Unity.Cloud.AppLinking;
using Unity.Cloud.DeepLinking.Source;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// Handles deep link generation and consumption from cloud endpoint.
    /// </summary>
    /// <example>
    /// <code source="../Samples/Documentation/Scripting/DeepLinkProviderExample.cs" region="InitializeAndShutdown"/>
    /// </example>
    public class DeepLinkProvider : IDeepLinkProvider, IApplicationActivator
    {
        static readonly UCLogger s_Logger = LoggerProvider.GetLogger<DeepLinkProvider>();

        readonly IServiceHostResolver m_ServiceHostResolver;
        readonly IUrlProcessor m_UrlProcessor;
        readonly DeepLinkInfoHttpDataSource m_DeepLinkInfoHttpDataSource;

        /// <summary>
        /// Creates a <see cref="DeepLinkProvider"/> that handles deep link generation and consumption from cloud endpoint.
        /// </summary>
        /// <param name="serviceHttpClient">An `IServiceHttpClient` instance.</param>
        /// <param name="queryArgumentsProcessor">An `QueryArgumentsProcessor` instance.</param>
        /// <param name="serviceHostResolver">An `IServiceHostResolver` instance.</param>
        /// <param name="urlProcessor">The <see cref="IUrlProcessor"/> providing platform support for application activation from a URI.</param>
        /// <param name="appNamespaceProvider">The <see cref="IAppNamespaceProvider"/> providing the app namespace segment in deep link.</param>
        public DeepLinkProvider(IServiceHttpClient serviceHttpClient, QueryArgumentsProcessor queryArgumentsProcessor, IServiceHostResolver serviceHostResolver, IUrlProcessor urlProcessor, IAppNamespaceProvider appNamespaceProvider)
        {
            m_ServiceHostResolver = serviceHostResolver;
            m_UrlProcessor = urlProcessor;
            m_DeepLinkInfoHttpDataSource = new DeepLinkInfoHttpDataSource(serviceHttpClient.WithApiSourceHeadersFromAssembly(Assembly.GetExecutingAssembly()), queryArgumentsProcessor, serviceHostResolver, urlProcessor, appNamespaceProvider);
        }

        /// <inheritdoc/>
        public async Task<Uri> CreateDeepLinkAsync(ProjectDescriptor projectDescriptor, List<string> includeUniqueNames = null)
        {
            return await m_DeepLinkInfoHttpDataSource.CreateDeepLinkAsync(projectDescriptor, includeUniqueNames);
        }

        /// <inheritdoc/>
        public async Task<Uri> CreateDeepLinkAsync(AssetDescriptor assetDescriptor, List<string> includeUniqueNames = null)
        {
            return await m_DeepLinkInfoHttpDataSource.CreateDeepLinkAsync(assetDescriptor, includeUniqueNames);
        }

        /// <inheritdoc/>
        public async Task<Uri> CreateDeepLinkAsync(DatasetDescriptor datasetDescriptor, List<string> includeUniqueNames = null)
        {
            return await m_DeepLinkInfoHttpDataSource.CreateDeepLinkAsync(datasetDescriptor, includeUniqueNames);
        }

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
        public async Task<DeepLinkInfo> GetDeepLinkInfoAsync(Uri uri)
        {
            var deepLinkInfoSource = await m_DeepLinkInfoHttpDataSource.GetDeepLinkInfoAsync(uri);
            return new DeepLinkInfo(deepLinkInfoSource);
        }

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
        public async Task<DeepLinkInfo> GetDeepLinkInfoAsync(TokenId linkTokenId)
        {
            var deepLinkInfoSource = await m_DeepLinkInfoHttpDataSource.GetDeepLinkInfoAsync(linkTokenId);
            return new DeepLinkInfo(deepLinkInfoSource);
        }

        /// <inheritdoc/>
        public async Task ActivateProject(string targetApp, ProjectDescriptor projectDescriptor)
        {
            var uri =  await CreateDeepLinkAsync(projectDescriptor, new List<string>());
            TryActivateFromDeepLink(targetApp, uri);
        }

        /// <inheritdoc/>
        public async Task ActivateAsset(string targetApp, AssetDescriptor assetDescriptor)
        {
            var uri =  await CreateDeepLinkAsync(assetDescriptor, new List<string>());
            TryActivateFromDeepLink(targetApp, uri);
        }

        /// <inheritdoc/>
        public async Task ActivateDataset(string targetApp, DatasetDescriptor datasetDescriptor)
        {
            var uri =  await CreateDeepLinkAsync(datasetDescriptor, new List<string>());
            TryActivateFromDeepLink(targetApp, uri);
        }

        /// <inheritdoc/>
        public void ActivateFromDeepLink(string targetApp, Uri uri)
        {
            TryActivateFromDeepLink(targetApp, uri);
        }

        void TryActivateFromDeepLink(string targetApp, Uri uri)
        {
            m_UrlProcessor.ProcessURL(
                LinkUtils.TryChangeDeepLinkTarget(uri, targetApp, m_ServiceHostResolver, out Uri outputUri)
                    ? outputUri.AbsoluteUri
                    : uri.AbsoluteUri);
        }

    }
}
