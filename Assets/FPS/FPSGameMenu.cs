using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// FPS Game Menu â€” handles Pause Menu, Death Screen, Objective Tracking, and Victory Banner.
///
/// Features:
///   â€¢ [ESC] Pause Menu (Resume, Restart, Main Menu, Quit)
///   â€¢ Game Over / Death Screen (Restart, Main Menu) triggered by PlayerHealth
///   â€¢ Tactical Objective HUD (live remaining hostiles tracker from FPSEnemy)
///   â€¢ Victory Banner when all enemies are neutralized
///   â€¢ Auto-generates placeholder UI if panels are not wired in Inspector
/// </summary>
[DisallowMultipleComponent]
public class FPSGameMenu : MonoBehaviour
{
    // â”€â”€ Inspector References â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    [Header("Panels")]
    [Tooltip("Pause Menu panel root.")]
    [SerializeField] private GameObject pausePanel;
    [Tooltip("Game Over / Death Screen panel root.")]
    [SerializeField] private GameObject deathPanel;
    [Tooltip("Mission Objective HUD card.")]
    [SerializeField] private GameObject objectivePanel;
    [Tooltip("Victory Screen banner root.")]
    [SerializeField] private GameObject victoryPanel;

    [Header("Objective Text")]
    [SerializeField] private TextMeshProUGUI objectiveText;
    [SerializeField] private TextMeshProUGUI enemiesRemainingText;

    [Header("Player & System References")]
    [SerializeField] private FPSController    fpsController;
    [SerializeField] private FPSWeaponManager weaponManager;
    [SerializeField] private PlayerHealth     playerHealth;

    // â”€â”€ Runtime State â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private bool _isPaused;
    private bool _isGameOver;
    private bool _isVictory;
    private int  _totalEnemies;
    private int  _aliveEnemies;
    private readonly List<FPSEnemy> _trackedEnemies = new();

    public static FPSGameMenu Instance { get; private set; }
    public bool IsPaused => _isPaused;
    public bool IsGameOver => _isGameOver;

    // â”€â”€ Unity Lifecycle â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        ResolvePlayerReferences();
        InitializeObjectiveTracker();

        // Ensure UI panels are generated if missing
        if (pausePanel == null || deathPanel == null || objectivePanel == null || victoryPanel == null)
        {
            BuildPlaceholderUI();
        }

        if (pausePanel != null)   pausePanel.SetActive(false);
        if (deathPanel != null)   deathPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (objectivePanel != null) objectivePanel.SetActive(true);

