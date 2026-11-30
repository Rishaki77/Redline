using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Wires the Pause / Restart / Quit buttons in the scene to FPSGameMenu.
/// Binding happens at runtime so it keeps working even if FPSGameMenu is
/// rebuilt or the Canvas is reloaded.
/// </summary>
public class QuickMenuButtons : MonoBehaviour
{
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;

    private FPSGameMenu _menu;

    private void Start()
    {
        _menu = FPSGameMenu.Instance != null
            ? FPSGameMenu.Instance
            : FindFirstObjectByType<FPSGameMenu>();

        if (_menu == null)
        {
            Debug.LogWarning("[QuickMenuButtons] No FPSGameMenu found in scene.");
            return;
        }

        Bind(pauseButton,   _menu.TogglePause);
        Bind(restartButton, _menu.RestartGame);
        Bind(quitButton,    _menu.QuitGame);
    }

    private static void Bind(Button button, UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }
}
