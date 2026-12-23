using UnityEngine;

[CreateAssetMenu(fileName = "New Food Data", menuName = "Food Data")]
public class FoodData : ItemData
{
    public int hungerValue;
    public int healthValue;
    [Tooltip("Explicit stamina restored when eaten (0 uses default formula from hunger+health).")]
    public int staminaValue = 0;

    public Foodbuff[] foodBuff;

    public enum BuffDurationType
    {
        Turn,
        Combat,
        Floor
    }
}

[System.Serializable]
public class Foodbuff
{
    public StatEffectData buffs;
    public FoodData.BuffDurationType buffDurationType;
    public int buffDuration;
    public int buffValue;
}