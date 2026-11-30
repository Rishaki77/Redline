using System;

namespace Unity.Cloud.DeepLinking.Source
{
    /// <summary>
    /// A class to hold the json data as strings for a <see cref="DeepLinkInfo"/> instance.
    /// </summary>
    [Serializable]
    class DeepLinkInfoSource
    {
        public string ResourceId { get; set; }
        public string ResourceType { get; set; }
        public string QueryArguments { get; set; }

        internal DeepLinkInfoSource()
        { }

        internal DeepLinkInfoSource(DeepLinkInfo deepLinkInfo)
        {
            if (deepLinkInfo != null)
            {
                ResourceId = deepLinkInfo.ResourceId.ToString();
                ResourceType = deepLinkInfo.ResourceType.ToString();
                QueryArguments = deepLinkInfo.QueryArguments ?? string.Empty;
            }
            else
            {
                ResourceId = string.Empty;
                ResourceType = DeepLinkResourceType.NotSupported.ToString();
                QueryArguments = string.Empty;
            }
        }
    }
}
