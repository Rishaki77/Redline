using System;
using System.Net.Http;
using System.Threading.Tasks;
#if USE_UC_ASSETS
using Unity.Cloud.Assets;
#endif
using Unity.Cloud.Common;
using Unity.Cloud.Common.Runtime;
using Unity.Cloud.AppLinking.Runtime;
#if USE_UC_IDENTITY
using Unity.Cloud.Identity;
#endif
#if USE_UC_IDENTITY
using Unity.Cloud.Identity.Runtime;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace Unity.Cloud.DeepLinking.Documentation
{
#if USE_UC_IDENTITY && USE_UC_ASSETS || PACKAGE_DOCS_GENERATION
    #region InitializeAndShutdown

    public class DeepLinkProviderExample : MonoBehaviour
    {
        IServiceHttpClient m_ServiceHttpClient;
        ICompositeAuthenticator m_CompositeAuthenticator;
        IServiceAuthorizer ServiceAuthorizer => m_CompositeAuthenticator;
        QueryArgumentsProcessor m_QueryArgumentsProcessor;

        IDeepLinkProvider m_DeepLinkProvider;

        void Awake()
        {
            /*
            Creating an instance of the DeepLinkProvider requires many different components:
                - IServiceHttpClient to communicate with Unity Cloud endpoints
                - QueryArgumentProcessor to help generate the Uri.Query part
                - IServiceHostResolver to help generate the Uri.Host part
                - UriActivationPlatformSupport to handle activation of external application using Uri.
            */

            // Create the dependencies of the IServiceHttpClient
            var playerSettings = UnityCloudPlayerSettings.Instance;
            var httpClient = new UnityHttpClient();
            var serviceHostResolver = UnityRuntimeServiceHostResolverFactory.Create();

            var compositeAuthenticatorSettings = new CompositeAuthenticatorSettingsBuilder(httpClient, PlatformSupportFactory.GetAuthenticationPlatformSupport(), serviceHostResolver, playerSettings)
                .AddDefaultPkceAuthenticator(playerSettings)
                .Build();

            m_CompositeAuthenticator = new CompositeAuthenticator(compositeAuthenticatorSettings);

            // Create the IServiceHttpClient
            m_ServiceHttpClient = new ServiceHttpClient(httpClient, ServiceAuthorizer, playerSettings);

            // Create the QueryArgumentsProcessor
            m_QueryArgumentsProcessor = new QueryArgumentsProcessor();

            // Create the UriActivationPlatformSupport
            var urlProcessor = new UnityRuntimeUrlProcessor();

            // Finally, create the DeepLinkProvider using created components
            m_DeepLinkProvider = new DeepLinkProvider(m_ServiceHttpClient, m_QueryArgumentsProcessor,
                serviceHostResolver, urlProcessor, playerSettings);

        }
    }

    #endregion

    public class DeepLinkProviderCreateExample : MonoBehaviour
    {
        [SerializeField]
        Button m_ShareLinkButton;

        IServiceHttpClient m_ServiceHttpClient;
        ICompositeAuthenticator m_CompositeAuthenticator;
        IServiceAuthorizer ServiceAuthorizer => m_CompositeAuthenticator;
        QueryArgumentsProcessor m_QueryArgumentsProcessor;

        IDeepLinkProvider m_DeepLinkProvider;
        IAssetRepository m_AssetRepository;

        DatasetDescriptor m_ActiveDataset;
        Uri m_CurrentDeepLinkUri;

        void Awake()
        {
            var playerSettings = UnityCloudPlayerSettings.Instance;
            var httpClient = new UnityHttpClient();
            var serviceHostResolver = UnityRuntimeServiceHostResolverFactory.Create();

            var compositeAuthenticatorSettings = new CompositeAuthenticatorSettingsBuilder(httpClient, PlatformSupportFactory.GetAuthenticationPlatformSupport(), serviceHostResolver)
                .AddDefaultPkceAuthenticator(playerSettings)
                .Build();

            m_CompositeAuthenticator = new CompositeAuthenticator(compositeAuthenticatorSettings);

            m_ServiceHttpClient = new ServiceHttpClient(httpClient, ServiceAuthorizer, playerSettings);

            m_QueryArgumentsProcessor = new QueryArgumentsProcessor();

            var urlProcessor = new UnityRuntimeUrlProcessor();

            m_DeepLinkProvider = new DeepLinkProvider(m_ServiceHttpClient, m_QueryArgumentsProcessor,
                serviceHostResolver, urlProcessor, playerSettings);

            m_AssetRepository = AssetRepositoryFactory.Create(m_ServiceHttpClient, serviceHostResolver);
        }


        async void OnShareLinkButtonClick()
        {
            #region ShareLink

    try
    {
        // Create a deep link URI using an IDataset reference
        var uri = await m_DeepLinkProvider.CreateDeepLinkAsync(m_ActiveDataset);

        // Create an instance of IClipboard
        var clipboard = ClipboardFactory.Create();

        // Copy URI to clipboard
        var copyOperationSuccess = clipboard.CopyText(uri.ToString());
        var logMessage = copyOperationSuccess ? "A link has been copied to your clipboard." : $"'{uri}' failed to be copied to clipboard.";

        // Logging operation success in the Player.log.
        // Additional UI should be considered to properly inform the user.
        Debug.Log(logMessage);
    }
    catch (Exception ex)
    {
        if (ex is HttpRequestException
            or ConnectionException
            or UnauthorizedException
            or ForbiddenException
            or UriFormatException)
        {
            var errorMessage = "An error occured while trying to create a deep link.";

            // Logging operation failure in the Player.log.
            // Additional UI should be considered to properly inform the user.
            Debug.LogError($"{errorMessage} {ex.Message}.");
        }
        throw;
    }

            #endregion

        }

        void LoadDataset(IDataset dataset)
        {
            // Use IDataset reference here for display purpose
        }

        async Task TryConsumeDeepLink()
        {
            #region ConsumeLink

    try
    {
        // Fetch deep link information from Unity Cloud endpoint.
        var deepLinkInfo = await m_DeepLinkProvider.GetDeepLinkInfoAsync(m_CurrentDeepLinkUri);

        // If DeepLinkResourceType is an IDataset
        if (deepLinkInfo != null && deepLinkInfo.ResourceType.Equals(DeepLinkResourceType.Dataset))
        {
            // Convert the ResourceId value to DatasetDescriptor
            var datasetDescriptor = deepLinkInfo.ResourceId.ToDatasetDescriptor();

            // Get the IDataset reference from the AssetRepository using the DatasetDescriptor
            var dataset = await m_AssetRepository.GetDatasetAsync(datasetDescriptor, default)
                          ?? throw new InvalidArgumentException("Dataset not found.");

            // Send the IDataset reference to a function that uses the DataStreamer from Unity.Cloud.DataStreaming.Runtime to display it.
            LoadDataset(dataset);

            // If deep link has query arguments, use the QueryArgumentProcessor to inject them in the application
            if (!string.IsNullOrEmpty(deepLinkInfo.QueryArguments))
            {
                m_QueryArgumentsProcessor.Process(deepLinkInfo);
            }

            // Discard processed deeplink
            m_CurrentDeepLinkUri = null;
        }
    }
    catch (Exception ex)
    {
        if (ex is HttpRequestException
            or ConnectionException
            or UnauthorizedException
            or ForbiddenException
            or ArgumentException)
        {
            var errorMessage = "An error occured while trying to fetch deep link information.";
            Debug.LogError($"{errorMessage} {ex.Message}.");
        }
        throw;
    }

            #endregion

        }
    }
#endif
}
