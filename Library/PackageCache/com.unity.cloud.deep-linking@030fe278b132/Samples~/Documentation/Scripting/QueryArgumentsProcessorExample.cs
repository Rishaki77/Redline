using System;
using Unity.Cloud.Common.Runtime;
using Unity.Cloud.DeepLinking;
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Unity.Cloud.DeepLinking.Documentation
{
    #region InitializeAndShutdown

    public class QueryArgumentsProcessorExample : MonoBehaviour
    {
        // Link this field to a Toggle gameobject in the Unity opened IDataset Hierarchy,
        [SerializeField]
        Toggle m_Toggle;

        readonly bool m_DefaultToggleValue = true;

        QueryArgumentHandler<bool> m_ToggleValueHandler;

        IQueryArgumentsProcessor m_QueryArgumentsProcessor;

        void Awake()
        {
            // Create a new instance of QueryArgumentsProcessor
            m_QueryArgumentsProcessor = new QueryArgumentsProcessor();

            // Create a QueryArgumentHandler for the boolean value of the Toggle UnityEngine.UI element
            m_ToggleValueHandler = new QueryArgumentHandler<bool>(
                "My Toggle",
                GetToogleValue,
                SetToggleValue
            );

            // Register the QueryArgumentHandler for the type IDataset on the QueryArgumentsProcessor
            m_QueryArgumentsProcessor.Register(m_ToggleValueHandler, DeepLinkResourceType.Dataset);

            // Set the default value for Toggle UnityEngine.UI element
            SetToggleValue(m_DefaultToggleValue);
        }

        void OnDestroy()
        {
            // Unregister the QueryArgumentHandler for the type IDataset
            m_QueryArgumentsProcessor.Unregister(m_ToggleValueHandler, DeepLinkResourceType.Dataset);
        }

        // Invoked to append the Toggle isOn value to the query part of a deep link being generated
        bool GetToogleValue()
        {
            return m_Toggle.isOn;
        }

        // Invoked to set the isOn value of the Toggle from a received deep link query value
        void SetToggleValue(bool value)
        {
            m_Toggle.isOn = value;
        }
    }

    #endregion

}

