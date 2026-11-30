using System;
using System.Linq;
using System.Text;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Unity.Cloud.Common;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// A <see cref="IQueryArgumentsProcessor"/> implementation that handles the registration and invocation of <see cref="QueryArgumentHandler{T}"/> to get and set query arguments for any resource supporting deep linking.
    /// </summary>
    /// <remarks>See <see cref="DeepLinkResourceType"/> for list of supported resource type.</remarks>
    /// <example>
    /// <code source="../Samples/Documentation/Scripting/QueryArgumentsProcessorExample.cs" region="InitializeAndShutdown"/>
    /// </example>
    public class QueryArgumentsProcessor : IQueryArgumentsProcessor, IQueryArgumentsProvider
    {
        readonly ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<string>>> m_QueryArgStringList = new ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<string>>>();
        readonly ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<int>>> m_QueryArgIntList = new ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<int>>>();
        readonly ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<bool>>> m_QueryArgBoolList = new ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<bool>>>();
        readonly ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<double>>> m_QueryArgDoubleList = new ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<double>>>();
        readonly ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<float>>> m_QueryArgFloatList = new ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<float>>>();
        readonly ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<string>>> m_QueryArgSerializableList = new ConcurrentDictionary<DeepLinkResourceType, List<QueryArgumentHandler<string>>>();

        readonly ConcurrentDictionary<DeepLinkResourceType, List<string>> m_QueryArgumentHandlerUniqueNames = new ConcurrentDictionary<DeepLinkResourceType, List<string>>();

        /// <summary>
        /// Unregisters a <see cref="QueryArgumentHandler{T}"/>.
        /// </summary>
        /// <remarks>
        /// Once unregistered, a <see cref="QueryArgumentHandler{T}"/> is no longer invoked.
        /// </remarks>
        /// <typeparam name="T">T is either int, bool, double, float, string or ISerializable Type.</typeparam>
        /// <param name="queryArgumentHandler">The <see cref="QueryArgumentHandler{T}"/> to unregister.</param>
        /// <param name="deepLinkResourceType">The <see cref="DeepLinkResourceType"/> to unregister the <see cref="QueryArgumentHandler{T}"/> from.</param>
        public void Unregister<T>(QueryArgumentHandler<T> queryArgumentHandler, DeepLinkResourceType deepLinkResourceType)
        {
            var uniqueName = queryArgumentHandler.UniqueName;

            if (m_QueryArgumentHandlerUniqueNames.ContainsKey(deepLinkResourceType) && m_QueryArgumentHandlerUniqueNames[deepLinkResourceType].Contains(uniqueName))
            {
                m_QueryArgumentHandlerUniqueNames[deepLinkResourceType].Remove(uniqueName);
            }

            UnregisterStringHandler(deepLinkResourceType, uniqueName);
            UnregisterIntHandler(deepLinkResourceType, uniqueName);
            UnregisterDoubleHandler(deepLinkResourceType, uniqueName);
            UnregisterFloatHandler(deepLinkResourceType, uniqueName);
            UnregisterBoolHandler(deepLinkResourceType, uniqueName);
            UnregisterSerializedHandler(deepLinkResourceType, uniqueName);
        }

        void UnregisterStringHandler(DeepLinkResourceType deepLinkResourceType, string uniqueName)
        {
            if (m_QueryArgStringList.ContainsKey(deepLinkResourceType))
            {
                var itemToRemove = m_QueryArgStringList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName == uniqueName);
                if (itemToRemove != null)
                {
                    m_QueryArgStringList[deepLinkResourceType].Remove(itemToRemove);
                }
            }
        }

        void UnregisterIntHandler(DeepLinkResourceType deepLinkResourceType, string uniqueName)
        {
            if (m_QueryArgIntList.ContainsKey(deepLinkResourceType))
            {
                var itemToRemove = m_QueryArgIntList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName == uniqueName);
                if (itemToRemove != null)
                {
                    m_QueryArgIntList[deepLinkResourceType].Remove(itemToRemove);
                }
            }
        }

        void UnregisterDoubleHandler(DeepLinkResourceType deepLinkResourceType, string uniqueName)
        {
            if (m_QueryArgDoubleList.ContainsKey(deepLinkResourceType))
            {
                var itemToRemove = m_QueryArgDoubleList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName == uniqueName);
                if (itemToRemove != null)
                {
                    m_QueryArgDoubleList[deepLinkResourceType].Remove(itemToRemove);
                }
            }
        }

        void UnregisterFloatHandler(DeepLinkResourceType deepLinkResourceType, string uniqueName)
        {
            if (m_QueryArgFloatList.ContainsKey(deepLinkResourceType))
            {
                var itemToRemove = m_QueryArgFloatList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName == uniqueName);
                if (itemToRemove != null)
                {
                    m_QueryArgFloatList[deepLinkResourceType].Remove(itemToRemove);
                }
            }
        }

        void UnregisterBoolHandler(DeepLinkResourceType deepLinkResourceType, string uniqueName)
        {
            if (m_QueryArgBoolList.ContainsKey(deepLinkResourceType))
            {
                var itemToRemove = m_QueryArgBoolList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName == uniqueName);
                if (itemToRemove != null)
                {
                    m_QueryArgBoolList[deepLinkResourceType].Remove(itemToRemove);
                }
            }
        }

        void UnregisterSerializedHandler(DeepLinkResourceType deepLinkResourceType, string uniqueName)
        {
            if (m_QueryArgSerializableList.ContainsKey(deepLinkResourceType))
            {
                var itemToRemove = m_QueryArgSerializableList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName == uniqueName);
                if (itemToRemove != null)
                {
                    m_QueryArgSerializableList[deepLinkResourceType].Remove(itemToRemove);
                }
            }
        }

        /// <summary>
        /// Registers a <see cref="QueryArgumentHandler{T}"/> that will be invoked to get and set the query arguments for a resource.
        /// </summary>
        /// <typeparam name="T">T is either int, bool, double, float, string or ISerializable Type.</typeparam>
        /// <param name="queryArgumentHandler">The <see cref="QueryArgumentHandler{T}"/> to register.</param>
        /// <param name="deepLinkResourceType">The <see cref="DeepLinkResourceType"/> to apply the queryArguments to.</param>
        /// <exception cref="InvalidOperationException">Thrown if a <see cref="QueryArgumentHandler{T}"/> with same UniqueName is already registered.</exception>
        public void Register<T>(QueryArgumentHandler<T> queryArgumentHandler, DeepLinkResourceType deepLinkResourceType)
        {
            if (!m_QueryArgumentHandlerUniqueNames.ContainsKey(deepLinkResourceType))
            {
                m_QueryArgumentHandlerUniqueNames.TryAdd(deepLinkResourceType, new List<string>());
            }

            if (m_QueryArgumentHandlerUniqueNames[deepLinkResourceType].Contains(queryArgumentHandler.UniqueName))
                throw new InvalidOperationException("Name already exists.");

            m_QueryArgumentHandlerUniqueNames[deepLinkResourceType].Add(queryArgumentHandler.UniqueName);

            switch (Type.GetTypeCode(typeof(T)))
            {
                case TypeCode.Int16: case TypeCode.Int32: case TypeCode.Int64: case TypeCode.UInt16: case TypeCode.UInt32: case TypeCode.UInt64:
                    if (queryArgumentHandler is QueryArgumentHandler<int> queryArgIntHandler)
                    {
                        RegisterIntHandler(deepLinkResourceType, queryArgIntHandler);
                    }
                    break;
                case TypeCode.Double:
                    if (queryArgumentHandler is QueryArgumentHandler<double> queryArgDoubleHandler)
                    {
                        RegisterDoubleHandler(deepLinkResourceType, queryArgDoubleHandler);
                    }
                    break;
                case TypeCode.String:
                    if (queryArgumentHandler is QueryArgumentHandler<string> queryArgStringHandler)
                    {
                        RegisterStringHandler(deepLinkResourceType, queryArgStringHandler);
                    }
                    break;
                case TypeCode.Decimal: case TypeCode.Single:
                    if (queryArgumentHandler is QueryArgumentHandler<float> queryArgFloatHandler)
                    {
                        RegisterFloatHandler(deepLinkResourceType, queryArgFloatHandler);
                    }
                    break;
                case TypeCode.Boolean:
                    if (queryArgumentHandler is QueryArgumentHandler<bool> queryArgBoolHandler)
                    {
                        RegisterBoolHandler(deepLinkResourceType, queryArgBoolHandler);
                    }
                    break;
                default:
                    // QueryArgumentHandler constructor allows any ISerializable class for the T value if not an int/double/float/bool/string.
                    var delegateStringHandler = new QueryArgumentHandler<string>(
                        queryArgumentHandler.UniqueName,
                        // Using a delegate getter to internally convert the user generated value to string
                        delegate () {
                            var value = queryArgumentHandler.ValueGetter();
                            return JsonSerialization.Serialize(value);
                        },
                        // Using a delegate setter to internally convert the string back into its original ISerializable class instance
                        delegate (string value) {
                            var deserializedValue = JsonSerialization.Deserialize<T>(value);
                            queryArgumentHandler.ValueSetter(deserializedValue);
                        }
                    );

                    RegisterSerializedHandler(deepLinkResourceType, delegateStringHandler);
                    break;
            }
        }

        void RegisterStringHandler(DeepLinkResourceType deepLinkResourceType, QueryArgumentHandler<string> queryArgStringHandler)
        {
            if (!m_QueryArgStringList.ContainsKey(deepLinkResourceType))
            {
                m_QueryArgStringList.TryAdd(deepLinkResourceType, new List<QueryArgumentHandler<string>>());
            }
            m_QueryArgStringList[deepLinkResourceType].Add(queryArgStringHandler);
        }

        void RegisterIntHandler(DeepLinkResourceType deepLinkResourceType, QueryArgumentHandler<int> queryArgIntHandler)
        {
            if (!m_QueryArgIntList.ContainsKey(deepLinkResourceType))
            {
                m_QueryArgIntList.TryAdd(deepLinkResourceType, new List<QueryArgumentHandler<int>>());
            }
            m_QueryArgIntList[deepLinkResourceType].Add(queryArgIntHandler);
        }

        void RegisterDoubleHandler(DeepLinkResourceType deepLinkResourceType, QueryArgumentHandler<double> queryArgDoubleHandler)
        {
            if (!m_QueryArgDoubleList.ContainsKey(deepLinkResourceType))
            {
                m_QueryArgDoubleList.TryAdd(deepLinkResourceType, new List<QueryArgumentHandler<double>>());
            }
            m_QueryArgDoubleList[deepLinkResourceType].Add(queryArgDoubleHandler);
        }

        void RegisterFloatHandler(DeepLinkResourceType deepLinkResourceType, QueryArgumentHandler<float> queryArgFloatHandler)
        {
            if (!m_QueryArgFloatList.ContainsKey(deepLinkResourceType))
            {
                m_QueryArgFloatList.TryAdd(deepLinkResourceType, new List<QueryArgumentHandler<float>>());
            }
            m_QueryArgFloatList[deepLinkResourceType].Add(queryArgFloatHandler);
        }

        void RegisterBoolHandler(DeepLinkResourceType deepLinkResourceType, QueryArgumentHandler<bool> queryArgDoubleHandler)
        {
            if (!m_QueryArgBoolList.ContainsKey(deepLinkResourceType))
            {
                m_QueryArgBoolList.TryAdd(deepLinkResourceType, new List<QueryArgumentHandler<bool>>());
            }
            m_QueryArgBoolList[deepLinkResourceType].Add(queryArgDoubleHandler);
        }

        void RegisterSerializedHandler(DeepLinkResourceType deepLinkResourceType, QueryArgumentHandler<string> queryArgStringHandler)
        {
            if (!m_QueryArgSerializableList.ContainsKey(deepLinkResourceType))
            {
                m_QueryArgSerializableList.TryAdd(deepLinkResourceType, new List<QueryArgumentHandler<string>>());
            }
            m_QueryArgSerializableList[deepLinkResourceType].Add(queryArgStringHandler);
        }

        /// <summary>
        /// Gets the list of <see cref="QueryArgumentHandler{T}"/> unique name registered for a <see cref="DeepLinkResourceType"/>.
        /// </summary>
        /// <param name="deepLinkResourceType">The <see cref="DeepLinkResourceType"/> to filter <see cref="QueryArgumentHandler{T}"/> unique name.</param>
        /// <returns>The List of <see cref="QueryArgumentHandler{T}"/> unique name registered for a <see cref="DeepLinkResourceType"/></returns>
        public List<string> GetUniqueNameList(DeepLinkResourceType deepLinkResourceType)
        {
            var returnValue = new List<string>();
            if (m_QueryArgumentHandlerUniqueNames.ContainsKey(deepLinkResourceType))
            {
                returnValue = m_QueryArgumentHandlerUniqueNames[deepLinkResourceType];
            }
            return returnValue;
        }

        void BuildQueryString(StringBuilder sb, string key, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                if (sb.Length > 0)
                {
                    sb.Append("&");
                }
                sb.Append($"{System.Net.WebUtility.UrlEncode(key)}={System.Net.WebUtility.UrlEncode(value)}");
            }
        }

        bool CanGetQueryStringFromComponent(string uniqueName, List<string> includeUniqueNames = null)
        {
            // Allow all if no filter provided
            if (includeUniqueNames == null)
            {
                return true;
            }
            return includeUniqueNames.Contains(uniqueName);
        }

        /// <inheritdoc/>
        public string GetQueryArguments(ProjectDescriptor projectDescriptor, List<string> includeUniqueNames = null) =>
            GetQueryArguments((object)projectDescriptor, includeUniqueNames);

        /// <inheritdoc/>
        public string GetQueryArguments(AssetDescriptor assetDescriptor, List<string> includeUniqueNames = null) =>
            GetQueryArguments((object)assetDescriptor, includeUniqueNames);

        /// <inheritdoc/>
        public string GetQueryArguments(DatasetDescriptor datasetDescriptor, List<string> includeUniqueNames = null) =>
            GetQueryArguments((object)datasetDescriptor, includeUniqueNames);

        /// <summary>
        /// Invokes all or a filtered list of <see cref="QueryArgumentHandler{T}"/> to build the query arguments for a linked resource.
        /// </summary>
        /// <param name="linkedResource">The linked Resource.</param>
        /// <param name="includeUniqueNames">The filtered list of unique name of <see cref="QueryArgumentHandler{T}"/> to invoke. If no value is provided, all will be invoked.</param>
        /// <returns>The resulting query string value or null if no <see cref="QueryArgumentHandler{T}"/> is registered.</returns>
        internal string GetQueryArguments(object linkedResource, List<string> includeUniqueNames = null)
        {
            if (linkedResource is ProjectDescriptor _)
            {
                return GetQueryArguments(DeepLinkResourceType.Project, includeUniqueNames);
            }
            if (linkedResource is DatasetDescriptor _)
            {
                return GetQueryArguments(DeepLinkResourceType.Dataset, includeUniqueNames);
            }
            if (linkedResource is AssetDescriptor _)
            {
                return GetQueryArguments(DeepLinkResourceType.Asset, includeUniqueNames);
            }
            return null;
        }

        string GetQueryArguments(DeepLinkResourceType deepLinkResourceType, List<string> includeUniqueNames = null)
        {
            var sb = new StringBuilder();

            InvokeBoolGetter(sb, deepLinkResourceType, includeUniqueNames);
            InvokeIntGetter(sb, deepLinkResourceType, includeUniqueNames);
            InvokeDoubleGetter(sb, deepLinkResourceType, includeUniqueNames);
            InvokeFloatGetter(sb, deepLinkResourceType, includeUniqueNames);
            InvokeStringGetter(sb, deepLinkResourceType, includeUniqueNames);
            return sb.ToString();
        }

        void InvokeBoolGetter(StringBuilder sb, DeepLinkResourceType deepLinkResourceType, List<string> includeUniqueNames = null)
        {
            if (m_QueryArgBoolList.ContainsKey(deepLinkResourceType))
            {
                foreach (var queryArgHandler in m_QueryArgBoolList[deepLinkResourceType].Where(x => CanGetQueryStringFromComponent(x.UniqueName, includeUniqueNames)))
                {
                    BuildQueryString(sb, queryArgHandler.UniqueName, $"{queryArgHandler.ValueGetter()}");
                }
            }
        }

        void InvokeIntGetter(StringBuilder sb, DeepLinkResourceType deepLinkResourceType, List<string> includeUniqueNames = null)
        {
            if (m_QueryArgIntList.ContainsKey(deepLinkResourceType))
            {
                foreach (var queryArgHandler in m_QueryArgIntList[deepLinkResourceType].Where(x => CanGetQueryStringFromComponent(x.UniqueName, includeUniqueNames)))
                {
                    BuildQueryString(sb, queryArgHandler.UniqueName, $"{queryArgHandler.ValueGetter()}");
                }
            }
        }

        void InvokeFloatGetter(StringBuilder sb, DeepLinkResourceType deepLinkResourceType, List<string> includeUniqueNames = null)
        {
            if (m_QueryArgFloatList.ContainsKey(deepLinkResourceType))
            {
                foreach (var queryArgHandler in m_QueryArgFloatList[deepLinkResourceType].Where(x => CanGetQueryStringFromComponent(x.UniqueName, includeUniqueNames)))
                {
                    BuildQueryString(sb, queryArgHandler.UniqueName, $"{queryArgHandler.ValueGetter()}");
                }
            }
        }

        void InvokeDoubleGetter(StringBuilder sb, DeepLinkResourceType deepLinkResourceType, List<string> includeUniqueNames = null)
        {
            if (m_QueryArgDoubleList.ContainsKey(deepLinkResourceType))
            {
                foreach (var queryArgHandler in m_QueryArgDoubleList[deepLinkResourceType].Where(x => CanGetQueryStringFromComponent(x.UniqueName, includeUniqueNames)))
                {
                    BuildQueryString(sb, queryArgHandler.UniqueName, $"{queryArgHandler.ValueGetter()}");
                }
            }
        }

        void InvokeStringGetter(StringBuilder sb, DeepLinkResourceType deepLinkResourceType, List<string> includeUniqueNames = null)
        {
            if (m_QueryArgStringList.ContainsKey(deepLinkResourceType))
            {
                foreach (var queryArgHandler in m_QueryArgStringList[deepLinkResourceType].Where(x => CanGetQueryStringFromComponent(x.UniqueName, includeUniqueNames)))
                {
                    BuildQueryString(sb, queryArgHandler.UniqueName, queryArgHandler.ValueGetter());
                }
            }
            if (m_QueryArgSerializableList.ContainsKey(deepLinkResourceType))
            {
                foreach (var queryArgHandler in m_QueryArgSerializableList[deepLinkResourceType].Where(x => CanGetQueryStringFromComponent(x.UniqueName, includeUniqueNames)))
                {
                    BuildQueryString(sb, queryArgHandler.UniqueName, queryArgHandler.ValueGetter());
                }
            }
        }

        internal void ProcessInternal(DeepLinkResourceType deepLinkResourceType, string queryArguments)
        {
            ProcessDictionary(deepLinkResourceType, QueryArgumentsParser.GetDictionaryFromString(queryArguments));
        }

        /// <summary>
        /// Invokes all <see cref="QueryArgumentHandler{T}"/> registered for the key names found in the query string argument.
        /// </summary>
        /// <param name="deepLinkInfo">The <see cref="DeepLinkInfo"/> instance holding query arguments key value pairs to process.</param>
        public void Process(DeepLinkInfo deepLinkInfo)
        {
            ProcessInternal(deepLinkInfo.ResourceType, deepLinkInfo.QueryArguments);
        }

        void ProcessDictionary(DeepLinkResourceType deepLinkResourceType, Dictionary<string, string> queryArgs)
        {
            if (queryArgs.Count == 0)
            {
                return;
            }

            foreach (var kv in queryArgs)
            {
                ProcessBoolKeyValue(kv, deepLinkResourceType);
                ProcessIntKeyValue(kv, deepLinkResourceType);
                ProcessDoubleValue(kv, deepLinkResourceType);
                ProcessFloatValue(kv, deepLinkResourceType);
                ProcessStringValue(kv, deepLinkResourceType);
            }
        }

        void ProcessBoolKeyValue(KeyValuePair<string, string> kv, DeepLinkResourceType deepLinkResourceType)
        {
            if (m_QueryArgBoolList.ContainsKey(deepLinkResourceType))
            {
                var queryArgHandler = m_QueryArgBoolList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName.Equals(System.Net.WebUtility.UrlDecode(kv.Key)));
                if (queryArgHandler != null)
                {
                    InvokeBoolSetter(queryArgHandler, kv);
                }
            }
        }

        void ProcessIntKeyValue(KeyValuePair<string, string> kv, DeepLinkResourceType deepLinkResourceType)
        {
            if (m_QueryArgIntList.ContainsKey(deepLinkResourceType))
            {
                var queryArgHandler = m_QueryArgIntList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName.Equals(System.Net.WebUtility.UrlDecode(kv.Key)));
                if (queryArgHandler != null)
                {
                    InvokeIntSetter(queryArgHandler, kv);
                }
            }
        }

        void ProcessDoubleValue(KeyValuePair<string, string> kv, DeepLinkResourceType deepLinkResourceType)
        {
            if (m_QueryArgDoubleList.ContainsKey(deepLinkResourceType))
            {
                var queryArgHandler = m_QueryArgDoubleList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName.Equals(System.Net.WebUtility.UrlDecode(kv.Key)));
                if (queryArgHandler != null)
                {
                    InvokeDoubleSetter(queryArgHandler, kv);
                }
            }
        }

        void ProcessFloatValue(KeyValuePair<string, string> kv, DeepLinkResourceType deepLinkResourceType)
        {
            if (m_QueryArgFloatList.ContainsKey(deepLinkResourceType))
            {
                var queryArgHandler = m_QueryArgFloatList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName.Equals(System.Net.WebUtility.UrlDecode(kv.Key)));
                if (queryArgHandler != null)
                {
                    InvokeFloatSetter(queryArgHandler, kv);
                }
            }
        }

        void ProcessStringValue(KeyValuePair<string, string> kv, DeepLinkResourceType deepLinkResourceType)
        {

            if (m_QueryArgStringList.ContainsKey(deepLinkResourceType))
            {
                var queryArgHandler = m_QueryArgStringList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName.Equals(System.Net.WebUtility.UrlDecode(kv.Key)));
                if (queryArgHandler != null)
                {
                    InvokeStringSetter(queryArgHandler, kv);
                }
            }
            if (m_QueryArgSerializableList.ContainsKey(deepLinkResourceType))
            {
                var queryArgHandler = m_QueryArgSerializableList[deepLinkResourceType].FirstOrDefault(x => x.UniqueName.Equals(System.Net.WebUtility.UrlDecode(kv.Key)));
                if (queryArgHandler != null)
                {
                    InvokeStringSetter(queryArgHandler, kv);
                }
            }
        }

        void InvokeIntSetter(QueryArgumentHandler<int> queryArgMethod, KeyValuePair<string, string> kv)
        {
            if (int.TryParse(System.Net.WebUtility.UrlDecode(kv.Value), out int intValue))
            {
                queryArgMethod.ValueSetter(intValue);
            }
        }

        void InvokeStringSetter(QueryArgumentHandler<string> queryArgMethod, KeyValuePair<string, string> kv)
        {
            queryArgMethod.ValueSetter(System.Net.WebUtility.UrlDecode(kv.Value));
        }

        void InvokeBoolSetter(QueryArgumentHandler<bool> queryArgMethod, KeyValuePair<string, string> kv)
        {
            if (bool.TryParse(System.Net.WebUtility.UrlDecode(kv.Value), out bool boolValue))
            {
                queryArgMethod.ValueSetter(boolValue);
            }
        }

        void InvokeDoubleSetter(QueryArgumentHandler<double> queryArgMethod, KeyValuePair<string, string> kv)
        {
            if (double.TryParse(System.Net.WebUtility.UrlDecode(kv.Value), out double doubleValue))
            {
                queryArgMethod.ValueSetter(doubleValue);
            }
        }

        void InvokeFloatSetter(QueryArgumentHandler<float> queryArgMethod, KeyValuePair<string, string> kv)
        {
            if (float.TryParse(System.Net.WebUtility.UrlDecode(kv.Value), out float floatValue))
            {
                queryArgMethod.ValueSetter(floatValue);
            }
        }
    }
}
