using System;
using UnityEngine;

public struct RadialMenuOption
{
    public string DisplayName;
    public Sprite Icon;
    public Action OnSelect;
    public RadialMenuOption[] SubOptions;

    public RadialMenuOption(string displayName, Sprite icon, Action onSelect, RadialMenuOption[] subOptions = null)
    {
        DisplayName = displayName;
        Icon = icon;
        OnSelect = onSelect;
        SubOptions = subOptions;
    }
}
