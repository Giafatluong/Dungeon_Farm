using UnityEngine;
using System.Collections.Generic;

public class FloorGenerator : MonoBehaviour
{
    [Header("Generator Configuration")]
    public int totalStages = 8;
    public int minCombatCount = 3;
    public int maxConsecutiveReward = 1;
    public int maxConsecutiveCamp = 1;

    [Header("Score Balance (Combat=+1, Event=-1, Reward=-2, Camp=0)")]
    public int combatScore = 1;
    public int eventScore = -1;
    public int rewardScore = -2;
    public int campScore = 0;
    public int merchantScore = -1;

    public int minTargetScore = 0;
    public int maxTargetScore = 4;

    [Header("Wave Templates Pool")]
    public WaveData[] combatWavePool;
    public WaveData[] campWavePool;
    public WaveData[] eventWavePool;
    public WaveData[] rewardWavePool;
    public WaveData[] merchantWavePool;
    public WaveData bossWave;

    // Pre-allocated reusable lists to achieve 0 GC heap allocations during generation
    private readonly List<WaveData.WaveType> _cachedStageTypes = new List<WaveData.WaveType>(16);
    private readonly List<WaveData.WaveType> _cachedAllowedTypes = new List<WaveData.WaveType>(8);
    private readonly List<WaveData.WaveType> _cachedAllCandidates = new List<WaveData.WaveType>(8);
    private readonly List<WaveData.WaveType> _cachedValidCandidates = new List<WaveData.WaveType>(8);
    private static readonly List<WaveData.WaveType> _fallbackTypes = new List<WaveData.WaveType>
    {
        WaveData.WaveType.Combat,
        WaveData.WaveType.Combat,
        WaveData.WaveType.Camp,
        WaveData.WaveType.Combat,
        WaveData.WaveType.Boss
    };
    private readonly List<WaveData> runtimeInstantiatedWaves = new List<WaveData>();

    private void OnDestroy()
    {
        CleanupRuntimeWaves();
    }

    public void CleanupRuntimeWaves()
    {
        for (int i = 0; i < runtimeInstantiatedWaves.Count; i++)
        {
            if (runtimeInstantiatedWaves[i] != null)
            {
                Destroy(runtimeInstantiatedWaves[i]);
            }
        }
        runtimeInstantiatedWaves.Clear();
    }

    /// <summary>
    /// Returns the score delta for a given wave type according to GDD:
    /// Combat = +1, Event = -1, Reward = -2, Camp = 0, Merchant = -1.
    /// </summary>
    public int GetScoreForWaveType(WaveData.WaveType type)
    {
        switch (type)
        {
            case WaveData.WaveType.Combat: return combatScore;
            case WaveData.WaveType.Event: return eventScore;
            case WaveData.WaveType.Reward: return rewardScore;
            case WaveData.WaveType.Camp: return campScore;
            case WaveData.WaveType.Merchant: return merchantScore;
            default: return 0;
        }
    }

