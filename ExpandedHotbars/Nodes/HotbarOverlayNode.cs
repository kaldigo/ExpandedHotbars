using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin.Services;
using ExpandedHotbars.Classes;
using ExpandedHotbars.Configuration;
using ExpandedHotbars.Enums;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Events;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Overlays.UiOverlay;
using KamiToolKit.Core.Extensions;
using ActionInfo = ExpandedHotbars.Configuration.ActionInfo;

namespace ExpandedHotbars.Nodes;

public sealed partial class HotbarOverlayNode : OverlayNode {
    public required HotbarConfig Config { get; init; }

    public override OverlayLayer OverlayLayer => OverlayLayer.BehindUserInterface;

    protected override unsafe void OnUpdate() {
        IsVisible = Config.ShouldShowHotbar() &&
                    Config.IsEnabled &&
                    (Config.AllowInPvP || !IClientState.Get().IsPvP) &&
                    !RaptureAtkUnitManager.Instance()->UiFlags.HasFlag(UiFlags.ActionBars) &&
                    RaptureHotbarModule.Instance()->PetHotbarMode is not 0xE; // Auto Hide/Disable when in some kind of quest state.

        if (!IsVisible) { CloseEncorePanels(); return; }

        foreach (var feature in Config.ExtraFeatures) {
            if (feature is { IsValid: true, Enabled: true }) {
                feature.Update();
            }
        }

        Scale = new Vector2(Config.Scale, Config.Scale);

        if (UpdateFavouritePluginsIfEnabled()) return;

        if (Config.UpdateFlags.HasFlag(ConfigChangedKind.NeedsRebuild)) {
            RebuildLayout();
            Config.UpdateFlags &= ~ConfigChangedKind.NeedsRebuild;
        }

        if (Config.UpdateFlags.HasFlag(ConfigChangedKind.NeedsUpdate)) {
            RecalcLayout();
            Config.UpdateFlags &= ~ConfigChangedKind.NeedsUpdate;
        }

        UpdateAnchor();
        EnableMoving = Config.IsMovingEnabled;

        IGameConfig.Get().UiConfig.TryGetBool("HotbarLock", out var isHotbarLocked);
        IGameConfig.Get().UiControl.TryGetBool("HotbarEmptyVisible", out var isHotbarEmptyVisible);

        padlockNode.IsVisible = Config.ShowPadlockButton;
        padlockNode.IsLocked = isHotbarLocked;

        ref var dragDropManager = ref AtkStage.Instance()->DragDropManager;
        var isDragging = dragDropManager is { IsDragging: true, MouseMoved: true };

        foreach (var node in hotbarNodes) {
            node.IsDraggable = !isHotbarLocked;
            node.IsBackgroundShown = isHotbarEmptyVisible || isDragging || System.ConfigWindow.IsOpen;

            node.Update();

            // A keybind can close the bar during this update. Do not process
            // any remaining slots on the now-closed bar.
            if (!Config.IsEnabled) return;
        }
    }

    public unsafe HotbarOverlayNode() {
        padlockNode = new PadlockButtonNode {
            NodeId = 1,
            Size = new Vector2(20.0f, 24.0f),
            TextTooltip = "Left Click to lock/unlock hotbar slots.\n" +
                          "Right Click to enable moving hotbar.\n" +
                          "Control + Click to open config.",
        };
        padlockNode.AddEvent(AtkEventType.MouseClick, OnPadlockButtonClick);
        padlockNode.RemoveEvent(AtkEventType.ButtonClick);
        padlockNode.AttachNode(this);

        OnMoveComplete = OnMoveCompleted;
        InitializeEncoreNavigation();
    }

    private void RebuildLayout() {
        foreach (var node in hotbarNodes) {
            node.Dispose();
        }
        hotbarNodes.Clear();

        foreach (var row in Enumerable.Range(0, (int) Config.Size.Y)) {
            foreach (var column in Enumerable.Range(0, (int) Config.Size.X)) {
                CreateAndAttachHotbarNode(column, row);
            }
        }

        Size = Config.Size * (new Vector2(44.0f, 44.0f) + Config.Spacing) + new Vector2(16.0f, 16.0f);
        Origin = Size / 2.0f;
        padlockNode.Position = Size + new Vector2(8.0f, -42.0f);
    }

