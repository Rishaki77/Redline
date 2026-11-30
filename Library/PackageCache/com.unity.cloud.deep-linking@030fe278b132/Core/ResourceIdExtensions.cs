using System;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking
{

    /// <summary>
    /// Provides deep link <see cref="ResourceId"/> conversion utilities.
    /// </summary>
    public static class ResourceIdExtensions
    {
        /// <summary>
        /// Converts a ResourceId to a <see cref="DatasetDescriptor"/>.
        /// </summary>
        /// <param name="resourceId">The resource identifier to convert.</param>
        /// <returns>
        /// A <see cref="DatasetDescriptor"/>.
        /// </returns>
        public static DatasetDescriptor ToDatasetDescriptor(this ResourceId resourceId)
        {
            var splitId = resourceId.ToString().Split(',');
            var orgId = splitId[0];
            var projectId = splitId[1];
            var assetId = splitId[2];
            var assetVersion = splitId[3];
            var datasetId = splitId[4];

            return new DatasetDescriptor(
                new AssetDescriptor(
                    new ProjectDescriptor(
                        new OrganizationId(orgId),
                        new ProjectId(projectId)),
                    new AssetId(assetId), new AssetVersion(assetVersion)),
                new DatasetId(datasetId)
            );
        }

        /// <summary>
        /// Converts a ResourceId to an <see cref="AssetDescriptor"/>.
        /// </summary>
        /// <param name="resourceId">The resource identifier to convert.</param>
        /// <returns>
        /// An <see cref="AssetDescriptor"/>.
        /// </returns>
        public static AssetDescriptor ToAssetDescriptor(this ResourceId resourceId)
        {
            var splitId = resourceId.ToString().Split(',');
            var orgId = splitId[0];
            var projectId = splitId[1];
            var assetId = splitId[2];
            var assetVersion = splitId[3];

            return new AssetDescriptor(
                    new ProjectDescriptor(
                        new OrganizationId(orgId),
                        new ProjectId(projectId)),
                    new AssetId(assetId), new AssetVersion(assetVersion)
            );
        }

        /// <summary>
        /// Converts a ResourceId to a <see cref="ProjectDescriptor"/>.
        /// </summary>
        /// <param name="resourceId">The resource identifier to convert.</param>
        /// <returns>
        /// A <see cref="ProjectDescriptor"/>.
        /// </returns>
        public static ProjectDescriptor ToProjectDescriptor(this ResourceId resourceId)
        {
            var splitId = resourceId.ToString().Split(',');
            var orgId = splitId[0];
            var projectId = splitId[1];

            return new ProjectDescriptor(new OrganizationId(orgId), new ProjectId(projectId));
        }
    }
}


