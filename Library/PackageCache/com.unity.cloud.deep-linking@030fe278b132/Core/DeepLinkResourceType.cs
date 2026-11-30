using System;
using System.Runtime.Serialization;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// Contains information about all deep link supported resource type.
    /// </summary>
    public enum DeepLinkResourceType
    {
        /// <summary>
        /// `IProject` resource type.
        /// </summary>
        [EnumMember(Value = "Project")]
        Project,

        /// <summary>
        /// `IAsset` resource type.
        /// </summary>
        [EnumMember(Value = "Asset")]
        Asset,

        /// <summary>
        /// `IDataset` resource type.
        /// </summary>
        [EnumMember(Value = "Dataset")]
        Dataset,

        /// <summary>
        /// Resource type not supported.
        /// </summary>
        [EnumMember(Value = default)]
        NotSupported,
    }
}
