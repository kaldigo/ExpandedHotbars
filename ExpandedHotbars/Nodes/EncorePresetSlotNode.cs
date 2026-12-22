using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using ExpandedHotbars.Classes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.Core.Extensions;

namespace ExpandedHotbars.Nodes;

public sealed class EncorePresetSlotNode : ImGuiIconButtonNode {
    public required EncorePreset Preset { get; set; }
    public Action? OnInvoked { get; init; }
    public bool AllowClicking { get; set; }
    private ulong currentTexture;
    private long nextRefresh;
    private string? displayedId;

    public unsafe EncorePresetSlotNode() {
        ShowBackground = false;
        LoadThreePartTimelines(this, BackgroundNode, ImageNode, new Vector2(2, 3));
        RemoveEvent(AtkEventType.ButtonClick);
        AddEvent(AtkEventType.MouseClick, OnMouseClick);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();
        ImageNode.Size = Size - new Vector2(4, 4);
        ImageNode.Position = new Vector2(2, 3);
    }

    public void Refresh(EncorePresetSource source) {
        if (displayedId != Preset.Id) {
            displayedId = Preset.Id;
            nextRefresh = 0;
            ImageNode.IsVisible = false;
        }
        if (Environment.TickCount64 < nextRefresh) return;
        nextRefresh = Environment.TickCount64 + 1000;
        var usable = source.CanRun(Preset);
        Alpha = usable ? 1 : 0.45f;
        TextTooltip = Preset.Name + "\n" + Preset.Command + (usable ? "" : "\nEnable Encore and this preset's custom command to play it.");
        try {
            var texture = source.Icons.Get(source.GetCustomIcon(Preset), Preset.IconId is > 0 ? Preset.IconId.Value : 60071);
            if (texture is null) return;
            ImageNode.IsVisible = true;
            if (texture.Handle.Handle == currentTexture) return;
            var owned = texture.CreateWrapSharingLowLevelResource();
            LoadTexture(owned);
            ImageNode.TextureSize = texture.Size;
            currentTexture = texture.Handle.Handle;
        }
        catch (Exception) { /* Missing/broken custom images must not break preset activation. */ }
    }

    private unsafe void OnMouseClick(AtkEventListener* listener, AtkEventType eventType, int eventParam, AtkEvent* atkEvent, AtkEventData* data) {
        if (!AllowClicking || !data->IsLeftClick) return;
        try {
            if (System.HotbarController.EncorePresets.Run(Preset.Id) && !IsDisposed) OnInvoked?.Invoke();
        }
        catch (Exception exception) { IPluginLog.Get().Error(exception, "Could not run Encore preset {Preset}", Preset.Name); }
    }
}
