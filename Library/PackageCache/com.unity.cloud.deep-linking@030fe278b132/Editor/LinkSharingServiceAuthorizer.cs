using System.Net.Http.Headers;
using System.Threading.Tasks;
using Unity.Cloud.Common;
using UnityEditor;
using UnityEngine;

namespace Unity.Cloud.DeepLinking.Editor
{
    /// <summary>
    /// Editor <see cref="IServiceAuthorizer"/> for Unity Cloud link-sharing HTTP calls.
    /// </summary>
    /// <remarks>
    /// This assembly targets Unity 6000.0 or newer (see <c>Unity.Cloud.DeepLinking.Editor</c> assembly Version Defines
    /// and Define Constraints). Uses <see cref="CloudProjectSettings.GetServiceTokenAsync"/>.
    /// </remarks>
    public class LinkSharingServiceAuthorizer : ScriptableSingleton<LinkSharingServiceAuthorizer>, IServiceAuthorizer
    {
        /// <inheritdoc cref="IServiceAuthorizer.AddAuthorization"/>
        public async Task AddAuthorization(HttpHeaders headers)
        {
            var serviceToken = await CloudProjectSettings.GetServiceTokenAsync();

            while (string.IsNullOrEmpty(serviceToken))
            {
                await Task.Yield();
            }

            headers.AddAuthorization(serviceToken, ServiceHeaderUtils.k_BearerScheme);
            await Task.CompletedTask;
        }
    }
}
