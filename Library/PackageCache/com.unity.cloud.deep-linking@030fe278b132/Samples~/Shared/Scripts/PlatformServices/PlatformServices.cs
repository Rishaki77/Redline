using System;
using System.Threading.Tasks;
using Unity.Cloud.Common;
using Unity.Cloud.Common.Runtime;
#if USE_UC_IDENTITY
using Unity.Cloud.Identity;
#endif
#if USE_UC_IDENTITY
using Unity.Cloud.Identity.Runtime;
#endif
using Unity.Cloud.AppLinking;
using Unity.Cloud.AppLinking.Runtime;
#if USE_UC_ASSETS
using Unity.Cloud.Assets;
#endif

namespace Unity.Cloud.DeepLinking.Samples
{
#if USE_UC_IDENTITY && USE_UC_ASSETS
    /// <summary>
    /// A class to initialize and provide services and dependencies for the Unity Cloud platform.
    /// </summary>
    public static class PlatformServices
    {
        static ICompositeAuthenticator s_CompositeAuthenticator;
        static DeepLinkProvider s_DeepLinkProvider;
        static QueryArgumentsProcessor s_QueryArgumentsProcessor;
        static IClipboard s_Clipboard;

        public static ICompositeAuthenticator CompositeAuthenticator => s_CompositeAuthenticator;

        public static IAuthenticationStateProvider AuthenticationStateProvider => s_CompositeAuthenticator;

        public static IOrganizationRepository OrganizationRepository => s_CompositeAuthenticator;

        public static IUrlRedirectionInterceptor UrlRedirectionInterceptor => Unity.Cloud.AppLinking.Runtime.UrlRedirectionInterceptor.GetInstance();

        public static IDeepLinkProvider DeepLinkProvider => s_DeepLinkProvider;

        public static IQueryArgumentsProcessor QueryArgumentsProcessor => s_QueryArgumentsProcessor;

        public static IClipboard Clipboard => s_Clipboard;

        /// <summary>
        /// Returns a <see cref="IApplicationActivator"/>.
        /// </summary>
        public static IApplicationActivator ApplicationActivator => s_DeepLinkProvider;

        /// <summary>
        /// Returns an <see cref="IAssetRepository"/>.
        /// </summary>
        public static IAssetRepository AssetRepository { get; private set; }

        /// <summary>
        /// Creates all platform services.
        /// </summary>
        public static void Create()
        {
            var platformSupport = PlatformSupportFactory.GetAuthenticationPlatformSupport();
            var httpClient = new UnityHttpClient();
            var playerSettings = UnityCloudPlayerSettings.Instance;

            var serviceConnector = ServiceConnectorFactory.Create(platformSupport, httpClient, playerSettings, playerSettings);

            s_CompositeAuthenticator = serviceConnector.CompositeAuthenticator;

            s_QueryArgumentsProcessor = new QueryArgumentsProcessor();

            s_DeepLinkProvider = new DeepLinkProvider(serviceConnector.ServiceHttpClient, s_QueryArgumentsProcessor, serviceConnector.ServiceHostResolver, new UnityRuntimeUrlProcessor(), playerSettings);

            s_Clipboard = ClipboardFactory.Create();

            AssetRepository = AssetRepositoryFactory.Create(serviceConnector.ServiceHttpClient, serviceConnector.ServiceHostResolver);

        }

        /// <summary>
        /// A Task that initializes all platform services.
        /// </summary>
        /// <returns>A Task.</returns>
        public static async Task InitializeAsync()
        {
            await CompositeAuthenticator.InitializeAsync();
        }

        public static void Shutdown()
        {
            if (s_CompositeAuthenticator is CompositeAuthenticator compositeAuthenticator)
                compositeAuthenticator.Dispose();
            s_CompositeAuthenticator = null;
            s_DeepLinkProvider = null;
            s_Clipboard = null;
        }
    }
#else
    public class PlatformServices
    {
    }
#endif
}
