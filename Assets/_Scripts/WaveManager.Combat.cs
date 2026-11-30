using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class WaveManager
{
    #region Combat & Ambush Spawning
    public void TriggerAmbush()
    {
        if (CombatUI.Instance != null)
        {
            CombatUI.Instance.LogMessage("CẢNH BÁO: Bị phục kích! Quái vật ra đòn trước!");
        }

        SpawnEnemies(CurrentWave, isAmbush: true);
    }

    private WaveData GetFallbackCombatWave()
    {
        WaveData nearest = FindNearestValidCombatWave(runtimeWaves, currentWaveIndex);
        if (nearest != null) return nearest;

        if (floorGenerator != null && floorGenerator.combatWavePool != null && floorGenerator.combatWavePool.Length > 0)
        {
            return floorGenerator.combatWavePool[Random.Range(0, floorGenerator.combatWavePool.Length)];
        }

        FloorData floor = GetActiveFloor();
        if (floor != null)
        {
            return FindNearestValidCombatWave(floor.waves, currentWaveIndex);
        }

        return null;
    }

    private WaveData FindNearestValidCombatWave(WaveData[] waves, int referenceIndex)
    {
        if (waves == null || waves.Length == 0) return null;

        int clampedRef = Mathf.Clamp(referenceIndex, 0, waves.Length - 1);
        WaveData bestCombat = null;
        int bestDist = int.MaxValue;
        WaveData fallbackBoss = null;

        for (int i = 0; i < waves.Length; i++)
        {
            WaveData w = waves[i];
            if (w == null) continue;

            if (w.waveType == WaveData.WaveType.Combat)
            {
                GameObject[] pool = w.GetEnemiesToSpawn();
                if (pool != null && pool.Length > 0)
                {
                    int dist = Mathf.Abs(i - clampedRef);
                    // Prefer combat waves at or before the current camp stage on ties
                    if (dist < bestDist || (dist == bestDist && i <= clampedRef))
                    {
                        bestDist = dist;
                        bestCombat = w;
                    }
                }
            }
            else if (w.waveType == WaveData.WaveType.Boss && fallbackBoss == null)
            {
                GameObject[] pool = w.GetEnemiesToSpawn();
                if (pool != null && pool.Length > 0)
                {
                    fallbackBoss = w;
                }
            }
        }

        return bestCombat != null ? bestCombat : fallbackBoss;
    }

    public void SpawnEnemies(WaveData wave, bool isAmbush = false)
    {
        GameObject[] enemiesToSpawn = wave != null ? wave.GetEnemiesToSpawn() : null;

        if (enemiesToSpawn == null || enemiesToSpawn.Length == 0)
        {
            WaveData fallbackWave = GetFallbackCombatWave();
            if (fallbackWave != null)
            {
                enemiesToSpawn = fallbackWave.GetEnemiesToSpawn();
            }
        }

        if (enemiesToSpawn == null || enemiesToSpawn.Length == 0)
        {
            Debug.LogWarning("[WaveManager] Wave has no enemy to spawn! Continuing to next stage to avoid softlock.");
            Continue();
            return;
        }

        if (enemySpawnPoint == null && combatPositions != null && combatPositions.Length > 0)
        {
            enemySpawnPoint = combatPositions[0];
        }

        if (enemySpawnPoint == null || combatPositions == null || combatPositions.Length == 0)
        {
            Debug.LogError("[WaveManager] Enemy Spawn Point or Combat Positions missing! Continuing to next stage to avoid softlock.");
            Continue();
            return;
        }

        // Clean up any lingering enemy objects from a previous wave before spawning new ones
        if (combatManager != null && combatManager.enemies != null)
        {
            for (int i = 0; i < combatManager.enemies.Length; i++)
            {
                if (combatManager.enemies[i] != null && combatManager.enemies[i].gameObject != null)
                {
                    Destroy(combatManager.enemies[i].gameObject);
                }
            }
        }

        int enemyCount = Mathf.Min(enemiesToSpawn.Length, combatPositions.Length);
        _cachedValidEnemies.Clear();

        for (int i = 0; i < enemyCount; i++)
        {
            if (enemiesToSpawn[i] == null || combatPositions[i] == null)
                continue;

            EnemyStats prefabStats = enemiesToSpawn[i].GetComponent<EnemyStats>();
            float yOff = prefabStats != null ? prefabStats.GetSpawnYOffset() : 0f;

            Vector3 finalPos = combatPositions[i].position + new Vector3(0f, yOff, 0f);
            Vector3 startPos = finalPos + new Vector3(5.5f, 0f, 0f);

            GameObject enemyObject = Instantiate(enemiesToSpawn[i], startPos, Quaternion.identity);
            EnemyStats stats = enemyObject.GetComponent<EnemyStats>();
            if (stats == null)
            {
                Debug.LogWarning($"Enemy prefab does not contain EnemyStats: {enemiesToSpawn[i].name}");
                Destroy(enemyObject);
                continue;
            }

            EnemyCombatVisual visual = enemyObject.GetComponent<EnemyCombatVisual>();
            if (visual == null) visual = enemyObject.AddComponent<EnemyCombatVisual>();
            visual.SetOriginalPosition(finalPos, updateTransform: false);

            stats.CombatVisual = visual;
            stats.targetSelector = targetSelector;
            _cachedValidEnemies.Add(stats);

            // Layer sorting: Frontline enemies (lower index i) cleanly render over backline enemies
            SpriteRenderer[] srs = enemyObject.GetComponentsInChildren<SpriteRenderer>(true);
            int baseOrder = Mathf.Max(1, 5 - i);
            for (int r = 0; r < srs.Length; r++)
            {
                if (srs[r] != null) srs[r].sortingOrder = baseOrder;
            }

            StartCoroutine(AnimateEnemySlideIn(enemyObject, startPos, finalPos, 0.65f));
        }

        EnemyStats[] enemyArray = _cachedValidEnemies.ToArray();
        if (enemyArray.Length == 0)
        {
            Debug.LogWarning("[WaveManager] No valid enemies spawned for combat wave! Continuing to next stage to avoid softlock.");
            Continue();
            return;
        }

        combatManager.SetEnemies(enemyArray);

        if (healthBarManager != null)
        {
            healthBarManager.SetEnemies(enemyArray);
            healthBarManager.CreateHealthBars();
        }

        if (targetSelector != null)
        {
            targetSelector.AutoSelectTarget(enemyArray);
        }

        combatManager.StartCombat(isAmbush);
    }
    #endregion

    #region Enemy Visual Animations
    private static readonly int AnimHorizontalHash = Animator.StringToHash("Horizontal");
    private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");

    private static bool HasAnimatorParam(Animator animator, int paramHash)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        int count = animator.parameterCount;
        for (int i = 0; i < count; i++)
        {
            if (animator.GetParameter(i).nameHash == paramHash) return true;
        }
        return false;
    }

    private IEnumerator AnimateEnemySlideIn(GameObject enemyObj, Vector3 fromPos, Vector3 toPos, float duration)
    {
        if (enemyObj == null) yield break;

        Animator enemyAnim = enemyObj.GetComponent<Animator>();
        if (enemyAnim != null && enemyAnim.isActiveAndEnabled)
        {
            if (HasAnimatorParam(enemyAnim, AnimHorizontalHash)) enemyAnim.SetFloat(AnimHorizontalHash, -1f);
            if (HasAnimatorParam(enemyAnim, AnimSpeedHash)) enemyAnim.SetFloat(AnimSpeedHash, 1f);
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (enemyObj == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = 1f - Mathf.Pow(1f - t, 3f);
            enemyObj.transform.position = Vector3.Lerp(fromPos, toPos, smoothT);
            yield return null;
        }

        if (enemyObj != null)
        {
            EnemyCombatVisual visual = enemyObj.GetComponent<EnemyCombatVisual>();
            if (visual == null) visual = enemyObj.AddComponent<EnemyCombatVisual>();
            visual.SetOriginalPosition(toPos, updateTransform: !visual.IsVisualActionActive);

            if (enemyAnim != null && enemyAnim.isActiveAndEnabled)
            {
                if (HasAnimatorParam(enemyAnim, AnimHorizontalHash)) enemyAnim.SetFloat(AnimHorizontalHash, 0f);
                if (HasAnimatorParam(enemyAnim, AnimSpeedHash)) enemyAnim.SetFloat(AnimSpeedHash, 0f);
            }
        }
    }
    #endregion

    #region Progress & Helpers
    private void UpdateProgressBar()
    {
        if (CombatUI.Instance != null)
        {
            CombatUI.Instance.UpdateStageProgress();
        }
    }

    public int GetCurrentWaveIndex()
    {
        return currentWaveIndex;
    }

    public int currentStageIndex => currentWaveIndex;

    public int GetTotalStages()
    {
        if (runtimeWaves != null && runtimeWaves.Length > 0)
            return runtimeWaves.Length;

        FloorData floor = GetActiveFloor();
        if (floor != null && floor.waves != null)
            return floor.waves.Length;

        return 0;
    }

    public int TotalStagesCount => GetTotalStages();

    public int CurrentFloorNumber => GetActiveFloor() != null ? GetActiveFloor().floorNumber : (ProgressionManager.Instance != null ? ProgressionManager.Instance.currentFloor : 1);
    #endregion
}
