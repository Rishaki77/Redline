using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Unity.Cloud.AppLinking;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking.Source
{
    /// <inheritdoc/>
    class DeepLinkInfoHttpDataSource : IDeepLinkInfoDataSource
    {
        static readonly UCLogger s_Logger = LoggerProvider.GetLogger<DeepLinkProvider>();

        readonly IServiceHttpClient m_ServiceHttpClient;
        readonly IServiceHostResolver m_ServiceHostResolver;
        readonly IQueryArgumentsProvider m_QueryArgumentsProvider;
        readonly IUrlProcessor m_UrlProcessor;

        const string k_DocumentationUriScheme = "https://";
        const string k_DocumentationUrlLatest = "docs.unity3d.com/Packages/com.unity.cloud.deep-linking@latest/index.html";

        const string k_LinksUrlSegment = "/app-linking/v1/links";
        const string k_LinkUrlSegment = "/app-linking/v1/link/";
        const string k_ServiceLinkUrlSegment = "/link/";

        readonly IAppNamespaceProvider m_AppNamespaceProvider;

        /// <summary>
        /// Creates a <see cref="DeepLinkInfoHttpDataSource"/> that handles deep link generation and consumption from cloud endpoint.
        /// </summary>
        /// <param name="serviceHttpClient">An `IServiceHttpClient` instance.</param>
        /// <param name="queryArgumentsProcessor">An `QueryArgumentsProcessor` instance.</param>
        /// <param name="serviceHostResolver">An `IServiceHostResolver` instance.</param>
        /// <param name="urlProcessor">The <see cref="IUrlProcessor"/> providing platform support for application activation from a URI.</param>
        /// <param name="appNamespaceProvider">The <see cref="IAppNamespaceProvider"/> providing the app namespace segment in deep link.</param>
        public DeepLinkInfoHttpDataSource(IServiceHttpClient serviceHttpClient, QueryArgumentsProcessor queryArgumentsProcessor, IServiceHostResolver serviceHostResolver, IUrlProcessor urlProcessor, IAppNamespaceProvider appNamespaceProvider)
        {
            m_ServiceHostResolver = serviceHostResolver;
            m_ServiceHttpClient = serviceHttpClient;
            m_QueryArgumentsProvider = queryArgumentsProcessor;
            m_UrlProcessor = urlProcessor;
            m_AppNamespaceProvider = appNamespaceProvider;
        }

        /// <summary>
        /// Creates a <see cref="DeepLinkInfoHttpDataSource"/> that handles deep link generation and consumption from cloud endpoint
        /// with only HTTP, host resolution, and query encoding via <see cref="IQueryArgumentsProvider"/>. Optional URL and app-namespace dependencies are omitted.
        /// </summary>
        /// <remarks>
        /// Because <see cref="IUrlProcessor"/> and <see cref="IAppNamespaceProvider"/> are not supplied, host URL rewriting is skipped and the cloud response URL is not
        /// rewritten for app namespace (the generic link URL is preserved). Asset and dataset links use the same <paramref name="queryArgumentsProvider"/>; implementations may return null or empty query strings for resource types they do not encode.
        /// </remarks>
        /// <param name="serviceHttpClient">An <c>IServiceHttpClient</c> instance.</param>
        /// <param name="serviceHostResolver">An <c>IServiceHostResolver</c> instance.</param>
        /// <param name="queryArgumentsProvider">Encodes query arguments for project, asset, and dataset link creation.</param>
        public DeepLinkInfoHttpDataSource(
            IServiceHttpClient serviceHttpClient,
            IServiceHostResolver serviceHostResolver,
            IQueryArgumentsProvider queryArgumentsProvider)
        {
            m_ServiceHttpClient = serviceHttpClient;
            m_ServiceHostResolver = serviceHostResolver;
            m_QueryArgumentsProvider = queryArgumentsProvider;
            m_UrlProcessor = null;
            m_AppNamespaceProvider = null;
        }

        /// <inheritdoc/>
        public async Task<DeepLinkInfoSource> GetDeepLinkInfoAsync(Uri uri)
        {
            if (LinkUtils.TryExtractArguments(uri, out TokenId tokenId, out string appName))
            {
                var deepLinkInfo = await GetDeepLinkInfoAsync(tokenId);
                return deepLinkInfo;
            }
            else
            {
                s_Logger.LogInformation($"Cannot extract required tokenId from provided Uri: {uri.OriginalString}.");
                return null;
            }
        }

        /// <inheritdoc/>
        public async Task<DeepLinkInfoSource> GetDeepLinkInfoAsync(TokenId linkTokenId)
        {
            // If string value is full url, extract tokenId
            if (Uri.TryCreate(linkTokenId.ToString(), UriKind.Absolute, out Uri uri))
            {
                if (LinkUtils.TryExtractArguments(uri, out TokenId tokenId, out string _))
                {
                    linkTokenId = tokenId;
                }
                else
                {
                    s_Logger.LogInformation($"Cannot extract tokenId from provided argument: {linkTokenId}");
                    return await Task.FromResult<DeepLinkInfoSource>(null);
                }
            }
            return await GetDeepLinkInfoCallEndpointAsync(linkTokenId);
        }

        /// <inheritdoc/>
        async Task<DeepLinkInfoSource> GetDeepLinkInfoCallEndpointAsync(TokenId linkTokenId)
        {
            var requestUri = m_ServiceHostResolver.GetResolvedRequestUri($"{k_LinksUrlSegment}/{linkTokenId}");
            var response = await m_ServiceHttpClient.GetAsync(requestUri);
            return await response.JsonDeserializeAsync<DeepLinkInfoSource>();
        }

        /// <inheritdoc/>
        public async Task<Uri> CreateDeepLinkAsync(ProjectDescriptor projectDescriptor, List<string> includeUniqueNames = null)
        {
            var resourceIdString = ProjectDescriptorToString(projectDescriptor);
            var newDeepLinkInfo = new DeepLinkInfoSource()
            {
                ResourceId = resourceIdString,
                ResourceType = DeepLinkResourceType.Project.ToString(),
                QueryArguments = m_QueryArgumentsProvider.GetQueryArguments(projectDescriptor, includeUniqueNames)
            };
            var uri = await CreateDeepLinkAsync(newDeepLinkInfo);
            var hostUrl = m_UrlProcessor?.HostUrl;
            if (!string.IsNullOrEmpty(hostUrl) && LinkUtils.TryChangeDeepLinkTarget(uri, hostUrl, m_ServiceHostResolver, out Uri outputUri))
            {
                return outputUri;
            }
            return uri;
        }

        /// <inheritdoc/>
        public async Task<Uri> CreateDeepLinkAsync(AssetDescriptor assetDescriptor, List<string> includeUniqueNames = null)
        {
            var resourceIdString = AssetDescriptorToString(assetDescriptor);
            var newDeepLinkInfo = new DeepLinkInfoSource()
            {
                ResourceId = resourceIdString,
                ResourceType = DeepLinkResourceType.Asset.ToString(),
                QueryArguments = m_QueryArgumentsProvider.GetQueryArguments(assetDescriptor, includeUniqueNames) ?? string.Empty
            };
            var uri = await CreateDeepLinkAsync(newDeepLinkInfo);
            var hostUrl = m_UrlProcessor?.HostUrl;
            if (!string.IsNullOrEmpty(hostUrl) && LinkUtils.TryChangeDeepLinkTarget(uri, hostUrl, m_ServiceHostResolver, out Uri outputUri))
            {
                return outputUri;
            }
            return uri;
        }

        /// <inheritdoc/>
        public async Task<Uri> CreateDeepLinkAsync(DatasetDescriptor datasetDescriptor, List<string> includeUniqueNames = null)
        {
            var resourceIdString = DatasetDescriptorToString(datasetDescriptor);
            var newDeepLinkInfo = new DeepLinkInfoSource()
            {
                ResourceId = resourceIdString,
                ResourceType = DeepLinkResourceType.Dataset.ToString(),
                QueryArguments = m_QueryArgumentsProvider.GetQueryArguments(datasetDescriptor, includeUniqueNames) ?? string.Empty
            };
            var uri = await CreateDeepLinkAsync(newDeepLinkInfo);
            var hostUrl = m_UrlProcessor?.HostUrl;
            if (!string.IsNullOrEmpty(hostUrl) && LinkUtils.TryChangeDeepLinkTarget(uri, hostUrl, m_ServiceHostResolver, out Uri outputUri))
            {
                return outputUri;
            }
            return uri;
        }

        /// <summary>
        /// Creates a task that results in a URI after completion.
        /// </summary>
        /// <param name="deepLinkInfo">The <see cref="DeepLinkInfoSource"/> instance that contains information about the desired resource to share as a link and any captured parameters used to revive the resource when the link is consumed.</param>
        /// <exception cref="System.Net.Http.HttpRequestException">Thrown when the request fails to complete. See the returned StatusCode for more details.</exception>
        /// <exception cref="UnauthorizedException">Thrown when the service returns an unauthorized response.</exception>
        /// <exception cref="ConnectionException">Thrown when a connection to the service cannot be established.</exception>
        /// <exception cref="UriFormatException">Thrown when the resolved request URI is not valid.</exception>
        /// <exception cref="ForbiddenException">Thrown if current user has no permission to create a link for the provided `deepLinkInfo.ResourceId`.</exception>
        /// <returns>
        /// A task that results in a URI after completion.
        /// </returns>
        async Task<Uri> CreateDeepLinkAsync(DeepLinkInfoSource deepLinkInfo)
        {
            if (string.IsNullOrWhiteSpace(deepLinkInfo.QueryArguments))
                deepLinkInfo.QueryArguments = string.Empty;

            var deepLinkInfoStr = JsonSerialization.Serialize(deepLinkInfo);
            var contentParams = new StringContent(deepLinkInfoStr, Encoding.UTF8, "application/json");
            var requestUri = m_ServiceHostResolver.GetResolvedRequestUri(k_LinksUrlSegment);
            var response = await m_ServiceHttpClient.PostAsync(requestUri, contentParams);
            var deepLink = await response.JsonDeserializeAsync<DeepLinkJson>();
            if (deepLink?.Url == null)
            {
                throw new UriFormatException("Invalid Uri response received from cloud endpoint.");
            }
            deepLink.Url = EnsureAppNamespaceAndProviderTarget(deepLink.Url);
            if (Uri.TryCreate(deepLink.Url, UriKind.Absolute, out Uri uri))
            {
                if (m_AppNamespaceProvider != null && LinkUtils.TryExtractArguments(uri, out TokenId _, out string appId) && string.IsNullOrEmpty(appId))
                {
                    s_Logger.LogWarning($"Missing AppId on deep link creation. Please see <a href=\"{k_DocumentationUriScheme}{k_DocumentationUrlLatest}?subfolder=/manual/getting-started.html\">manual</a> for detailed information...");
                }
                return uri;
            }
            throw new UriFormatException("Invalid Uri response received from cloud endpoint.");
        }

        // Change generic {domain}/link/{linkTokenId} returned value to app specific deeplink
        string EnsureAppNamespaceAndProviderTarget(string url)
        {
            if (m_AppNamespaceProvider == null)
                return url;

            var linkTokenId = url?.TrimEnd('/').Split('/').LastOrDefault();
            var appNamespace = m_AppNamespaceProvider.GetAppNamespace();
            return m_ServiceHostResolver.GetResolvedRequestUri($"{k_LinkUrlSegment}{appNamespace}/{linkTokenId}");
        }

        static string DatasetDescriptorToString(DatasetDescriptor datasetDescriptor)
        {
            return $"{AssetDescriptorToString(datasetDescriptor.AssetDescriptor)},{datasetDescriptor.DatasetId}";
        }

        static string AssetDescriptorToString(AssetDescriptor assetDescriptor)
        {
            return $"{ProjectDescriptorToString(assetDescriptor.ProjectDescriptor)},{assetDescriptor.AssetId},{assetDescriptor.AssetVersion}";
        }

        static string ProjectDescriptorToString(ProjectDescriptor projectDescriptor)
        {
            return $"{projectDescriptor.OrganizationId},{projectDescriptor.ProjectId}";
        }
    }
}
