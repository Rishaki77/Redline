using System;
using System.Collections.Generic;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// Exposes methods to handle the registration and invocation of <see cref="QueryArgumentHandler{T}"/> to get and set query arguments for any resource supporting deep linking.
    /// </summary>
    public interface IQueryArgumentsProcessor
    {
        /// <summary>
        /// Registers a <see cref="QueryArgumentHandler{T}"/> that will be invoked to get and set the query arguments for a <see cref="DeepLinkResourceType"/>.
        /// </summary>
        /// <typeparam name="T">T is either int, bool, double, float, string or ISerializable Type.</typeparam>
        /// <param name="queryArgumentHandler">The <see cref="QueryArgumentHandler{T}"/> to register.</param>
        /// <param name="deepLinkResourceType">The <see cref="DeepLinkResourceType"/> to register the <see cref="QueryArgumentHandler{T}"/> against.</param>
        void Register<T>(QueryArgumentHandler<T> queryArgumentHandler, DeepLinkResourceType deepLinkResourceType);

        /// <summary>
        /// Unregisters a <see cref="QueryArgumentHandler{T}"/>.
        /// </summary>
        /// <typeparam name="T">T is either int, bool, double, float, string or ISerializable Type.</typeparam>
        /// <param name="queryArgumentHandler">The <see cref="QueryArgumentHandler{T}"/> to unregister.</param>
        /// <param name="deepLinkResourceType">The <see cref="DeepLinkResourceType"/> to unregister the <see cref="QueryArgumentHandler{T}"/> from.</param>
        void Unregister<T>(QueryArgumentHandler<T> queryArgumentHandler, DeepLinkResourceType deepLinkResourceType);

        /// <summary>
        /// Gets the list of <see cref="QueryArgumentHandler{T}"/> unique name registered for a <see cref="DeepLinkResourceType"/>.
        /// </summary>
        /// <param name="deepLinkResourceType">The <see cref="DeepLinkResourceType"/> to filter <see cref="QueryArgumentHandler{T}"/> unique name.</param>
        /// <returns>The list of <see cref="QueryArgumentHandler{T}"/> unique name registered for a <see cref="DeepLinkResourceType"/></returns>
        List<string> GetUniqueNameList(DeepLinkResourceType deepLinkResourceType);

        /// <summary>
        /// Invokes all <see cref="QueryArgumentHandler{T}"/> registered for the key names found in the query string argument.
        /// </summary>
        /// <param name="deepLinkInfo">The <see cref="DeepLinkInfo"/> instance holding query arguments key value pairs to process.</param>
        void Process(DeepLinkInfo deepLinkInfo);
    }
}
