using System;
using System.Numerics;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using ExpandedHotbars.Classes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Nodes;
using KamiToolKit.Extensions;

namespace ExpandedHotbars.Nodes;

public sealed class EncoreFolderSlotNode : ImGuiIconButtonNode {
    public required EncoreFolder Folder { get; set; }
    public Action? OnFolderClick { get; set; }
    public bool AllowClicking { get; set; }
    private long nextRefresh;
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

    public void Refresh(bool open) {
        IsChecked = open;
        TextTooltip = Folder.Name + (open ? "\nClick to close this folder." : "\nClick to browse this folder.");
        if (Environment.TickCount64 < nextRefresh) return;
        nextRefresh = Environment.TickCount64 + 1000;
        try {
            IDalamudTextureWrap? texture = null;
            var provider = ITextureProvider.Get();
            if (EncoreFolderIcons.Find(ExpandedHotbars.PluginInterface.AssemblyLocation.DirectoryName!, Folder.Name) is { } path)
                provider.GetFromFile(path).TryGetWrap(out texture, out _);
            if (texture is null) provider.GetFromGameIcon(60071).TryGetWrap(out texture, out _);
            if (texture is null || texture.Handle.Handle == currentTexture) return;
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
