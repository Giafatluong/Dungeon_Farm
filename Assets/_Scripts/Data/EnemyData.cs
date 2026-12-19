using UnityEngine;

[CreateAssetMenu(fileName = "New Enemy Data", menuName = "Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string enemyName;

    public int maxHealth;
    public int ATK;
    public int DEF;
    public int speed;
    [Tooltip("If true, this enemy attacks from range without moving up to the player")]
    public bool isRanged = false;

    public enum EnemyIntent
    {
        Attack,
        Defend,
        Buff,
        Debuff
    }

    public enum EffectTarget
    {
        Self,
        Ally,
        Player
    }

    [System.Serializable]
    public class IntentEffect
    {
        public StatEffectData effect;
        public EffectTarget target;
        public int value;
        public int duration;
        public FoodData.BuffDurationType durationType;
    }

    public EnemyIntent[] possibleIntents;
    public IntentEffect[] intentEffects;

    [System.Serializable]
    public class DropItemEntry
    {
        public ItemData item;
        [Range(0f, 1f)]
        public float dropChance = 0.5f;
        public int minAmount = 1;
        public int maxAmount = 1;
        [Tooltip("If checked, the player must have unlocked this item via Meta Progression for it to drop")]
        public bool requireUnlock = false;
    }

    [Header("Loot Configuration")]
    [Tooltip("List of item drops, quantities, drop chances, and unlock requirements")]
    public DropItemEntry[] lootDrops;

    [Tooltip("Allow dropping unlocked seeds randomly")]
    public bool dropUnlockedSeeds = true;
    [Range(0f, 1f)]
    public float seedDropChance = 0.35f;

    public System.Collections.Generic.List<ItemSlot> RollDrops()
    {
        var drops = new System.Collections.Generic.List<ItemSlot>();
        int currentFloor = ProgressionManager.Instance != null ? Mathf.Max(1, ProgressionManager.Instance.currentFloor) : 1;
        bool isBoss = this.name.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0
                   || this.name.IndexOf("FlyingRider", System.StringComparison.OrdinalIgnoreCase) >= 0;
        int maxEntries = isBoss ? 6 : 2;
        bool droppedSeed = false;

        if (lootDrops != null)
        {
            for (int i = 0; i < lootDrops.Length; i++)
            {
                if (drops.Count >= maxEntries) break;

                var entry = lootDrops[i];
                if (entry == null || entry.item == null) continue;

                bool isSeedEntry = entry.item.itemType == ItemData.ItemType.Seed
                                || entry.item.name.IndexOf("seed", System.StringComparison.OrdinalIgnoreCase) >= 0;

                // Prevent higher-tier seeds from dropping on earlier floors
                if (isSeedEntry && currentFloor < ProgressionManager.GetSeedMinFloor(entry.item))
                {
                    continue;
                }

                // Non-boss enemies drop at most 1 seed entry per kill to avoid seed inflation
                if (!isBoss && isSeedEntry && droppedSeed)
                {
                    continue;
                }

                if (entry.requireUnlock)
                {
                    if (ProgressionManager.Instance != null && !ProgressionManager.Instance.IsItemUnlocked(entry.item))
                    {
                        continue;
                    }
                }

                if (Random.value <= entry.dropChance)
                {
                    int amount = Random.Range(entry.minAmount, entry.maxAmount + 1);
                    if (amount > 0)
                    {
                        drops.Add(new ItemSlot { itemData = entry.item, amount = amount });
                        if (isSeedEntry) droppedSeed = true;
                    }
                }
            }
        }

        if (dropUnlockedSeeds && !droppedSeed && drops.Count < maxEntries && ProgressionManager.Instance != null && ProgressionManager.Instance.unlockedSeeds != null)
        {
            var eligibleSeeds = new System.Collections.Generic.List<ItemData>();
            for (int i = 0; i < ProgressionManager.Instance.unlockedSeeds.Count; i++)
            {
                var s = ProgressionManager.Instance.unlockedSeeds[i];
                if (s != null && !s.isRare)
                {
                    if (currentFloor >= ProgressionManager.GetSeedMinFloor(s))
                    {
                        eligibleSeeds.Add(s);
                    }
                }
            }

            if (eligibleSeeds.Count > 0 && Random.value <= seedDropChance)
            {
                ItemData chosen = eligibleSeeds[Random.Range(0, eligibleSeeds.Count)];
                drops.Add(new ItemSlot { itemData = chosen, amount = 1 });
            }
        }

        return drops;
    }
}