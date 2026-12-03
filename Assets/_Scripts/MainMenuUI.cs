using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        _sliderTrackSprite = null;
        _sliderHandleSprite = null;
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
                _hasShownInitialMenu = true;
                Instance.Open(showFullBackground: true);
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
    private bool isInitialStartupMenu = false;
    public bool IsOpen => isMenuOpen;
    public bool IsInitialStartupMenu => isMenuOpen && isInitialStartupMenu;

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

    // Volume slider UI
    private Slider volumeSlider;
    private bool volumePrefsDirty = false;
    private static Sprite _sliderTrackSprite;
    private static Sprite _sliderHandleSprite;

    // Cached full-screen background Image on MainMenu_Root
    private Image menuBackgroundImage;
    private Sprite originalMenuBgSprite;
    private Color originalMenuBgColor = Color.white;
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
                    FlushVolumePrefsIfDirty();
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
        Open(showFullBackground: false);
    }

    public void Open(bool showFullBackground)
    {
        if (isMenuOpen) return;

        isInitialStartupMenu = showFullBackground;

        // Only auto-save when pausing in-game, never on initial boot before scene Start() loads saved data
        if (!showFullBackground)
        {
            GameSaveManager.SaveAll("MainMenuOpened");
        }

        AutoBindReferences();
        RefreshSaveSummary();
        ShowSubPanel(mainButtonsPanel);
        ApplyMenuBackgroundVisibility(showFullBackground);

        // Only hide player & HUD on the startup Main Menu; keep live world visible when pausing in-game
        if (showFullBackground)
        {
            SetGameplayEntitiesVisible(false);
        }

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

    private void ApplyMenuBackgroundVisibility(bool showFullBackground)
    {
        if (menuBackgroundImage == null && menuRootGO != null)
        {
            Image bgImg = menuRootGO.GetComponent<Image>();
            if (bgImg != null)
            {
                menuBackgroundImage = bgImg;
                originalMenuBgSprite = bgImg.sprite;
                originalMenuBgColor = bgImg.color;
            }
        }

        if (menuBackgroundImage == null) return;

        if (showFullBackground)
        {
            menuBackgroundImage.sprite = originalMenuBgSprite;
            menuBackgroundImage.color = originalMenuBgColor;
            menuBackgroundImage.enabled = true;
        }
        else
        {
            // Hide the opaque Main Menu backdrop while keeping raycast blocking over the gameplay scene
            menuBackgroundImage.sprite = null;
            menuBackgroundImage.color = new Color(0f, 0f, 0f, 0f);
            menuBackgroundImage.enabled = true;
        }
    }

    public void Close()
    {
        FlushVolumePrefsIfDirty();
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
        isInitialStartupMenu = false;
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
                if (buttons[i] != null && buttons[i].enabled)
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
        isInitialStartupMenu = false;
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
        EnsureVolumeSlider();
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

    private float GetCurrentVolumeNormalized()
    {
        if (AudioManager.Instance != null)
        {
            return AudioManager.Instance.IsMuted ? 0f : Mathf.Clamp01(AudioManager.Instance.MasterVolume);
        }
        return Mathf.Clamp01(AudioListener.volume);
    }

    private void UpdateSoundLabel(float normalizedVolume)
    {
        if (soundBtnText == null) return;
        int pct = Mathf.RoundToInt(Mathf.Clamp01(normalizedVolume) * 100f);
        if (pct <= 0)
        {
            soundBtnText.text = "Âm Lượng: <color=#FF7B7B>TẮT (0%)</color>";
        }
        else
        {
            soundBtnText.text = $"Âm Lượng: <color=#FFE066>{pct}%</color>";
        }
    }

    private void OnVolumeSliderChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMasterVolumeLive(clamped, saveToDisk: false);
        }
        else
        {
            AudioListener.volume = clamped;
        }
        volumePrefsDirty = true;
        UpdateSoundLabel(clamped);
    }

    private void OnVolumeSliderPointerUp()
    {
        FlushVolumePrefsIfDirty();
        if (GetCurrentVolumeNormalized() > 0.001f)
        {
            AudioManager.Instance?.PlayUIClick();
        }
    }

    private void FlushVolumePrefsIfDirty()
    {
        if (!volumePrefsDirty) return;
        volumePrefsDirty = false;
        PlayerPrefs.Save();
    }

    private void UpdateSettingsButtonsText()
    {
        if (fullscreenBtnText != null)
        {
            fullscreenBtnText.text = Screen.fullScreen ? "Chế Độ: [ TOÀN MÀN HÌNH ]" : "Chế Độ: [ CỬA SỔ ]";
        }

        float currentVolume = GetCurrentVolumeNormalized();
        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(currentVolume);
        }
        UpdateSoundLabel(currentVolume);
    }

    public void OnQuitClicked()
    {
        if (!isInitialStartupMenu)
        {
            Debug.Log("[MainMenuUI] Quitting Game... Auto-saving all progress first.");
            GameSaveManager.SaveAll("QuitButtonClicked");
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnBackToMenuClicked()
    {
        FlushVolumePrefsIfDirty();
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

            Image bgImg = menuRootGO.GetComponent<Image>();
            if (bgImg != null && bgImg != menuBackgroundImage)
            {
                menuBackgroundImage = bgImg;
                originalMenuBgSprite = bgImg.sprite;
                originalMenuBgColor = bgImg.color;
            }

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
                    EnsureVolumeSlider();
                }
            }
        }

        if (hudMenuButtonGO == null)
        {
            Transform hudT = transform.Find("HUD_MenuButton");
            if (hudT != null) hudMenuButtonGO = hudT.gameObject;
        }
    }

    private void EnsureVolumeSlider()
    {
        if (settingsPanel == null) return;

        Transform snd = settingsPanel.transform.Find("Btn_Sound");
        if (snd == null) return;

        Button oldBtn = snd.GetComponent<Button>();
        if (oldBtn != null) oldBtn.enabled = false;

        UIButtonHoverGlow oldGlow = snd.GetComponent<UIButtonHoverGlow>();
        if (oldGlow != null) oldGlow.enabled = false;

        Image cardBg = snd.GetComponent<Image>();
        if (cardBg != null) cardBg.raycastTarget = false;

        RectTransform cardRT = snd.GetComponent<RectTransform>();
        if (cardRT != null)
        {
            cardRT.sizeDelta = new Vector2(cardRT.sizeDelta.x, 104f);
        }

        if (soundBtnText == null)
        {
            Transform textT = snd.Find("Text");
            soundBtnText = textT != null
                ? textT.GetComponent<TextMeshProUGUI>()
                : snd.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (soundBtnText != null)
        {
            RectTransform labelRT = soundBtnText.rectTransform;
            labelRT.anchorMin = new Vector2(0f, 1f);
            labelRT.anchorMax = new Vector2(1f, 1f);
            labelRT.pivot = new Vector2(0.5f, 1f);
            labelRT.anchoredPosition = new Vector2(0f, -15f);
            labelRT.sizeDelta = new Vector2(-64f, 28f);

            soundBtnText.fontSize = 18f;
            soundBtnText.fontStyle = FontStyles.Bold;
            soundBtnText.alignment = TextAlignmentOptions.Center;
            soundBtnText.raycastTarget = false;
        }

        Transform existingSlider = snd.Find("VolumeSlider");
        if (existingSlider != null)
        {
            volumeSlider = existingSlider.GetComponent<Slider>();
        }
        else
        {
            GameObject sliderGO = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
            sliderGO.layer = snd.gameObject.layer;
            sliderGO.transform.SetParent(snd, false);

            RectTransform sliderRT = sliderGO.GetComponent<RectTransform>();
            sliderRT.anchorMin = new Vector2(0f, 0f);
            sliderRT.anchorMax = new Vector2(1f, 0f);
            sliderRT.pivot = new Vector2(0.5f, 0f);
            sliderRT.anchoredPosition = new Vector2(0f, 22f);
            sliderRT.sizeDelta = new Vector2(-84f, 30f);

            Sprite trackSprite = GetSliderTrackSprite();
            Sprite handleSprite = GetSliderHandleSprite();

            // Track background
            GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGO.layer = snd.gameObject.layer;
            bgGO.transform.SetParent(sliderGO.transform, false);
            RectTransform bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0f, 0.5f);
            bgRT.anchorMax = new Vector2(1f, 0.5f);
            bgRT.pivot = new Vector2(0.5f, 0.5f);
            bgRT.anchoredPosition = Vector2.zero;
            bgRT.sizeDelta = new Vector2(0f, 14f);

            Image bgImg = bgGO.GetComponent<Image>();
            bgImg.sprite = trackSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.14f, 0.09f, 0.06f, 0.92f);
            bgImg.raycastTarget = true;

            // Fill area + fill
            GameObject fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGO.layer = snd.gameObject.layer;
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform fillAreaRT = fillAreaGO.GetComponent<RectTransform>();
            fillAreaRT.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRT.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRT.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRT.anchoredPosition = Vector2.zero;
            fillAreaRT.sizeDelta = new Vector2(0f, 14f);

            GameObject fillGO = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGO.layer = snd.gameObject.layer;
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            RectTransform fillRT = fillGO.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = new Vector2(0f, 1f);
            fillRT.pivot = new Vector2(0.5f, 0.5f);
            fillRT.anchoredPosition = Vector2.zero;
            fillRT.sizeDelta = Vector2.zero;

            Image fillImg = fillGO.GetComponent<Image>();
            fillImg.sprite = trackSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = new Color(0.95f, 0.76f, 0.24f, 1f);
            fillImg.raycastTarget = false;

            // Handle slide area + handle
            GameObject handleAreaGO = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaGO.layer = snd.gameObject.layer;
            handleAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform handleAreaRT = handleAreaGO.GetComponent<RectTransform>();
            handleAreaRT.anchorMin = Vector2.zero;
            handleAreaRT.anchorMax = Vector2.one;
            handleAreaRT.pivot = new Vector2(0.5f, 0.5f);
            handleAreaRT.anchoredPosition = Vector2.zero;
            handleAreaRT.sizeDelta = new Vector2(-24f, 0f);

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            handleGO.layer = snd.gameObject.layer;
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            RectTransform handleRT = handleGO.GetComponent<RectTransform>();
            handleRT.anchorMin = new Vector2(0f, 0.5f);
            handleRT.anchorMax = new Vector2(0f, 0.5f);
            handleRT.pivot = new Vector2(0.5f, 0.5f);
            handleRT.anchoredPosition = Vector2.zero;
            handleRT.sizeDelta = new Vector2(26f, 26f);

            Image handleImg = handleGO.GetComponent<Image>();
            handleImg.sprite = handleSprite;
            handleImg.type = Image.Type.Simple;
            handleImg.color = new Color(1f, 0.96f, 0.84f, 1f);
            handleImg.raycastTarget = true;

            Outline handleOutline = handleGO.GetComponent<Outline>();
            handleOutline.effectColor = new Color(0.55f, 0.36f, 0.10f, 0.95f);
            handleOutline.effectDistance = new Vector2(1.5f, -1.5f);

            volumeSlider = sliderGO.GetComponent<Slider>();
            volumeSlider.fillRect = fillRT;
            volumeSlider.handleRect = handleRT;
            volumeSlider.targetGraphic = handleImg;
            volumeSlider.direction = Slider.Direction.LeftToRight;
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.wholeNumbers = false;
            volumeSlider.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = volumeSlider.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.98f, 0.85f, 1f);
            cb.pressedColor = new Color(0.95f, 0.78f, 0.32f, 1f);
            cb.selectedColor = Color.white;
            cb.colorMultiplier = 1f;
            volumeSlider.colors = cb;
        }

        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(OnVolumeSliderChanged);
            volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);

            EventTrigger trigger = volumeSlider.GetComponent<EventTrigger>();
            if (trigger == null) trigger = volumeSlider.gameObject.AddComponent<EventTrigger>();
            if (trigger.triggers == null) trigger.triggers = new List<EventTrigger.Entry>();
            trigger.triggers.Clear();
            EventTrigger.Entry upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => OnVolumeSliderPointerUp());
            trigger.triggers.Add(upEntry);

            float currentVolume = GetCurrentVolumeNormalized();
            volumeSlider.SetValueWithoutNotify(currentVolume);
            UpdateSoundLabel(currentVolume);
        }
    }

    private static Sprite GetSliderTrackSprite()
    {
        if (_sliderTrackSprite != null) return _sliderTrackSprite;

        const int w = 32;
        const int h = 16;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float radius = (h - 1) * 0.5f;
        float cy = radius;
        float minCx = radius;
        float maxCx = (w - 1) - radius;

        Color32[] pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Clamp(x, minCx, maxCx);
                float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                float a = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        _sliderTrackSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, w, h),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(8f, 0f, 8f, 0f)
        );
        return _sliderTrackSprite;
    }

    private static Sprite GetSliderHandleSprite()
    {
        if (_sliderHandleSprite != null) return _sliderHandleSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float center = (size - 1) * 0.5f;
        float radius = center - 1f;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                float a = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        _sliderHandleSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _sliderHandleSprite;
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
