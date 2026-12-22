using System;
using System.Numerics;
using ExpandedHotbars.Classes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.Core.Extensions;

namespace ExpandedHotbars.Nodes;

public sealed class EncoreFolderSlotNode : ImGuiIconButtonNode {
    public required EncoreFolder Folder { get; set; }
    public Action? OnFolderClick { get; set; }
    public bool AllowClicking { get; set; }
    private long nextRefresh;
    private string? displayedId;
    private ulong currentTexture;

    public unsafe EncoreFolderSlotNode() {
        ShowBackground = false;
        LoadThreePartTimelines(this, BackgroundNode, ImageNode, new Vector2(2, 3));
        RemoveEvent(AtkEventType.ButtonClick);
        AddEvent(AtkEventType.MouseClick, OnMouseClick);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();
        ImageNode.Size = Size - new Vector2(4);
        ImageNode.Position = new Vector2(2, 3);
    }

    public unsafe void Refresh(EncorePresetSource source, bool open) {
        Component->SetChecked(open);
        TextTooltip = Folder.Name + (open ? "\nClick to close this folder." : "\nClick to browse this folder.");
        if (displayedId != Folder.Id) {
            displayedId = Folder.Id;
            nextRefresh = 0;
            ImageNode.IsVisible = false;
        }
        if (Environment.TickCount64 < nextRefresh) return;
        nextRefresh = Environment.TickCount64 + 1000;
        try {
            var path = EncoreFolderIcons.Find(ExpandedHotbars.PluginInterface.AssemblyLocation.DirectoryName!, Folder.Name);
            var texture = source.Icons.Get(path);
            if (texture is null) return;
            ImageNode.IsVisible = true;
            if (texture.Handle.Handle == currentTexture) return;
            LoadTexture(texture.CreateWrapSharingLowLevelResource());
            ImageNode.TextureSize = texture.Size;
            currentTexture = texture.Handle.Handle;
        }
        catch (Exception) { /* A missing folder image must not block navigation. */ }
    }

    private unsafe void OnMouseClick(AtkEventListener* listener, AtkEventType type, int parameter, AtkEvent* ev, AtkEventData* data) {
        if (AllowClicking && data->IsLeftClick) OnFolderClick?.Invoke();
    }
}