    /// <summary>
    /// When entering a Random Wave (1 single wave), this calculates the current floor score
    /// and dynamically selects a balanced wave type (Combat, Camp, Event, Reward) matching the score rules:
    /// - Total projected score within [minScore, maxScore]
    /// - Consecutive Reward <= maxConsecutiveReward (1)
    /// - Consecutive Camp <= maxConsecutiveCamp (1)
    /// </summary>
    public WaveData.WaveType DetermineRandomWaveType(
        int currentScore,
        WaveData.WaveType previousType,
        int minScore,
        int maxScore)
    {
        _cachedAllCandidates.Clear();
        _cachedAllCandidates.Add(WaveData.WaveType.Combat);
        _cachedAllCandidates.Add(WaveData.WaveType.Event);

        // Constraint: no consecutive Reward
        if (previousType != WaveData.WaveType.Reward)
        {
            _cachedAllCandidates.Add(WaveData.WaveType.Reward);
        }

        // Constraint: no consecutive Camp
        if (previousType != WaveData.WaveType.Camp)
        {
            _cachedAllCandidates.Add(WaveData.WaveType.Camp);
        }

        // Constraint: no consecutive Merchant, and Merchant must be active in town/dungeon schedule
        if (previousType != WaveData.WaveType.Merchant && MerchantEvent.IsMerchantActive())
        {
            _cachedAllCandidates.Add(WaveData.WaveType.Merchant);
        }

        // Filter candidates whose projected score falls within [minScore, maxScore]
        _cachedValidCandidates.Clear();
        for (int i = 0; i < _cachedAllCandidates.Count; i++)
        {
            WaveData.WaveType candidate = _cachedAllCandidates[i];
            int projected = currentScore + GetScoreForWaveType(candidate);
            if (projected >= minScore && projected <= maxScore)
            {
                _cachedValidCandidates.Add(candidate);
            }
        }

        if (_cachedValidCandidates.Count > 0)
        {
            WaveData.WaveType chosen = _cachedValidCandidates[Random.Range(0, _cachedValidCandidates.Count)];
            return chosen;
        }

        // If no candidate falls exactly within range, pick the candidate that gets closest to [minScore, maxScore]
        WaveData.WaveType bestType = _cachedAllCandidates[0];
        int bestDistance = int.MaxValue;
        for (int i = 0; i < _cachedAllCandidates.Count; i++)
        {
            WaveData.WaveType candidate = _cachedAllCandidates[i];
            int projected = currentScore + GetScoreForWaveType(candidate);
            int dist = 0;
            if (projected < minScore) dist = minScore - projected;
            else if (projected > maxScore) dist = projected - maxScore;

            if (dist < bestDistance)
            {
                bestDistance = dist;
                bestType = candidate;
            }
        }

        return bestType;
    }

    /// <summary>
    /// Generates a full procedurally balanced floor ending with a Boss stage.
    /// </summary>
    public WaveData[] GenerateFloor()
    {
        CleanupRuntimeWaves();
        int maxAttempts = 200;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            _cachedStageTypes.Clear();

            int currentScore = 0;
            int combatCount = 0;
            int consecutiveReward = 0;
            int consecutiveCamp = 0;
            int consecutiveMerchant = 0;
            int merchantCount = 0;
            bool valid = true;

            // Generate stages from 0 to totalStages - 2
            for (int i = 0; i < totalStages - 1; i++)
            {
                _cachedAllowedTypes.Clear();
                _cachedAllowedTypes.Add(WaveData.WaveType.Combat);
                _cachedAllowedTypes.Add(WaveData.WaveType.Event);

                if (consecutiveReward < maxConsecutiveReward)
                {
                    _cachedAllowedTypes.Add(WaveData.WaveType.Reward);
                }

                if (consecutiveCamp < maxConsecutiveCamp)
                {
                    _cachedAllowedTypes.Add(WaveData.WaveType.Camp);
                }

                if (consecutiveMerchant < 1 && merchantCount < 2 && MerchantEvent.IsMerchantActive())
                {
                    _cachedAllowedTypes.Add(WaveData.WaveType.Merchant);
                }

                WaveData.WaveType chosen = _cachedAllowedTypes[Random.Range(0, _cachedAllowedTypes.Count)];
                _cachedStageTypes.Add(chosen);

                if (chosen == WaveData.WaveType.Combat)
                {
                    combatCount++;
                    currentScore += combatScore;
                    consecutiveReward = 0;
                    consecutiveCamp = 0;
                    consecutiveMerchant = 0;
                }
                else if (chosen == WaveData.WaveType.Reward)
                {
                    currentScore += rewardScore;
                    consecutiveReward++;
                    consecutiveCamp = 0;
                    consecutiveMerchant = 0;
                }
                else if (chosen == WaveData.WaveType.Camp)
                {
                    currentScore += campScore;
                    consecutiveCamp++;
                    consecutiveReward = 0;
                    consecutiveMerchant = 0;
                }
                else if (chosen == WaveData.WaveType.Merchant)
                {
                    merchantCount++;
                    currentScore += merchantScore;
                    consecutiveMerchant++;
                    consecutiveReward = 0;
                    consecutiveCamp = 0;
                }
                else if (chosen == WaveData.WaveType.Event)
                {
                    currentScore += eventScore;
                    consecutiveReward = 0;
                    consecutiveCamp = 0;
                    consecutiveMerchant = 0;
                }
            }

            // The final stage is always the Boss stage
            _cachedStageTypes.Add(WaveData.WaveType.Boss);

            // Check constraints
            if (combatCount < minCombatCount) valid = false;
            if (currentScore < minTargetScore || currentScore > maxTargetScore) valid = false;

            if (valid)
            {
                return BuildWavesFromTypesWithFallbacks(_cachedStageTypes);
            }
        }

