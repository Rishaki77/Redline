using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Unity.Cloud.DeepLinking
{
    /// <summary>
    /// Holds information about a query argument handler of type <typeparamref name="T"/>.
    /// </summary>
    /// <remarks>
    /// Uses a <see cref="QueryArgumentsProcessor"/> to register and unregister a <see cref="QueryArgumentHandler{T}"/>.
    /// </remarks>
    /// <example>
    /// <code source="../Samples/Documentation/Scripting/QueryArgumentHandlerExample.cs" region="InitializeAndShutdown"/>
    /// </example>
    /// <typeparam name="T">Current type supported are <see cref="string"/>, <see cref="int"/>, <see cref="bool"/>, <see cref="double"/>, <see cref="float"/> and <see cref="ISerializable"/>..</typeparam>
    public class QueryArgumentHandler<T>
    {
        /// <summary>
        /// Gets the unique name identifying the managed values.
        /// </summary>
        public string UniqueName { get; set; }

        /// <summary>
        /// Gets the <see cref="Func{T}"/> to invoke to get the key value.
        /// </summary>
        public Func<T> ValueGetter { get; set; }

        /// <summary>
        /// Gets the <see cref="Action{T}"/> to invoke to set the key value.
        /// </summary>
        public Action<T> ValueSetter { get; set; }

        /// <summary>
        /// Creates a <see cref="QueryArgumentHandler{T}"/> for a value of type <typeparamref name="T"/>.
        /// </summary>
        /// <param name="uniqueName">The unique name identifying the managed values.</param>
        /// <param name="valueGetter">The <see cref="Func{T}"/> to invoke to get the key value.</param>
        /// <param name="valueSetter">The <see cref="Action{T}"/> to invoke to set the key value.</param>
        /// <exception cref="InvalidOperationException">Thrown if type T isn't supported.</exception>
        /// <remarks>Current type supported are <see cref="string"/>, <see cref="int"/>, <see cref="bool"/>, <see cref="double"/>, <see cref="float"/> and <see cref="ISerializable"/>.</remarks>
        public QueryArgumentHandler(string uniqueName, Func<T> valueGetter, Action<T> valueSetter)
        {
            switch (Type.GetTypeCode(typeof(T)))
            {
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                case TypeCode.UInt16:
                case TypeCode.UInt32:
                case TypeCode.UInt64:
                case TypeCode.Double:
                case TypeCode.String:
                case TypeCode.Decimal:
                case TypeCode.Single:
                case TypeCode.Boolean:
                    break;
                default:
                    if (!typeof(T).IsSerializable && !typeof(ISerializable).IsAssignableFrom(typeof(T)))
                        throw new InvalidOperationException("Unsupported Type. Only custom class with [Serializable] attribute are supported.");
                    break;
            }

            UniqueName = uniqueName;
            ValueGetter = valueGetter;
            ValueSetter = valueSetter;
        }
    }
}