        UpdateObjectiveHUD();
    }

    private void Start()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDeath.AddListener(OnPlayerDeath);
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (playerHealth != null)
        {
            playerHealth.OnDeath.RemoveListener(OnPlayerDeath);
        }
    }

    private void Update()
    {
        // Don't toggle pause if dead or victorious
        if (_isGameOver || _isVictory) return;

        // Escape toggles Pause Menu
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // If inventory panel is open, let inventory handle closing first
            var invUI = GetComponent<FPSInventoryUI>();
            if (invUI != null && Cursor.visible && !_isPaused)
            {
                invUI.ToggleInventory();
                return;
            }

            TogglePause();
        }
    }

    // â”€â”€ Pause Logic â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public void TogglePause()
    {
        if (_isPaused) ResumeGame();
        else           PauseGame();
    }

    public void PauseGame()
    {
        if (_isGameOver) return;

        _isPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null) pausePanel.SetActive(true);

        SetPlayerControlsActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    public void ResumeGame()
    {
        _isPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);

        SetPlayerControlsActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded("SceneMainMenu"))
        {
            SceneManager.LoadScene("SceneMainMenu");
        }
        else
        {
            Debug.LogWarning("[FPSGameMenu] SceneMainMenu not in Build Settings.");
            RestartGame();
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // â”€â”€ Game Over / Victory â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void OnPlayerDeath()
    {
        if (_isGameOver) return;
        _isGameOver = true;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(true);

        SetPlayerControlsActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    private void TriggerVictory()
    {
        if (_isVictory || _isGameOver) return;
        _isVictory = true;

        if (victoryPanel != null) victoryPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    // â”€â”€ Objective Tracker â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void InitializeObjectiveTracker()
    {
        _trackedEnemies.Clear();
        FPSEnemy[] enemies = FindObjectsByType<FPSEnemy>(FindObjectsSortMode.None);
        foreach (var enemy in enemies)
        {
            if (enemy == null) continue;
            _trackedEnemies.Add(enemy);
            enemy.OnDeath.AddListener(() => OnEnemyDefeated(enemy));
        }

        _totalEnemies = _trackedEnemies.Count;
        _aliveEnemies = _totalEnemies;
    }

    private void OnEnemyDefeated(FPSEnemy enemy)
    {
        _aliveEnemies = Mathf.Max(0, _aliveEnemies - 1);
        UpdateObjectiveHUD();

        if (_aliveEnemies <= 0)
        {
            TriggerVictory();
        }
    }

    private void UpdateObjectiveHUD()
    {
        if (enemiesRemainingText != null)
        {
            enemiesRemainingText.text = $"Hostiles: <color=#FFD166><b>{_aliveEnemies} / {_totalEnemies}</b></color>";
        }

        if (objectiveText != null)
        {
            if (_aliveEnemies > 0)
                objectiveText.text = "â€¢ Neutralize all hostiles\nâ€¢ Secure keycard & unlock armory";
            else
                objectiveText.text = "<color=#48E572>âœ“ All Hostiles Neutralized!</color>\nâ€¢ Explore & clear remaining vault";
        }
    }

    // â”€â”€ Helper Utilities â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    private void ResolvePlayerReferences()
    {
        if (fpsController == null)
            fpsController = FindFirstObjectByType<FPSController>();

        if (weaponManager == null && fpsController != null)
            weaponManager = fpsController.GetComponent<FPSWeaponManager>();

        if (playerHealth == null && fpsController != null)
            playerHealth = fpsController.GetComponent<PlayerHealth>();
    }

    private void SetPlayerControlsActive(bool active)
    {
        if (fpsController != null)
        {
            fpsController.enabled = active;
        }

        if (weaponManager != null)
        {
            if (weaponManager.CurrentWeapon != null)
                weaponManager.CurrentWeapon.enabled = active;
            weaponManager.enabled = active;
        }
    }

    // â”€â”€ Runtime Placeholder UI Generator â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public void BuildPlaceholderUI()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform canvasTransform = canvas.transform;

        // 1. Objective HUD (Top-Left)
        if (objectivePanel == null)
        {
            GameObject objRoot = new GameObject("ObjectivePanel", typeof(RectTransform), typeof(Image));
            objRoot.transform.SetParent(canvasTransform, false);
            var rt = objRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot     = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(40f, -40f);
            rt.sizeDelta = new Vector2(320f, 96f);
            objRoot.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 0.88f);

            // Title
            GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(objRoot.transform, false);
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.65f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(15f, 0f);
            trt.offsetMax = new Vector2(-15f, -6f);
            var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            titleTmp.text = "<b><color=#90A0B5>TACTICAL OBJECTIVE</color></b>";
            titleTmp.fontSize = 15;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;

            // Hostiles text
            GameObject hostilesGo = new GameObject("HostilesText", typeof(RectTransform), typeof(TextMeshProUGUI));
            hostilesGo.transform.SetParent(objRoot.transform, false);
            var hrt = hostilesGo.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 0.35f);
            hrt.anchorMax = new Vector2(1f, 0.68f);
            hrt.offsetMin = new Vector2(15f, 0f);
            hrt.offsetMax = new Vector2(-15f, 0f);
            enemiesRemainingText = hostilesGo.GetComponent<TextMeshProUGUI>();
            enemiesRemainingText.text = "Hostiles: <color=#FFD166><b>5 / 5</b></color>";
            enemiesRemainingText.fontSize = 18;
            enemiesRemainingText.alignment = TextAlignmentOptions.MidlineLeft;

            // Sub text
            GameObject subGo = new GameObject("SubText", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(objRoot.transform, false);
            var srt = subGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0.35f);
            srt.offsetMin = new Vector2(15f, 4f);
            srt.offsetMax = new Vector2(-15f, 0f);
            objectiveText = subGo.GetComponent<TextMeshProUGUI>();
            objectiveText.text = "â€¢ Neutralize all hostiles\nâ€¢ Secure armory vault";
            objectiveText.fontSize = 13;
            objectiveText.color = new Color(0.75f, 0.8f, 0.85f);
            objectiveText.alignment = TextAlignmentOptions.TopLeft;

            objectivePanel = objRoot;
        }

        // 2. Pause Menu Panel
        if (pausePanel == null)
        {
            pausePanel = CreateModalPanel(canvasTransform, "PauseMenuPanel", "<b>PAUSED</b>", new Color(0.06f, 0.08f, 0.12f, 0.94f));
            Transform listParent = pausePanel.transform.Find("ButtonsContainer");
            CreateMenuButton(listParent, "ResumeButton", "RESUME GAME", new Color(0.25f, 0.65f, 0.95f), ResumeGame);
            CreateMenuButton(listParent, "RestartButton", "RESTART ARENA", new Color(0.85f, 0.55f, 0.15f), RestartGame);
            CreateMenuButton(listParent, "MainMenuButton", "MAIN MENU", new Color(0.4f, 0.45f, 0.55f), LoadMainMenu);
            CreateMenuButton(listParent, "QuitButton", "QUIT TO DESKTOP", new Color(0.6f, 0.2f, 0.2f), QuitGame);
        }

        // 3. Game Over / Death Panel
        if (deathPanel == null)
        {
            deathPanel = CreateModalPanel(canvasTransform, "DeathScreenPanel", "<color=#FF3344><b>YOU DIED</b></color>\n<size=40%><color=#A0A5B0>Combat Life Terminated</size></color>", new Color(0.12f, 0.02f, 0.03f, 0.94f));
            Transform listParent = deathPanel.transform.Find("ButtonsContainer");
            CreateMenuButton(listParent, "TryAgainButton", "TRY AGAIN", new Color(0.85f, 0.2f, 0.25f), RestartGame);
            CreateMenuButton(listParent, "MainMenuButton", "MAIN MENU", new Color(0.4f, 0.45f, 0.55f), LoadMainMenu);
        }

        // 4. Victory Screen Panel
        if (victoryPanel == null)
        {
            victoryPanel = CreateModalPanel(canvasTransform, "VictoryScreenPanel", "<color=#48E572><b>MISSION COMPLETE</b></color>\n<size=40%><color=#D0E5D5>Arena Hostiles Cleared</size></color>", new Color(0.02f, 0.10f, 0.05f, 0.94f));
            Transform listParent = victoryPanel.transform.Find("ButtonsContainer");
            CreateMenuButton(listParent, "ContinueButton", "CONTINUE COMBAT", new Color(0.25f, 0.75f, 0.4f), () => { if (victoryPanel != null) victoryPanel.SetActive(false); ResumeGame(); });
            CreateMenuButton(listParent, "RestartButton", "REPLAY ARENA", new Color(0.85f, 0.55f, 0.15f), RestartGame);
            CreateMenuButton(listParent, "MainMenuButton", "MAIN MENU", new Color(0.4f, 0.45f, 0.55f), LoadMainMenu);
        }
    }

    private GameObject CreateModalPanel(Transform parent, string name, string headerText, Color bgColor)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(460f, 480f);
        rt.anchoredPosition = Vector2.zero;
        root.GetComponent<Image>().color = bgColor;

        // Title
        GameObject titleGo = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(root.transform, false);
        var trt = titleGo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot     = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -25f);
        trt.sizeDelta = new Vector2(-40f, 100f);
        var tmp = titleGo.GetComponent<TextMeshProUGUI>();
        tmp.text = headerText;
        tmp.fontSize = 32;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.font = TMP_Settings.defaultFontAsset;

        // Buttons container
        GameObject container = new GameObject("ButtonsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
        container.transform.SetParent(root.transform, false);
        var crt = container.GetComponent<RectTransform>();
        crt.anchorMin = Vector2.zero;
        crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(40f, 35f);
        crt.offsetMax = new Vector2(-40f, -135f);
        var vlg = container.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 14f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandHeight = false;

        return root;
    }

    private GameObject CreateMenuButton(Transform parent, string name, string label, Color btnColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(parent, false);
        var rt = btnGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, 52f);
        var img = btnGo.GetComponent<Image>();
        img.color = btnColor;

        var btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        // Hover / Pressed colors
        var colors = btn.colors;
        colors.normalColor = btnColor;
        colors.highlightedColor = Color.Lerp(btnColor, Color.white, 0.25f);
        colors.pressedColor = Color.Lerp(btnColor, Color.black, 0.25f);
        btn.colors = colors;

        // Label
        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(btnGo.transform, false);
        var lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        var tmp = labelGo.GetComponent<TextMeshProUGUI>();
        tmp.text = $"<b>{label}</b>";
        tmp.fontSize = 20;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.font = TMP_Settings.defaultFontAsset;

        return btnGo;
    }
}

