using UnityEngine;

/// <summary>
/// Slay the Spire-style floating Tooltip UI for Buff/Debuff icons.
/// Routes directly to the scene-authored ItemTooltipUI ([ItemTooltipCanvas]) so zero runtime UI GameObjects are created.
/// </summary>
public class BuffTooltipUI : MonoBehaviour
{
    private static BuffTooltipUI _instance;
    public static BuffTooltipUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static BuffTooltipUI EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindFirstObjectByType<BuffTooltipUI>(FindObjectsInactive.Include);
        if (_instance == null)
        {
            ItemTooltipUI itemTooltip = ItemTooltipUI.EnsureInstance();
            if (itemTooltip != null)
            {
                _instance = itemTooltip.GetComponent<BuffTooltipUI>();
                if (_instance == null)
                {
                    _instance = itemTooltip.gameObject.AddComponent<BuffTooltipUI>();
                }
            }
        }
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;
    }

    public void Show(BuffDisplayInfo info, Vector3 worldPosition)
    {
        if (info == null) return;
        ItemTooltipUI.EnsureInstance()?.ShowBuff(info, worldPosition);
    }

    public void Hide()
    {
        ItemTooltipUI.Instance?.Hide();
    }
}
