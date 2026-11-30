using UnityEngine;
using UnityEngine.UI;

public class InteractionPrompt : MonoBehaviour
{
    [SerializeField] private Text promptText;

    private void Awake()
    {
        Hide();
    }

    public void Show(string message)
    {
        if (promptText == null)
        {
            return;
        }

        promptText.text = message;
        promptText.enabled = true;
    }

    public void Hide()
    {
        if (promptText != null)
        {
            promptText.enabled = false;
        }
    }
}
