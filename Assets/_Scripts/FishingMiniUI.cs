using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight timing-bar fishing minigame UI.
/// Press Space or Left Click when the moving marker is inside the green target zone.
/// </summary>
public class FishingMiniUI : MonoBehaviour
{
    private static FishingMiniUI _instance;
    private static bool isQuitting;

    public static bool IsActive => _instance != null && _instance.panelRoot != null && _instance.panelRoot.activeSelf;

    private GameObject panelRoot;
    private RectTransform markerRect;
    private RectTransform targetZoneRect;
    private TextMeshProUGUI hintText;

    private Action<bool> onCompleteCallback;
    private float markerPos01 = 0f;
    private float markerDir = 1f;
    private float markerSpeed = 1.35f;
    private float zoneMin01 = 0.35f;
    private float zoneMax01 = 0.65f;
    private float trackWidth = 360f;
    private float inputGraceTimer = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        isQuitting = false;
    }

    public static FishingMiniUI EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindFirstObjectByType<FishingMiniUI>();
        if (_instance == null && !isQuitting && Application.isPlaying)
        {
            GameObject go = new GameObject("FishingMiniUI");
            _instance = go.AddComponent<FishingMiniUI>();
        }
        return _instance;
    }

    private void OnApplicationQuit() => isQuitting = true;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUI();
        panelRoot.SetActive(false);
    }

    public void StartMinigame(int rodTier, Action<bool> onComplete)
    {
        onCompleteCallback = onComplete;
        float zoneWidth = Mathf.Clamp(0.24f + (rodTier - 1) * 0.05f, 0.20f, 0.42f);
        float center = UnityEngine.Random.Range(0.25f, 0.75f);
        zoneMin01 = Mathf.Clamp01(center - zoneWidth * 0.5f);
        zoneMax01 = Mathf.Clamp01(center + zoneWidth * 0.5f);

        markerPos01 = 0f;
        markerDir = 1f;
        markerSpeed = 1.35f;
        inputGraceTimer = 0.15f;

        if (targetZoneRect != null)
        {
            float left = (zoneMin01 - 0.5f) * trackWidth;
            float right = (zoneMax01 - 0.5f) * trackWidth;
            targetZoneRect.anchoredPosition = new Vector2((left + right) * 0.5f, 0f);
            targetZoneRect.sizeDelta = new Vector2(Mathf.Max(20f, right - left), 24f);
        }

        panelRoot.SetActive(true);
    }

    private void Update()
    {
        if (panelRoot == null || !panelRoot.activeSelf) return;

        if (inputGraceTimer > 0f)
        {
            inputGraceTimer -= Time.unscaledDeltaTime;
        }

        markerPos01 += markerDir * markerSpeed * Time.unscaledDeltaTime;
        if (markerPos01 >= 1f)
        {
            markerPos01 = 1f;
            markerDir = -1f;
        }
        else if (markerPos01 <= 0f)
        {
            markerPos01 = 0f;
            markerDir = 1f;
        }

        if (markerRect != null)
        {
            markerRect.anchoredPosition = new Vector2((markerPos01 - 0.5f) * trackWidth, 0f);
        }

        if (inputGraceTimer <= 0f && (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)))
        {
            bool success = markerPos01 >= zoneMin01 && markerPos01 <= zoneMax01;
            Finish(success);
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            Finish(false);
        }
    }

    private void Finish(bool success)
    {
        panelRoot.SetActive(false);
        var cb = onCompleteCallback;
        onCompleteCallback = null;
        cb?.Invoke(success);
    }

    private void BuildUI()
    {
        GameObject canvasGO = new GameObject("FishingMiniCanvas");
        canvasGO.transform.SetParent(transform, false);
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        panelRoot = new GameObject("FishingPanel");
        panelRoot.transform.SetParent(canvasGO.transform, false);
        RectTransform panelRect = panelRoot.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.25f);
        panelRect.anchorMax = new Vector2(0.5f, 0.25f);
        panelRect.sizeDelta = new Vector2(420f, 100f);

        Image bg = panelRoot.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.11f, 0.16f, 0.92f);

        // Hint text
        GameObject hintGO = new GameObject("HintText");
        hintGO.transform.SetParent(panelRoot.transform, false);
        RectTransform hintRect = hintGO.AddComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0f, 1f);
        hintRect.anchorMax = new Vector2(1f, 1f);
        hintRect.pivot = new Vector2(0.5f, 1f);
        hintRect.anchoredPosition = new Vector2(0f, -10f);
        hintRect.sizeDelta = new Vector2(-20f, 28f);

        hintText = hintGO.AddComponent<TextMeshProUGUI>();
        hintText.fontSize = 18f;
        hintText.fontStyle = FontStyles.Bold;
        hintText.color = Color.white;
        hintText.alignment = TextAlignmentOptions.Center;
        hintText.text = "Bấm [Space] hoặc [Chuột trái] đúng vùng xanh!";

        // Track
        GameObject trackGO = new GameObject("Track");
        trackGO.transform.SetParent(panelRoot.transform, false);
        RectTransform trackRect = trackGO.AddComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0.5f, 0f);
        trackRect.anchorMax = new Vector2(0.5f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 24f);
        trackRect.sizeDelta = new Vector2(trackWidth, 24f);

        Image trackImg = trackGO.AddComponent<Image>();
        trackImg.color = new Color(0.22f, 0.24f, 0.28f, 1f);

        // Target green zone
        GameObject zoneGO = new GameObject("TargetZone");
        zoneGO.transform.SetParent(trackGO.transform, false);
        targetZoneRect = zoneGO.AddComponent<RectTransform>();
        targetZoneRect.anchorMin = new Vector2(0.5f, 0.5f);
        targetZoneRect.anchorMax = new Vector2(0.5f, 0.5f);
        targetZoneRect.sizeDelta = new Vector2(90f, 24f);

        Image zoneImg = zoneGO.AddComponent<Image>();
        zoneImg.color = new Color(0.22f, 0.85f, 0.45f, 0.9f);

        // Moving marker
        GameObject markerGO = new GameObject("Marker");
        markerGO.transform.SetParent(trackGO.transform, false);
        markerRect = markerGO.AddComponent<RectTransform>();
        markerRect.anchorMin = new Vector2(0.5f, 0.5f);
        markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.sizeDelta = new Vector2(10f, 32f);

        Image markerImg = markerGO.AddComponent<Image>();
        markerImg.color = new Color(1f, 0.88f, 0.25f, 1f);
    }
}