    private void CreateAndAttachHotbarNode(int column, int row) {
        var newHotbarNode = new HotbarSlotNode {
            NodeId = (uint) (column + row * Config.Size.X) + 2,
            Position = HotbarAnchor.SlotPosition(Config, row, column),
            Size = new Vector2(44.0f, 44.0f),
            IsClickable = Config.EnableClicking,
            OnActionInvoked = OnActionInvoked,
        };

        hotbarNodes.Add(newHotbarNode);

        newHotbarNode.OnPayloadAccepted += (_, _) => OnPayloadAccepted(newHotbarNode, row, column);
        newHotbarNode.OnDiscard += _ => OnPayloadDiscard(row, column);

        if (Config.Actions.TryGetValue((row, column), out var actionInfo)) {
            var payload = new DragDropPayload {
                Int1 = actionInfo.ContainerId,
                Int2 = (int)actionInfo.ActionId,
                ReferenceIndex = actionInfo.ReferenceId,
                Type = actionInfo.DragDropType,
            };

            if (actionInfo.DragDropType is DragDropType.Item) {
                if (actionInfo.ActionId is not (0 or uint.MaxValue)) {
                    newHotbarNode.SetItemSlot(actionInfo.ActionId);
                }
                else {
                    newHotbarNode.ClearSlot();
                }
            }
            else {
                newHotbarNode.SetSlot(payload);
            }
        }
        else {
            newHotbarNode.ClearSlot();
        }

        if (Config.Keybinds.TryGetValue((row, column), out var keybindInfo)) {
            newHotbarNode.KeyBind = keybindInfo;
        }

        newHotbarNode.AttachNode(this);
        newHotbarNode.Update();
    }

    private void RecalcLayout() {
        foreach (var row in Enumerable.Range(0, (int) Config.Size.Y)) {
            foreach (var column in Enumerable.Range(0, (int) Config.Size.X)) {
                var node = hotbarNodes[(int) (column + row * Config.Size.X)];

                node.Position = HotbarAnchor.SlotPosition(Config, row, column);

                if (Config.Keybinds.TryGetValue((row, column), out var keybindInfo)) {
                    node.KeyBind = keybindInfo;
                }
                else {
                    node.KeyBind = new KeySetting {
                        Key = SeVirtualKey.NO_KEY,
                        KeyModifier = KeyModifierFlag.None,
                    };
                }

                node.IsClickable = Config.EnableClicking;
            }
        }

        Size = Config.Size * (new Vector2(44.0f, 44.0f) + Config.Spacing) + new Vector2(16.0f, 16.0f);
        Origin = Size / 2.0f;
        padlockNode.Position = Size + new Vector2(8.0f, -42.0f);
    }

    private void OnPayloadAccepted(HotbarNode node, int row, int column) {
        if (node.IsEmpty) {
            Config.Actions.Remove((row, column));
        }
        else {
            var payload = node.Payload;

            Config.Actions[(row, column)] = new ActionInfo {
                DragDropType = payload.Type,
                ActionId = (uint) payload.Int2,
                ContainerId = payload.Int1,
                ReferenceId = payload.ReferenceIndex,
            };
        }

        System.Config.Save();
    }

    private void OnPayloadDiscard(int row, int column) {
        Config.Actions.Remove((row, column));
        Update();

        System.Config.Save();
    }

    private void OnMoveCompleted(NodeBase _) {
        Config.Position = GetAnchorPosition();
        Config.HasCustomPosition = true;
        Update();

        System.Config.Save();
    }

    private unsafe void OnPadlockButtonClick(AtkEventListener* thisPtr, AtkEventType eventType, int eventParam, AtkEvent* atkEvent, AtkEventData* atkEventData) {
        if (atkEventData->IsControlHeld) {
            System.ConfigWindow.Toggle();
            return;
        }

        if (atkEventData->IsLeftClick) {
            if (!IGameConfig.Get().UiConfig.TryGetBool("HotbarLock", out var isHotbarLocked)) return;
            IGameConfig.Get().UiConfig.Set("HotbarLock", !isHotbarLocked);
        }
        else if (atkEventData->IsRightClick) {
            Config.IsMovingEnabled = !Config.IsMovingEnabled;
        }
    }

    private readonly List<HotbarNode> hotbarNodes = [];
    private readonly PadlockButtonNode padlockNode;
}
