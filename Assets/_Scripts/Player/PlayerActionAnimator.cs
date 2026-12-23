using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays Kenmi Player_Actions and Player_Fishing animations directly on the Player's SpriteRenderer
/// for Hoe, WateringCan, Axe, Pickaxe, Fishing, and Planting/Harvesting without altering Player.controller.
/// </summary>
public class PlayerActionAnimator : MonoBehaviour
{
    private const string ActionsSheetPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Player/Player_Actions.png";
    private const string FishingSheetPath = "Assets/Kenmi/Cute Fantasy RPG - 16x16 top down pixel art asset pack/Sprites/Player/Player_Fishing.png";

    private static PlayerActionAnimator _instance;
    private static Sprite[] _actionSprites;
    private static Sprite[] _fishingSprites;

    private Animator anim;
    private SpriteRenderer sr;
    private Coroutine activeRoutine;
    private bool isFishingLoopActive;
    private float actionCooldownRemaining;
    private float movementLockRemaining;

    public static bool IsPlayingAction => _instance != null && _instance.activeRoutine != null;
    public static bool IsActionOnCooldown => _instance != null && _instance.actionCooldownRemaining > 0f;
    public static bool IsBlockingMovement => _instance != null && _instance.movementLockRemaining > 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _actionSprites = null;
        _fishingSprites = null;
    }

    public static PlayerActionAnimator EnsureOnPlayer()
    {
        if (_instance != null) return _instance;

        GameObject playerObj = PlayerMovement.Instance != null
            ? PlayerMovement.Instance.gameObject
            : (PlayerStats.Instance != null ? PlayerStats.Instance.gameObject : GameObject.FindGameObjectWithTag("Player"));

        if (playerObj == null) return null;

        _instance = playerObj.GetComponent<PlayerActionAnimator>();
        if (_instance == null)
        {
            _instance = playerObj.AddComponent<PlayerActionAnimator>();
        }
        return _instance;
    }

    private void Awake()
    {
        _instance = this;
        anim = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        sr = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();
        EnsureSpritesLoaded();
    }

    private void Update()
    {
        if (actionCooldownRemaining > 0f)
        {
            actionCooldownRemaining -= Time.deltaTime;
        }
        if (movementLockRemaining > 0f)
        {
            movementLockRemaining -= Time.deltaTime;
        }
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        RestoreAnimator();
    }

    public static void PlayToolAction(ItemData.ToolType toolType, Vector3 targetWorldPos)
    {
        PlayerActionAnimator inst = EnsureOnPlayer();
        if (inst == null) return;
        inst.PlayToolSequence(toolType, targetWorldPos);
    }

    public static void PlayRefillWaterAction(Vector3 targetWorldPos)
    {
        PlayerActionAnimator inst = EnsureOnPlayer();
        if (inst == null) return;
        inst.PlayRefillWaterSequence(targetWorldPos);
    }

    public static void PlayInteractPulse(Vector3 targetWorldPos)
    {
        PlayerActionAnimator inst = EnsureOnPlayer();
        if (inst == null) return;
        inst.StartInteractPulse(targetWorldPos);
    }

    public static void StartFishing(Vector3 targetWorldPos)
    {
        PlayerActionAnimator inst = EnsureOnPlayer();
        if (inst == null) return;
        inst.BeginFishing(targetWorldPos);
    }

    public static void StopFishing(bool caught, Vector3 targetWorldPos)
    {
        if (_instance == null) return;
        _instance.EndFishing(caught, targetWorldPos);
    }

    private void PlayToolSequence(ItemData.ToolType toolType, Vector3 targetWorldPos)
    {
        EnsureSpritesLoaded();
        if (_actionSprites == null || _actionSprites.Length < 72 || sr == null) return;

        int dir = ResolveFacing(targetWorldPos, out bool flipX);
        int startIdx = GetActionStartIndex(toolType, dir);
        if (startIdx < 0) return;

        StopActiveRoutine();
        actionCooldownRemaining = 0.54f;
        movementLockRemaining = 0.36f;
        activeRoutine = StartCoroutine(PlayFramesRoutine(_actionSprites, startIdx, 6, 0.085f, flipX));
    }

    private void PlayRefillWaterSequence(Vector3 targetWorldPos)
    {
        EnsureSpritesLoaded();
        if (_actionSprites == null || _actionSprites.Length < 72 || sr == null) return;

        int dir = ResolveFacing(targetWorldPos, out bool flipX);
        int startIdx = GetActionStartIndex(ItemData.ToolType.WateringCan, dir);
        if (startIdx < 0) return;

        // Scoop sequence: hold upright (0) -> dip into water (1, hold) -> lift back up (0), avoiding pouring-out frames (2..5)
        int[] scoopSequence =
        {
            startIdx + 0,
            startIdx + 1,
            startIdx + 1,
            startIdx + 1,
            startIdx + 0
        };

        StopActiveRoutine();
        actionCooldownRemaining = 0.48f;
        movementLockRemaining = 0.32f;
        activeRoutine = StartCoroutine(PlayIndexedSequenceRoutine(_actionSprites, scoopSequence, 0.09f, flipX));
    }

    private void StartInteractPulse(Vector3 targetWorldPos)
    {
        if (sr == null) return;
        ResolveFacing(targetWorldPos, out bool flipX);
        sr.flipX = flipX;
        StopActiveRoutine();
        actionCooldownRemaining = 0.26f;
        movementLockRemaining = 0.14f;
        activeRoutine = StartCoroutine(PlaySquashPulseRoutine());
    }

    private void BeginFishing(Vector3 targetWorldPos)
    {
        EnsureSpritesLoaded();
        if (_fishingSprites == null || _fishingSprites.Length < 21 || sr == null) return;

        bool flipX = ResolveFishingFlip(targetWorldPos);
        StopActiveRoutine();
        actionCooldownRemaining = 0.50f;
        isFishingLoopActive = true;
        activeRoutine = StartCoroutine(FishingLoopRoutine(flipX));
    }

    private void EndFishing(bool caught, Vector3 targetWorldPos)
    {
        isFishingLoopActive = false;
        if (_fishingSprites == null || _fishingSprites.Length < 21 || sr == null)
        {
            StopActiveRoutine();
            return;
        }

        bool flipX = ResolveFishingFlip(targetWorldPos);
        StopActiveRoutine();
        if (caught)
        {
            actionCooldownRemaining = 0.62f;
            movementLockRemaining = 0.45f;
            activeRoutine = StartCoroutine(PlayFramesRoutine(_fishingSprites, 13, 8, 0.075f, flipX));
        }
    }

    private bool ResolveFishingFlip(Vector3 targetWorldPos)
    {
        Vector2 delta = (Vector2)targetWorldPos - (Vector2)transform.position;
        if (Mathf.Abs(delta.x) >= 0.15f)
        {
            bool flip = delta.x < 0f;
            UpdateAnimatorFacing(flip ? -1f : 1f, 0f);
            return flip;
        }
        return sr != null && sr.flipX;
    }

    private IEnumerator PlayFramesRoutine(Sprite[] sheet, int startIdx, int count, float frameTime, bool flipX)
    {
        if (anim != null) anim.enabled = false;
        sr.flipX = flipX;

        for (int i = 0; i < count; i++)
        {
            int idx = startIdx + i;
            if (idx >= 0 && idx < sheet.Length && sheet[idx] != null)
            {
                sr.sprite = sheet[idx];
            }
            yield return new WaitForSeconds(frameTime);
        }

        RestoreAnimator();
        activeRoutine = null;
    }

    private IEnumerator PlayIndexedSequenceRoutine(Sprite[] sheet, int[] indices, float frameTime, bool flipX)
    {
        if (anim != null) anim.enabled = false;
        sr.flipX = flipX;

        for (int i = 0; i < indices.Length; i++)
        {
            int idx = indices[i];
            if (idx >= 0 && idx < sheet.Length && sheet[idx] != null)
            {
                sr.sprite = sheet[idx];
            }
            yield return new WaitForSeconds(frameTime);
        }

        RestoreAnimator();
        activeRoutine = null;
    }

    private IEnumerator PlaySquashPulseRoutine()
    {
        Transform t = sr.transform;
        Vector3 baseScale = Vector3.one;
        t.localScale = new Vector3(1.12f, 0.88f, 1f);
        yield return new WaitForSeconds(0.18f);
        t.localScale = baseScale;
        activeRoutine = null;
    }

    private IEnumerator FishingLoopRoutine(bool flipX)
    {
        if (anim != null) anim.enabled = false;
        sr.flipX = flipX;

        // Cast out (frames 0..8)
        for (int i = 0; i <= 8; i++)
        {
            if (!isFishingLoopActive) break;
            if (i < _fishingSprites.Length && _fishingSprites[i] != null)
            {
                sr.sprite = _fishingSprites[i];
            }
            yield return new WaitForSeconds(0.075f);
        }

        // Bobber waiting loop (frames 9..12)
        int idleFrame = 9;
        while (isFishingLoopActive && FishingMiniUI.IsActive)
        {
            if (idleFrame < _fishingSprites.Length && _fishingSprites[idleFrame] != null)
            {
                sr.sprite = _fishingSprites[idleFrame];
            }
            idleFrame++;
            if (idleFrame > 12) idleFrame = 9;
            yield return new WaitForSeconds(0.22f);
        }

        RestoreAnimator();
        activeRoutine = null;
    }

    private void StopActiveRoutine()
    {
        isFishingLoopActive = false;
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        if (sr != null) sr.transform.localScale = Vector3.one;
        RestoreAnimator();
    }

    private void RestoreAnimator()
    {
        if (anim != null && !anim.enabled)
        {
            anim.enabled = true;
        }
    }

    // Returns 0 = Right/Left, 1 = Down, 2 = Up
    private int ResolveFacing(Vector3 targetWorldPos, out bool flipX)
    {
        Vector2 delta = (Vector2)targetWorldPos - (Vector2)transform.position;

        // If target is essentially under the player's feet, keep current facing direction
        if (delta.sqrMagnitude < 0.04f && anim != null)
        {
            float lastX = anim.GetFloat("LastHorizontal");
            float lastY = anim.GetFloat("LastVertical");
            if (Mathf.Abs(lastY) > Mathf.Abs(lastX))
            {
                flipX = false;
                return lastY >= 0f ? 2 : 1;
            }
            if (Mathf.Abs(lastX) > 0.01f)
            {
                flipX = lastX < 0f;
                return 0;
            }
            flipX = sr != null && sr.flipX;
            return 0;
        }

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            flipX = delta.x < 0f;
            UpdateAnimatorFacing(delta.x >= 0f ? 1f : -1f, 0f);
            return 0;
        }

        flipX = false;
        if (delta.y >= 0f)
        {
            UpdateAnimatorFacing(0f, 1f);
            return 2; // Up
        }
        UpdateAnimatorFacing(0f, -1f);
        return 1; // Down
    }

    private void UpdateAnimatorFacing(float x, float y)
    {
        if (anim == null) return;
        anim.SetFloat("LastHorizontal", x);
        anim.SetFloat("LastVertical", y);
    }

    private static int GetActionStartIndex(ItemData.ToolType toolType, int dir)
    {
        // Player_Actions.png: 6 cols x 12 rows (72 frames)
        // Pickaxe: 0=Right, 6=Down, 12=Up
        // Axe:     18=Right, 24=Down, 30=Up
        // Hoe:     36=Right, 42=Down, 48=Up
        // Water:   54=Down, 60=Up, 66=Right
        return toolType switch
        {
            ItemData.ToolType.Pickaxe => dir switch { 0 => 0, 1 => 6, _ => 12 },
            ItemData.ToolType.Axe => dir switch { 0 => 18, 1 => 24, _ => 30 },
            ItemData.ToolType.Hoe => dir switch { 0 => 36, 1 => 42, _ => 48 },
            ItemData.ToolType.WateringCan => dir switch { 1 => 54, 2 => 60, _ => 66 },
            _ => -1
        };
    }

    private static void EnsureSpritesLoaded()
    {
        if (_actionSprites == null || _actionSprites.Length < 72)
        {
            if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.playerActionSprites != null && RuntimeAssetRegistry.Instance.playerActionSprites.Length >= 72)
            {
                _actionSprites = SortByNumericSuffix(RuntimeAssetRegistry.Instance.playerActionSprites, "Player_Actions_", 72);
            }
#if UNITY_EDITOR
            if (_actionSprites == null)
            {
                _actionSprites = LoadOrderedFromPath(ActionsSheetPath, "Player_Actions_", 72);
            }
#endif
        }

        if (_fishingSprites == null || _fishingSprites.Length < 21)
        {
            if (RuntimeAssetRegistry.Instance != null && RuntimeAssetRegistry.Instance.playerFishingSprites != null && RuntimeAssetRegistry.Instance.playerFishingSprites.Length >= 21)
            {
                _fishingSprites = SortByNumericSuffix(RuntimeAssetRegistry.Instance.playerFishingSprites, "Player_Fishing_", 53);
            }
#if UNITY_EDITOR
            if (_fishingSprites == null)
            {
                _fishingSprites = LoadOrderedFromPath(FishingSheetPath, "Player_Fishing_", 53);
            }
#endif
        }
    }

    private static Sprite[] SortByNumericSuffix(Sprite[] source, string prefix, int minCount)
    {
        if (source == null || source.Length == 0) return null;
        int maxIdx = minCount - 1;
        List<Sprite> valid = new List<Sprite>(source.Length);
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] != null && source[i].name.StartsWith(prefix) &&
                int.TryParse(source[i].name.Substring(prefix.Length), out int idx))
            {
                if (idx > maxIdx) maxIdx = idx;
                valid.Add(source[i]);
            }
        }
        if (valid.Count == 0) return null;

        Sprite[] ordered = new Sprite[maxIdx + 1];
        for (int i = 0; i < valid.Count; i++)
        {
            if (int.TryParse(valid[i].name.Substring(prefix.Length), out int idx) && idx >= 0 && idx < ordered.Length)
            {
                ordered[idx] = valid[i];
            }
        }
        return ordered;
    }

#if UNITY_EDITOR
    private static Sprite[] LoadOrderedFromPath(string path, string prefix, int minCount)
    {
        Object[] all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
        if (all == null || all.Length == 0) return null;
        List<Sprite> list = new List<Sprite>(all.Length);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is Sprite sp) list.Add(sp);
        }
        return SortByNumericSuffix(list.ToArray(), prefix, minCount);
    }
#endif
}
