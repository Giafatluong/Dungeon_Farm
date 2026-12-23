using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Displays a rich ItemTooltipUI card when hovering over icon-only combat action or speed buttons.
/// </summary>
public class CombatActionHoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Func<BuffDisplayInfo> infoProvider;
    private bool isHovered;
    private Vector3 restScale = Vector3.one;

    public void Bind(Func<BuffDisplayInfo> provider)
    {
        infoProvider = provider;
        restScale = transform.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        transform.localScale = restScale * 1.07f;
        ShowCurrentTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideCurrentTooltip();
    }

    private void OnDisable()
    {
        HideCurrentTooltip();
    }

    private void Update()
    {
        if (isHovered)
        {
            ShowCurrentTooltip();
        }
    }

    private void ShowCurrentTooltip()
    {
        if (infoProvider == null) return;
        BuffDisplayInfo info = infoProvider.Invoke();
        if (info != null)
        {
            ItemTooltipUI.EnsureInstance()?.ShowBuff(info, transform.position);
        }
    }

    private void HideCurrentTooltip()
    {
        if (!isHovered) return;
        isHovered = false;
        transform.localScale = restScale;
        ItemTooltipUI.Instance?.Hide();
    }
}
