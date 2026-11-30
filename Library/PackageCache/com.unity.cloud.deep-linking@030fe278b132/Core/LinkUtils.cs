using System;
using System.Linq;
using System.Text;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// Provides deep link utilities.
    /// </summary>
    internal static class LinkUtils
    {
        /// <summary>
        /// Provides the expected key holding the `tokenId` value.
        /// </summary>
        public static readonly string s_LinkTokenIdQueryKey = "link_tokenid";

        /// <summary>
        /// Provides the expected key holding the `appName` value.
        /// </summary>
        public static readonly string s_LinkAppNameQueryKey = "link_appname";

        /// <summary>
        /// Tries extracting the `tokenId` and `appName` parameters from a provided URI.
        /// </summary>
        /// <param name="uri">The deep link URI to parse for tokenId and `appName` values.</param>
        /// <param name="tokenId">The `tokenId` returned if found in URI.</param>
        /// <param name="appName">The `appName` returned if found in URI.</param>
        /// <returns>
        /// True if at least a tokenId is extracted, false otherwise.
        /// </returns>
        public static bool TryExtractArguments(Uri uri, out TokenId tokenId, out string appName)
        {
            tokenId = TokenId.None;
            appName = null;

            // on WebGL link tokenid will be provided in query arguments
            if (!string.IsNullOrEmpty(uri.Query))
            {
                var queryArgs = QueryArgumentsParser.GetDictionaryFromString(uri.Query.Substring(1));
                if (queryArgs.ContainsKey(s_LinkTokenIdQueryKey))
                {
                    tokenId = new(queryArgs[s_LinkTokenIdQueryKey]);
                    if (queryArgs.ContainsKey(s_LinkAppNameQueryKey))
                    {
                        appName = queryArgs[s_LinkAppNameQueryKey];
                    }
                    return true;
                }
            }
            else
            {
                // For other platforms, tokenid is the last fragment of the absolute path
                // and appid, if provided, is the second last.
                if (uri.AbsolutePath.Contains("/link"))
                {
                    var restFragments = uri.AbsolutePath.Split('/').ToList();
                    // Short form: .../link/{tokenId} (e.g. services API returns https://host/link/{token})
                    if (restFragments.Count >= 3 &&
                        string.Equals(restFragments[restFragments.Count - 2], "link", StringComparison.Ordinal))
                    {
                        tokenId = new(restFragments[restFragments.Count - 1]);
                        appName = string.Empty;
                        return true;
                    }

                    // Long form: scheme://domain/.../link/{appName}/{tokenId} or .../link/{tokenId} with prefix segments
                    // (e.g. /app-linking/v1/link/... with at least five fragments including leading empty).
                    if (restFragments.Count < 5)
                        return false;
                    tokenId = new(restFragments[restFragments.Count - 1]);
                    appName = restFragments.Count == 5 ? string.Empty : restFragments[restFragments.Count - 2];
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Tries changing the target app from a provided deep link URI.
        /// </summary>
        /// <param name="inputUri">The deep link Uri to parse for original tokenId and appName values.</param>
        /// <param name="targetApp">The target app to activate from returned Uri.</param>
        /// <param name="serviceHostResolver">The resolver that will be used to return a domain specific Uri.</param>
        /// <param name="outputUri">The Uri output if operation succeeds.</param>
        /// <returns>
        /// True if operation succeeded, False otherwise.
        /// </returns>
        public static bool TryChangeDeepLinkTarget(Uri inputUri, string targetApp, IServiceHostResolver serviceHostResolver, out Uri outputUri)
        {
            if (Uri.TryCreate(inputUri.AbsoluteUri, UriKind.Absolute, out outputUri))
            {
                // If targeApp is an Url
                if (Uri.TryCreate(targetApp, UriKind.Absolute, out Uri newLinkTargetUri))
                {
                    if (TryExtractArguments(inputUri, out TokenId tokenId, out string appName))
                    {
                        return BuildUriWithQuery(newLinkTargetUri, tokenId, appName, out outputUri);
                    }
                }
                // If targeApp is an AppName
                else
                {
                    if (TryExtractArguments(inputUri, out TokenId tokenId, out string _))
                    {
                        var serviceAddressUrl =
                            serviceHostResolver.GetResolvedRequestUri($"/app-linking/v1/link/{targetApp}/{tokenId}");
                        return Uri.TryCreate(serviceAddressUrl, UriKind.Absolute, out outputUri);
                    }
                }
            }
            return false;
        }

        static bool BuildUriWithQuery(Uri newLinkTargetUri, TokenId tokenId, string appName, out Uri outputUri)
        {
            var sb = new StringBuilder();
            sb.Append($"{newLinkTargetUri.Scheme}://{newLinkTargetUri.Host}");
            if (newLinkTargetUri.Port != -1 && newLinkTargetUri.Port != 80 && newLinkTargetUri.Port != 443)
            {
                sb.Append($":{newLinkTargetUri.Port}");
            }
            sb.Append($"{newLinkTargetUri.AbsolutePath}");
            // newLinkTargetUri.Query will be ignored to only append our own query part
            sb.Append("?");
            sb.Append($"{s_LinkTokenIdQueryKey}={tokenId}");

            if (!string.IsNullOrEmpty(appName))
            {
                sb.Append($"&{s_LinkAppNameQueryKey}={appName}");
            }
            if (Uri.TryCreate(sb.ToString(), UriKind.Absolute, out outputUri))
            {
                return true;
            }
            return false;
        }
    }
}
