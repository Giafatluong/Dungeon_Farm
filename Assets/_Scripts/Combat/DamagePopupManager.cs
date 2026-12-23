using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DamagePopupManager : MonoBehaviour
{
    public static DamagePopupManager Instance { get; private set; }

    private sealed class PooledPopup
    {
        public GameObject gameObject;
        public Transform transform;
        public TMP_Text tmp;
        public Vector3 baseScale;
        public float baseFontSize;
        public Color baseColor;
        public GameObject sourcePrefab;
    }

    private static readonly Dictionary<GameObject, Stack<PooledPopup>> _popupPools = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        _popupPools.Clear();
    }

    [Header("Prefabs (Configured in Unity Editor)")]
    [Tooltip("Prefab for normal monster or player damage numbers")]
    public GameObject normalDamagePrefab;

    [Tooltip("Prefab for critical / heavy damage numbers")]
    public GameObject critDamagePrefab;

    [Tooltip("Prefab for healing numbers")]
    public GameObject healPrefab;

    [Tooltip("Prefab for status notification text (Miss, Buff, Shield...)")]
    public GameObject statusTextPrefab;

    public static DamagePopupManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        DamagePopupManager found = FindFirstObjectByType<DamagePopupManager>(FindObjectsInactive.Include);
        if (found != null)
        {
            Instance = found;
            Instance.ResolveMissingPrefabs();
            return Instance;
        }

        if (Application.isPlaying)
        {
            GameObject go = new GameObject("DamagePopupManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<DamagePopupManager>();
            Instance.ResolveMissingPrefabs();
        }
        return Instance;
    }

    private void ResolveMissingPrefabs()
    {
        if (RuntimeAssetRegistry.Instance != null)
        {
            if (normalDamagePrefab == null) normalDamagePrefab = RuntimeAssetRegistry.Instance.damageNormalPrefab;
            if (critDamagePrefab == null) critDamagePrefab = RuntimeAssetRegistry.Instance.damageCritPrefab;
            if (healPrefab == null) healPrefab = RuntimeAssetRegistry.Instance.damageHealPrefab;
            if (statusTextPrefab == null) statusTextPrefab = RuntimeAssetRegistry.Instance.damageTextPrefab;
        }
#if UNITY_EDITOR
        if (normalDamagePrefab == null) normalDamagePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/normalDame.prefab");
        if (critDamagePrefab == null) critDamagePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/heavyDamege.prefab");
        if (healPrefab == null) healPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/heal.prefab");
        if (statusTextPrefab == null) statusTextPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Assets/_Prefabs/Damage/text.prefab");
#endif
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveMissingPrefabs();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            _popupPools.Clear();
        }
    }

    /// <summary>
    /// Displays damage popup (automatically chooses Normal or Crit prefab).
    /// </summary>
    public static void ShowDamage(Vector3 worldPos, int amount, bool isPlayer = false, bool isCrit = false, float damagePercent = 0f, bool isLethal = false)
    {
        if (amount <= 0)
        {
            ShowText(worldPos, "CHẶN ĐÒN", Color.gray);
            return;
        }

        EnsureInstance();

        // Synchronize color and scale according to damage tier
        Color dmgColor;
        float popupSize;

        if (isPlayer)
        {
            dmgColor = new Color(1f, 0.35f, 0.35f);
            popupSize = 4.2f;
        }
        else if (isCrit || isLethal || amount >= 30)
        {
            // Tier 3: Fiery red crit / massive damage
            dmgColor = new Color(1f, 0.25f, 0.18f);
            popupSize = 5.6f;
        }
        else if (amount >= 15)
        {
            // Tier 2: Golden amber heavy damage
            dmgColor = new Color(1f, 0.78f, 0.18f);
            popupSize = 4.8f;
        }
        else
        {
            // Tier 1: Silver bright basic damage
            dmgColor = Color.white;
            popupSize = 4.0f;
        }

        GameObject prefabToSpawn = (isCrit || isLethal || amount >= 30) && Instance != null && Instance.critDamagePrefab != null
            ? Instance.critDamagePrefab
            : (Instance != null ? Instance.normalDamagePrefab : null);

        SpawnPopup(prefabToSpawn, worldPos, $"-{amount}", dmgColor, popupSize);
    }

    /// <summary>
    /// Displays healing popup.
    /// </summary>
    public static void ShowHeal(Vector3 worldPos, int amount)
    {
        if (amount <= 0) return;
        EnsureInstance();

        GameObject prefabToSpawn = Instance != null ? Instance.healPrefab : null;
        SpawnPopup(prefabToSpawn, worldPos, $"+{amount}", new Color(0.3f, 1f, 0.4f), 4.5f);
    }

    /// <summary>
    /// Displays status text (Def, Shield, Miss, Buff...).
    /// </summary>
    public static void ShowText(Vector3 worldPos, string text, Color color = default, float size = 0f)
    {
        EnsureInstance();

        GameObject prefabToSpawn = Instance != null ? Instance.statusTextPrefab : null;
        SpawnPopup(prefabToSpawn, worldPos, text, color, size);
    }

    private static PooledPopup AcquirePopup(GameObject prefab, Vector3 spawnPos)
    {
        if (_popupPools.TryGetValue(prefab, out Stack<PooledPopup> pool))
        {
            while (pool.Count > 0)
            {
                PooledPopup candidate = pool.Pop();
                if (candidate != null && candidate.gameObject != null)
                {
                    candidate.transform.position = spawnPos;
                    candidate.transform.rotation = Quaternion.identity;
                    candidate.transform.localScale = candidate.baseScale;
                    candidate.gameObject.SetActive(true);
                    return candidate;
                }
            }
        }

        GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity);
        if (go == null) return null;

        TMP_Text tmp = go.GetComponentInChildren<TMP_Text>(true);
        return new PooledPopup
        {
            gameObject = go,
            transform = go.transform,
            tmp = tmp,
            baseScale = go.transform.localScale,
            baseFontSize = tmp != null ? tmp.fontSize : 4f,
            baseColor = tmp != null ? tmp.color : Color.white,
            sourcePrefab = prefab
        };
    }

    private static void ReleasePopup(PooledPopup item)
    {
        if (item == null || item.gameObject == null) return;

        if (item.sourcePrefab == null || Instance == null)
        {
            Destroy(item.gameObject);
            return;
        }

        item.transform.localScale = item.baseScale;
        item.gameObject.SetActive(false);

        if (!_popupPools.TryGetValue(item.sourcePrefab, out Stack<PooledPopup> pool))
        {
            pool = new Stack<PooledPopup>(16);
            _popupPools[item.sourcePrefab] = pool;
        }
        pool.Push(item);
    }

    private static void SpawnPopup(GameObject prefab, Vector3 worldPos, string content, Color customColor = default, float customSize = 0f)
    {
        // Add slight random offset to prevent multiple damage numbers from overlapping
        Vector3 spawnPos = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.1f, 0.15f), 0f);
        PooledPopup item = prefab != null ? AcquirePopup(prefab, spawnPos) : CreateFallbackPopup(spawnPos);
        if (item == null || item.gameObject == null) return;

        TMP_Text tmp = item.tmp;
        if (tmp != null)
        {
            tmp.text = content;
            tmp.color = customColor != default ? customColor : item.baseColor;
            tmp.fontSize = customSize > 0f ? customSize : item.baseFontSize;
        }

        // Animate bounce, float upward, and fade out
        if (Instance != null && Instance.isActiveAndEnabled)
        {
            Instance.StartCoroutine(AnimatePopupRoutine(item));
        }
        else
        {
            Destroy(item.gameObject, 0.8f);
        }
    }

    private static PooledPopup CreateFallbackPopup(Vector3 spawnPos)
    {
        GameObject go = new GameObject("FallbackDamagePopup");
        go.transform.position = spawnPos;
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 3.6f;
        tmp.sortingOrder = 55;
        tmp.fontStyle = FontStyles.Bold;
        return new PooledPopup
        {
            gameObject = go,
            transform = go.transform,
            tmp = tmp,
            baseScale = Vector3.one,
            baseFontSize = 3.6f,
            baseColor = Color.white,
            sourcePrefab = null
        };
    }

    private static System.Collections.IEnumerator AnimatePopupRoutine(PooledPopup item)
    {
        if (item == null || item.gameObject == null) yield break;

        Transform popupTransform = item.transform;
        Vector3 originalScale = item.baseScale;
        TMP_Text tmp = item.tmp;

        // Random bounce velocity (slight left/right variance + upward burst)
        float horizontalSpeed = Random.Range(-0.4f, 0.4f);
        float verticalSpeed = Random.Range(1.8f, 2.3f);
        Vector3 velocity = new Vector3(horizontalSpeed, verticalSpeed, 0f);

        Color startColor = tmp != null ? tmp.color : Color.white;

        const float duration = 0.75f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (item.gameObject == null) yield break;

            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // 1. Float upward & decelerate
            popupTransform.position += velocity * Time.deltaTime;
            velocity = Vector3.Lerp(velocity, Vector3.zero, Time.deltaTime * 3.5f);

            // 2. Punch Scale effect: pop quickly at start then settle back to normal
            if (t < 0.2f)
            {
                float punchT = t / 0.2f;
                float scaleMultiplier = Mathf.Lerp(0.5f, 1.35f, punchT);
                popupTransform.localScale = originalScale * scaleMultiplier;
            }
            else if (t < 0.35f)
            {
                float settleT = (t - 0.2f) / 0.15f;
                float scaleMultiplier = Mathf.Lerp(1.35f, 1.0f, settleT);
                popupTransform.localScale = originalScale * scaleMultiplier;
            }

            // 3. Fade out in second half of animation
            if (t > 0.45f && tmp != null)
            {
                float fadeT = (t - 0.45f) / (1f - 0.45f);
                Color c = startColor;
                c.a = Mathf.Lerp(1f, 0f, fadeT);
                tmp.color = c;
            }

            yield return null;
        }

        ReleasePopup(item);
    }
}
