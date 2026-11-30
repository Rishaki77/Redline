using System;
using Unity.Cloud.DeepLinking.Source;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// Contains query arguments information associated to a resource.
    /// </summary>
    public class DeepLinkInfo
    {
        /// <summary>
        /// Gets the resource ID.
        /// </summary>
        public ResourceId ResourceId { get; set; }

        /// <summary>
        /// Gets the deep link resource type.
        /// </summary>
        public DeepLinkResourceType ResourceType { get; set; }

        /// <summary>
        /// Gets the query arguments.
        /// </summary>
        public string QueryArguments { get; set;  }

        /// <summary>
        /// Creates an instance of the <see cref="DeepLinkInfo"/> class.
        /// </summary>
        internal DeepLinkInfo()
        { }

        /// <summary>
        /// Creates an instance of the <see cref="DeepLinkInfo"/> class from a <see cref="DeepLinkInfoSource"/> instance.
        /// </summary>
        /// <param name="source">The json data with which to instantiate the <see cref="DeepLinkInfo"/> class.</param>
        internal DeepLinkInfo(DeepLinkInfoSource source)
        {
            ResourceId = new ResourceId(source.ResourceId);
            ResourceType = Enum.TryParse(source.ResourceType, out DeepLinkResourceType deepLinkResourceTypeValue) ? deepLinkResourceTypeValue : DeepLinkResourceType.NotSupported;
            QueryArguments = source.QueryArguments ?? string.Empty;
        }
    }
}
