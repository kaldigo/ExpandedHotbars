using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;

namespace ExpandedHotbars.Conditions;

public class DutyTypeCondition : ConditionBase {
    public override string Name
        => "Duty Type";

    public override string Label
        => ContentType is 0 ?
               "Duty Type Not Selected" :
               $"Duty Type ({IDataManager.Get().GetExcelSheet<ContentType>().GetRow(ContentType).Name})";

    public uint ContentType;

    private const uint PvPContentType = 6;

    // PvP areas such as the Wolves' Den need not have a matching duty record.
    public bool Matches(bool isPvP, uint? dutyType)
        => (ContentType == PvPContentType && isPvP) || dutyType == ContentType;

    protected override unsafe bool EvaluateCondition() {
        var dutyId = GameMain.Instance()->CurrentContentFinderConditionId;
        var sheet = IDataManager.Get().GetExcelSheet<ContentFinderCondition>();
        return Matches(IClientState.Get().IsPvP,
            sheet.TryGetRow(dutyId, out var duty) ? duty.ContentType.RowId : null);
    }

    public override bool HasConfiguration
        => true;

    public override Vector2 ConfigSize
        => new(350.0f, 732.0f);

    public override void DrawConfig() {
        var contentTypes = IDataManager.Get().GetExcelSheet<ContentType>()
            .Where(type => !type.Name.IsEmpty);

        foreach (var contentType in contentTypes) {
            if (ImGui.Selectable(contentType.Name.ToString(), contentType.RowId == ContentType)) {
                ContentType = contentType.RowId;
                System.Config.Save();
            }
        }
    }
}
