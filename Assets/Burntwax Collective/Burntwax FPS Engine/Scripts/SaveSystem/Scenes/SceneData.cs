using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace Burntwax
{
    public class SceneData : MonoBehaviour
    {
        public SceneDataSO data;

        void Awake()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SceneData = this;
            }
            else
            {
                Debug.LogWarning("Entering runtime via Playground removes the capability to save/load and breaks scene switching. Recommend you enter through Init Menu unless you are testing a scene in isolation.");
            }


        }


        #region Save and Load

        public void Save(ref SceneSaveData saveData)
        {
            saveData.ID = data.Name;
            GameManager.Instance.currentSceneID = data.Name;
            Debug.Log($"Saving Scene with ID: {saveData.ID}");
        }

        public async Task LoadAsync(SceneSaveData saveData)
        {
            var tcs = new TaskCompletionSource<bool>();

            UnityEngine.Events.UnityAction<Scene, LoadSceneMode> handler = null;
            handler = (scene, mode) =>
            {
                tcs.SetResult(true);
                SceneManager.sceneLoaded -= handler;
            };

            SceneManager.sceneLoaded += handler;

            await GameManager.Instance.GetComponent<SceneLoader>()
                .LoadSceneByIndexAsync(saveData.ID);

            await tcs.Task;
        }





        #endregion
    }

    [System.Serializable]
    public struct SceneSaveData
    {
        public string ID;
    }
}