        Debug.LogWarning("[FloorGenerator] Could not find ideal floor configuration within attempt limit. Using fallback floor.");
        return BuildFallbackFloor();
    }

    public WaveData[] BuildWavesFromTypesWithFallbacks(
        List<WaveData.WaveType> types,
        WaveData sourceWave = null,
        FloorData activeFloor = null)
    {
        WaveData[] result = new WaveData[types.Count];

        for (int i = 0; i < types.Count; i++)
        {
            WaveData.WaveType type = types[i];
            result[i] = ResolveWaveForType(type, sourceWave, activeFloor);
        }

        return result;
    }

    private WaveData ResolveWaveForType(
        WaveData.WaveType type,
        WaveData sourceWave = null,
        FloorData activeFloor = null)
    {
        WaveData resolved = null;

        switch (type)
        {
            case WaveData.WaveType.Combat:
                resolved = GetRandomFromPool(combatWavePool);
                if (resolved == null && activeFloor != null && activeFloor.waves != null)
                {
                    resolved = FindWaveOfType(activeFloor.waves, WaveData.WaveType.Combat);
                }
                if (resolved == null && sourceWave != null && HasEnemies(sourceWave))
                {
                    resolved = CloneWaveWithType(sourceWave, WaveData.WaveType.Combat, "Random Area Combat");
                }
                if (resolved == null)
                {
                    resolved = CreateDefaultWave(WaveData.WaveType.Combat, "Default Combat Stage", sourceWave);
                }
                break;

            case WaveData.WaveType.Camp:
                resolved = GetRandomFromPool(campWavePool);
                if (resolved == null && activeFloor != null && activeFloor.waves != null)
                {
                    resolved = FindWaveOfType(activeFloor.waves, WaveData.WaveType.Camp);
                }
                if (resolved == null)
                {
                    resolved = CreateDefaultWave(WaveData.WaveType.Camp, "Camp Rest Stage", sourceWave);
                }
                break;

            case WaveData.WaveType.Reward:
                resolved = GetRandomFromPool(rewardWavePool);
                if (resolved == null && activeFloor != null && activeFloor.waves != null)
                {
                    resolved = FindWaveOfType(activeFloor.waves, WaveData.WaveType.Reward);
                }
                if (resolved == null)
                {
                    resolved = CreateDefaultWave(WaveData.WaveType.Reward, "Treasure Reward Stage", sourceWave);
                }
                break;

            case WaveData.WaveType.Event:
                resolved = GetRandomFromPool(eventWavePool);
                if (resolved == null && activeFloor != null && activeFloor.waves != null)
                {
                    resolved = FindWaveOfType(activeFloor.waves, WaveData.WaveType.Event);
                }
                if (resolved == null)
                {
                    resolved = CreateDefaultWave(WaveData.WaveType.Event, "Dungeon Event Stage", sourceWave);
                }
                break;

            case WaveData.WaveType.Merchant:
                resolved = GetRandomFromPool(merchantWavePool);
                if (resolved == null && activeFloor != null && activeFloor.waves != null)
                {
                    resolved = FindWaveOfType(activeFloor.waves, WaveData.WaveType.Merchant);
                }
                if (resolved == null)
                {
                    resolved = CreateDefaultWave(WaveData.WaveType.Merchant, "Wandering Merchant Stage", sourceWave);
                }
                break;

            case WaveData.WaveType.Boss:
                resolved = bossWave;
                if (resolved == null && activeFloor != null && activeFloor.waves != null)
                {
                    resolved = FindWaveOfType(activeFloor.waves, WaveData.WaveType.Boss);
                }
                if (resolved == null)
                {
                    WaveData combatFallback = ResolveWaveForType(WaveData.WaveType.Combat, sourceWave, activeFloor);
                    resolved = combatFallback != null
                        ? CloneWaveWithType(combatFallback, WaveData.WaveType.Boss, "Fallback Boss Stage")
                        : CreateDefaultWave(WaveData.WaveType.Boss, "Fallback Boss Stage", sourceWave);
                }
                break;
        }

        return resolved;
    }

    private WaveData FindWaveOfType(WaveData[] waves, WaveData.WaveType targetType)
    {
        if (waves == null) return null;
        for (int i = 0; i < waves.Length; i++)
        {
            if (waves[i] != null && waves[i].waveType == targetType)
                return waves[i];
        }
        return null;
    }

    private bool HasEnemies(WaveData wave)
    {
        if (wave == null) return false;
        if (wave.enemyPrefabs != null && wave.enemyPrefabs.Length > 0) return true;
        if (wave.randomEnemyPool != null && wave.randomEnemyPool.Length > 0) return true;
        return false;
    }

    private WaveData CloneWaveWithType(WaveData source, WaveData.WaveType newType, string namePrefix)
    {
        WaveData copy = ScriptableObject.CreateInstance<WaveData>();
        runtimeInstantiatedWaves.Add(copy);
        copy.name = $"{namePrefix} ({source.name})";
        copy.waveType = newType;
        copy.isRandom = source.isRandom;
        copy.enemyPrefabs = source.enemyPrefabs != null ? (GameObject[])source.enemyPrefabs.Clone() : null;
        copy.randomEnemyPool = source.randomEnemyPool != null ? (GameObject[])source.randomEnemyPool.Clone() : null;
        copy.minRandomEnemies = source.minRandomEnemies;
        copy.maxRandomEnemies = source.maxRandomEnemies;
        copy.transitionDelay = source.transitionDelay;
        return copy;
    }

    private WaveData CreateDefaultWave(WaveData.WaveType type, string stageName, WaveData sourceWave = null)
    {
        WaveData wave = ScriptableObject.CreateInstance<WaveData>();
        runtimeInstantiatedWaves.Add(wave);
        wave.name = stageName;
        wave.waveType = type;
        if (sourceWave != null)
        {
            wave.enemyPrefabs = sourceWave.enemyPrefabs != null ? (GameObject[])sourceWave.enemyPrefabs.Clone() : null;
            wave.randomEnemyPool = sourceWave.randomEnemyPool != null ? (GameObject[])sourceWave.randomEnemyPool.Clone() : null;
            wave.minRandomEnemies = sourceWave.minRandomEnemies;
            wave.maxRandomEnemies = sourceWave.maxRandomEnemies;
            wave.isRandom = sourceWave.isRandom;
            wave.transitionDelay = sourceWave.transitionDelay;
        }
        return wave;
    }

    private WaveData GetRandomFromPool(WaveData[] pool)
    {
        if (pool == null || pool.Length == 0) return null;
        return pool[Random.Range(0, pool.Length)];
    }

    private WaveData[] BuildFallbackFloor()
    {
        return BuildWavesFromTypesWithFallbacks(_fallbackTypes);
    }
}
