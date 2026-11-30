using System.Runtime.CompilerServices;
using Unity.Cloud.Common;

[assembly: ApiSourceVersion("com.unity.cloud.deep-linking", "1.3.0")]
[assembly: InternalsVisibleTo("Unity.Cloud.DeepLinking.Tests")]
[assembly: InternalsVisibleTo("Unity.Cloud.DeepLinking.Tests.Runtime")]
[assembly: InternalsVisibleTo("Unity.Cloud.DeepLinking.Tests.Editor")]
[assembly: InternalsVisibleTo("Unity.Cloud.DeepLinking.Editor")]
[assembly: InternalsVisibleTo("DynamicProxyGenAssembly2")] // to allow moq implementations for internal interfaces
