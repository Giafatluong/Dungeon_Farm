using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main Menu and Pause Menu interface at Base.
/// Uses the scene-authored MainMenuCanvas hierarchy in Base.unity.
/// When opened: Automatically hides player and ingame HUD, displaying only the peaceful nature background behind!
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    public static MainMenuUI Instance { get; private set; }

    private static bool _hasShownInitialMenu = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _hasShownInitialMenu = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInitializeOnStart()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!_hasShownInitialMenu && (sceneName == "Base" || sceneName.Contains("Base")))
        {
            EnsureInstance();
            if (Instance != null)
            {
                Instance.Open();
                _hasShownInitialMenu = true;
            }
        }
    }

    public static MainMenuUI EnsureInstance()
    {
        if (Instance != null) return Instance;

        MainMenuUI found = FindFirstObjectByType<MainMenuUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            Instance = found;
            Instance.AutoBindReferences();
            return Instance;
        }

        return null;
    }

    #region Inspector & State
    [Header("Menu State")]
    private bool isMenuOpen = false;
    private bool isBaseScene = false;
    public bool IsOpen => isMenuOpen;

    [Header("UI Hierarchy References")]
    [SerializeField] private Canvas targetCanvas;
    [SerializeField] private GameObject menuRootGO;
    [SerializeField] private CanvasGroup menuCanvasGroup;

    [Header("Sub-panels")]
    [SerializeField] private GameObject mainButtonsPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject confirmNewGamePanel;

    [Header("Text labels")]
    [SerializeField] private TextMeshProUGUI saveInfoText;
    [SerializeField] private TextMeshProUGUI fullscreenBtnText;
    [SerializeField] private TextMeshProUGUI soundBtnText;

    [Header("HUD")]
    [SerializeField] private GameObject hudMenuButtonGO;

    // Track hidden gameplay elements
    private readonly List<Renderer> hiddenPlayerRenderers = new();
    private readonly List<GameObject> hiddenHUDObjects = new();
    #endregion

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        isBaseScene = SceneManager.GetActiveScene().name.Equals("Base", System.StringComparison.OrdinalIgnoreCase);
        AutoBindReferences();

        if (!isMenuOpen)
        {
            if (menuRootGO != null) menuRootGO.SetActive(false);
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            SetGameplayEntitiesVisible(true);
        }
    }

    private void OnEnable()
    {
        isBaseScene = SceneManager.GetActiveScene().name.Equals("Base", System.StringComparison.OrdinalIgnoreCase);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isBaseScene = scene.name.Equals("Base", System.StringComparison.OrdinalIgnoreCase);
        if (isBaseScene)
        {
            AutoBindReferences();
            RefreshSaveSummary();
        }
        else
        {
            if (isMenuOpen) Close();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            if (isMenuOpen)
            {
                if (Time.timeScale == 0f) Time.timeScale = 1f;
                SetGameplayEntitiesVisible(true);
            }
        }
    }

    private void Update()
    {
        // HUD corner button only displayed when in Base and menu is closed
        if (hudMenuButtonGO != null)
        {
            bool shouldShowHudBtn = isBaseScene && !isMenuOpen;
            if (hudMenuButtonGO.activeSelf != shouldShowHudBtn)
            {
                hudMenuButtonGO.SetActive(shouldShowHudBtn);
            }
        }

        if (!isBaseScene) return;

        // Press ESC to open / close Main Menu
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isMenuOpen)
            {
                UIEscapeManager.ConsumeEscape();
                // If in a subpanel (Settings, HowToPlay, Confirm), return to main menu
                if (howToPlayPanel != null && howToPlayPanel.activeSelf)
                {
                    ShowSubPanel(mainButtonsPanel);
                }
                else if (settingsPanel != null && settingsPanel.activeSelf)
                {
                    ShowSubPanel(mainButtonsPanel);
                }
                else if (confirmNewGamePanel != null && confirmNewGamePanel.activeSelf)
                {
                    ShowSubPanel(mainButtonsPanel);
                }
                else
                {
                    Close();
                }
            }
            else
            {
                // Only open if no other blocking modal is open and escape was not consumed this frame
                if (!IsOtherBlockingUIOpen())
                {
                    UIEscapeManager.ConsumeEscape();
                    Open();
                }
            }
        }
    }

    private bool IsOtherBlockingUIOpen()
    {
        if (UIEscapeManager.IsEscapeConsumedThisFrame()) return true;
        if (UIEscapeManager.IsAnyOtherUIOpen()) return true;
        if (DayTransitionUI.Instance != null && DayTransitionUI.Instance.IsOpen) return true;
        if (KitchenUI.Instance != null && KitchenUI.Instance.IsOpen) return true;
        if (ChestUI.Instance != null && ChestUI.Instance.IsOpen) return true;
        if (StatueUI.Instance != null && StatueUI.Instance.IsOpen) return true;
        if (DungeonEntranceUI.Instance != null && DungeonEntranceUI.Instance.IsOpen) return true;
        return false;
    }

    #region Open & Close Controls
    public void Open()
    {
        if (isMenuOpen) return;

        // Auto-save current game progress when opening the menu
        GameSaveManager.SaveAll("MainMenuOpened");

        AutoBindReferences();
        RefreshSaveSummary();
        ShowSubPanel(mainButtonsPanel);

        // 1. Hide Player and ingame HUD, leaving the background game environment visible
        SetGameplayEntitiesVisible(false);

        if (menuRootGO != null)
        {
            menuRootGO.SetActive(true);
            EnsureMenuButtonHoverGlow();
        }
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 1f;
            menuCanvasGroup.blocksRaycasts = true;
            menuCanvasGroup.interactable = true;
        }

        isMenuOpen = true;
        Time.timeScale = 0f; // Pause game action when in Main Menu
        AudioManager.Instance?.PlayMainMenuMusic();
    }

    public void Close()
    {
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 0f;
            menuCanvasGroup.blocksRaycasts = false;
            menuCanvasGroup.interactable = false;
        }
        if (menuRootGO != null)
        {
            menuRootGO.SetActive(false);
        }

        // 2. Restore Player and HUD elements for gameplay
        SetGameplayEntitiesVisible(true);

        isMenuOpen = false;
        Time.timeScale = (CombatManager.Instance != null && CombatManager.Instance.isCombatActive && !CombatManager.Instance.isPreparingCombat)
            ? CombatManager.BattleSpeed
            : 1f; // Restore game time (preserving active combat BattleSpeed if any)

        if (isBaseScene)
        {
            if (KitchenUI.Instance != null && KitchenUI.Instance.IsOpen)
            {
                AudioManager.Instance?.PlayCookingMusic();
            }
            else
            {
                AudioManager.Instance?.PlayFarmMusic();
            }
        }

        // Resume/Start tutorial flow if tutorial is active
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.OnMainMenuClosed();
        }
    }

    private void ShowSubPanel(GameObject activePanel)
    {
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(mainButtonsPanel == activePanel);
        if (howToPlayPanel != null) howToPlayPanel.SetActive(howToPlayPanel == activePanel);
        if (settingsPanel != null) settingsPanel.SetActive(settingsPanel == activePanel);
        if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(confirmNewGamePanel == activePanel);
        EnsureMenuButtonHoverGlow();
    }

    /// <summary>
    /// Guarantees that every button in the Main Menu hierarchy has UIButtonHoverGlow attached,
    /// initialized with golden outline, surface illumination, and text hover effects.
    /// </summary>
    public void EnsureMenuButtonHoverGlow()
    {
        if (menuRootGO != null)
        {
            Button[] buttons = menuRootGO.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null)
                {
                    UIButtonHoverGlow glow = UIButtonHoverGlow.Ensure(buttons[i]);
                    if (glow != null) glow.RefreshOutline();
                }
            }
        }

        if (hudMenuButtonGO != null)
        {
            Button hudBtn = hudMenuButtonGO.GetComponent<Button>();
            if (hudBtn != null)
            {
                UIButtonHoverGlow glow = UIButtonHoverGlow.Ensure(hudBtn);
                if (glow != null) glow.RefreshOutline();
            }
        }
    }

    /// <summary>
    /// Shows or hides Player character and ingame HUD (Hotbar, health bar, inventory...)
    /// Allows the Main Menu to see through cleanly to the tranquil game environment!
    /// </summary>
    private void SetGameplayEntitiesVisible(bool visible)
    {
        if (!visible)
        {
            hiddenPlayerRenderers.Clear();
            hiddenHUDObjects.Clear();

            // 1. Temporarily hide Player SpriteRenderer (so character doesn't block background)
            PlayerMovement pm = PlayerMovement.Instance != null ? PlayerMovement.Instance : FindFirstObjectByType<PlayerMovement>();
            if (pm != null)
            {
                SpriteRenderer[] srs = pm.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    if (srs[i] != null && srs[i].enabled)
                    {
                        hiddenPlayerRenderers.Add(srs[i]);
                        srs[i].enabled = false;
                    }
                }
            }

            // 2. Temporarily hide Hotbar and bottom toolbars
            CurrentItemPanel cip = FindFirstObjectByType<CurrentItemPanel>(FindObjectsInactive.Include);
            if (cip != null && cip.gameObject.activeSelf)
            {
                hiddenHUDObjects.Add(cip.gameObject);
                cip.gameObject.SetActive(false);
            }

            // 3. Temporarily hide HealthBarCanvas if present
            GameObject hbCanvas = GameObject.Find("HealthBarCanvas");
            if (hbCanvas == null) hbCanvas = GameObject.Find("HealthBarcanvas");
            if (hbCanvas != null && hbCanvas.activeSelf)
            {
                hiddenHUDObjects.Add(hbCanvas);
                hbCanvas.SetActive(false);
            }

            // 4. Temporarily hide MiddleBar if present
            GameObject middleBar = GameObject.Find("MiddleBar");
            if (middleBar != null && middleBar.activeSelf)
            {
                hiddenHUDObjects.Add(middleBar);
                middleBar.SetActive(false);
            }
        }
        else
        {
            // Restore Player renderers
            for (int i = 0; i < hiddenPlayerRenderers.Count; i++)
            {
                if (hiddenPlayerRenderers[i] != null)
                {
                    hiddenPlayerRenderers[i].enabled = true;
                }
            }
            hiddenPlayerRenderers.Clear();

            // Absolute guarantee: always force Player renderers to enabled when leaving Main Menu
            PlayerMovement pm = PlayerMovement.Instance != null ? PlayerMovement.Instance : FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            if (pm != null)
            {
                SpriteRenderer[] srs = pm.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    if (srs[i] != null) srs[i].enabled = true;
                }
                pm.EnsurePlayerVisibility();
            }
            GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null && playerGO != (pm != null ? pm.gameObject : null))
            {
                SpriteRenderer[] srs = playerGO.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    if (srs[i] != null) srs[i].enabled = true;
                }
            }

            // Restore HUD elements
            for (int i = 0; i < hiddenHUDObjects.Count; i++)
            {
                if (hiddenHUDObjects[i] != null)
                {
                    hiddenHUDObjects[i].SetActive(true);
                }
            }
            hiddenHUDObjects.Clear();
        }
    }
    #endregion

    #region Button Actions
    public void OnContinueClicked()
    {
        // If the player already finished the tutorial in this save or has advanced days/floors, keep tutorial dismissed
        bool isTutorialAlreadyDone = PlayerPrefs.GetInt(TutorialManager.TutorialDoneKey, 0) == 1
                                  || PlayerPrefs.GetInt("Farm_CurrentDay", 1) > 1
                                  || PlayerPrefs.GetInt("Dungeon_HighestUnlockedFloor", 1) > 1;

        if (isTutorialAlreadyDone)
        {
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.SkipOrCompleteTutorial();
            }
            if (IntroCutsceneController.Instance != null && IntroCutsceneController.Instance.IsPlaying)
            {
                IntroCutsceneController.Instance.SkipCutscene();
            }
            if (TutorialDialogueUI.Instance != null)
            {
                TutorialDialogueUI.Instance.HideDialogue();
            }
            if (CombatTutorialGuide.Instance != null)
            {
                CombatTutorialGuide.Instance.SkipTutorial();
            }
        }

        Close();
    }

    public void OnNewGameClicked()
    {
        ShowSubPanel(confirmNewGamePanel);
    }

    public void OnConfirmNewGameYes()
    {
        Debug.Log("[MainMenuUI] Resetting ALL game data for a completely fresh New Game...");

        // Dismiss menu visuals without prematurely triggering tutorial flow on the old scene before reload
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 0f;
            menuCanvasGroup.blocksRaycasts = false;
            menuCanvasGroup.interactable = false;
        }
        if (menuRootGO != null)
        {
            menuRootGO.SetActive(false);
        }
        SetGameplayEntitiesVisible(true);
        isMenuOpen = false;
        ShowSubPanel(mainButtonsPanel);
        Time.timeScale = 1f;
        _hasShownInitialMenu = true;

        GameSaveManager.ResetAllGameData();

        // Reload Base scene WITHOUT calling GameSaveManager.SaveAll in onBeforeLoad (which would overwrite the fresh reset!)
        if (LoadingScreenUI.Instance != null)
        {
            LoadingScreenUI.Instance.LoadScene(
                "Base",
                targetFloor: -1,
                onBeforeLoad: () =>
                {
                    GameSaveManager.ResetAllGameData();
                },
                onAfterLoad: () =>
                {
                    if (TutorialManager.Instance != null)
                    {
                        TutorialManager.Instance.EnsureTutorialCropsReady(force: true);
                        TutorialManager.Instance.StartTutorialFlow();
                    }
                }
            );
        }
        else
        {
            SceneManager.LoadScene("Base");
        }
    }

    public void OnConfirmNewGameNo()
    {
        ShowSubPanel(mainButtonsPanel);
    }

    public void OnHowToPlayClicked()
    {
        ShowSubPanel(howToPlayPanel);
    }

    public void OnSettingsClicked()
    {
        UpdateSettingsButtonsText();
        ShowSubPanel(settingsPanel);
    }

    public void OnToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        StartCoroutine(UpdateFullscreenTextNextFrame());
    }

    private IEnumerator UpdateFullscreenTextNextFrame()
    {
        yield return null;
        UpdateSettingsButtonsText();
    }

    public void OnToggleSound()
    {
        if (AudioManager.Instance != null)
        {
            if (AudioManager.Instance.IsMuted)
            {
                AudioManager.Instance.IsMuted = false;
                AudioManager.Instance.MasterVolume = 1f;
            }
            else
            {
                float cur = AudioManager.Instance.MasterVolume;
                if (cur > 0.87f) AudioManager.Instance.MasterVolume = 0.75f;
                else if (cur > 0.62f) AudioManager.Instance.MasterVolume = 0.50f;
                else if (cur > 0.37f) AudioManager.Instance.MasterVolume = 0.25f;
                else AudioManager.Instance.IsMuted = true;
            }
        }
        else
        {
            AudioListener.volume = AudioListener.volume > 0f ? 0f : 1f;
        }
        UpdateSettingsButtonsText();
    }

    private void UpdateSettingsButtonsText()
    {
        if (fullscreenBtnText != null)
        {
            fullscreenBtnText.text = Screen.fullScreen ? "Chế Độ: [ TOÀN MÀN HÌNH ]" : "Chế Độ: [ CỬA SỔ ]";
        }
        if (soundBtnText != null)
        {
            if (AudioManager.Instance != null)
            {
                if (AudioManager.Instance.IsMuted || AudioManager.Instance.MasterVolume <= 0.01f)
                {
                    soundBtnText.text = "Âm Thanh: [ TẮT TIẾNG ]";
                }
                else
                {
                    int pct = Mathf.RoundToInt(AudioManager.Instance.MasterVolume * 100f);
                    soundBtnText.text = $"Âm Thanh: [ BẬT {pct}% ]";
                }
            }
            else
            {
                soundBtnText.text = AudioListener.volume > 0f ? "Âm Thanh: [ BẬT 100% ]" : "Âm Thanh: [ TẮT TIẾNG ]";
            }
        }
    }

    public void OnQuitClicked()
    {
        Debug.Log("[MainMenuUI] Quitting Game... Auto-saving all progress first.");
        GameSaveManager.SaveAll("QuitButtonClicked");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnBackToMenuClicked()
    {
        ShowSubPanel(mainButtonsPanel);
    }
    #endregion

    #region AutoBind References & Save Summary
    public void AutoBindReferences()
    {
        if (targetCanvas == null)
        {
            targetCanvas = GetComponent<Canvas>();
            if (targetCanvas == null && menuRootGO != null)
                targetCanvas = menuRootGO.GetComponentInParent<Canvas>();
        }
        if (targetCanvas != null)
        {
            targetCanvas.sortingOrder = 1000;
        }

        if (menuRootGO == null)
        {
            Transform rootT = transform.Find("MainMenu_Root");
            if (rootT != null) menuRootGO = rootT.gameObject;
        }

        if (menuRootGO != null)
        {
            if (menuCanvasGroup == null)
                menuCanvasGroup = menuRootGO.GetComponent<CanvasGroup>();

            Transform cm = menuRootGO.transform.Find("CenterModal");
            if (cm != null)
            {
                if (saveInfoText == null)
                {
                    Transform saveT = cm.Find("SaveInfoBox/SaveText");
                    if (saveT != null) saveInfoText = saveT.GetComponent<TextMeshProUGUI>();
                }

                Transform contentArea = cm.Find("ContentArea");
                Transform panelParent = contentArea != null ? contentArea : cm;

                if (mainButtonsPanel == null)
                {
                    Transform mb = panelParent.Find("MainButtonsPanel");
                    if (mb != null) mainButtonsPanel = mb.gameObject;
                }
                if (howToPlayPanel == null)
                {
                    Transform htp = panelParent.Find("HowToPlayPanel");
                    if (htp != null) howToPlayPanel = htp.gameObject;
                }
                if (settingsPanel == null)
                {
                    Transform sp = panelParent.Find("SettingsPanel");
                    if (sp != null) settingsPanel = sp.gameObject;
                }
                if (confirmNewGamePanel == null)
                {
                    Transform cng = panelParent.Find("ConfirmNewGamePanel");
                    if (cng != null) confirmNewGamePanel = cng.gameObject;
                }

                if (settingsPanel != null)
                {
                    if (fullscreenBtnText == null)
                    {
                        Transform fs = settingsPanel.transform.Find("Btn_Display Mode");
                        if (fs != null) fullscreenBtnText = fs.GetComponentInChildren<TextMeshProUGUI>(true);
                    }
                    if (soundBtnText == null)
                    {
                        Transform snd = settingsPanel.transform.Find("Btn_Sound");
                        if (snd != null) soundBtnText = snd.GetComponentInChildren<TextMeshProUGUI>(true);
                    }
                }
            }
        }

        if (hudMenuButtonGO == null)
        {
            Transform hudT = transform.Find("HUD_MenuButton");
            if (hudT != null) hudMenuButtonGO = hudT.gameObject;
        }
    }

    private void RefreshSaveSummary()
    {
        if (saveInfoText == null) return;
        bool hasSave = GameSaveManager.HasSaveData();
        int currentDay = PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        int unlockedFloor = 1;
        if (ProgressionManager.Instance != null)
        {
            unlockedFloor = Mathf.Max(1, ProgressionManager.Instance.highestUnlockedFloor);
        }
        else
        {
            unlockedFloor = PlayerPrefs.GetInt("Dungeon_HighestUnlockedFloor", 1);
        }

        if (!hasSave)
        {
            saveInfoText.text = "Tiến Trình: <color=#FFE066><b>Mùa Vụ Mới</b></color> (Chưa có dữ liệu cũ)";
        }
        else
        {
            saveInfoText.text = $"Tiến Trình: <color=#FFE066><b>Ngày {currentDay}</b></color> | Hầm Ngục: <color=#FFE066><b>Tầng {unlockedFloor}</b></color>";
        }
    }
    #endregion

}
