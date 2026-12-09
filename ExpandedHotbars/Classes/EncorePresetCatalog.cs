using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ExpandedHotbars.Classes;

// Read only the metadata we need; never deserialize Encore's $type metadata or write its settings.
public sealed class EncorePresetCatalog {
    public List<EncorePreset> Presets { get; set; } = [];
    public List<EncoreFolder> Folders { get; set; } = [];
    public List<string> FolderOrder { get; set; } = [];
    public HashSet<string> FavoritePresetIds { get; set; } = [];

    public static EncorePresetCatalog Parse(string json) {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("Presets", out var presets) || presets.ValueKind != JsonValueKind.Array) {
            throw new JsonException("Encore configuration has no preset array.");
        }
        var catalog = JsonSerializer.Deserialize<EncorePresetCatalog>(json) ?? throw new JsonException("Empty Encore configuration.");
        if (catalog.Presets is null || catalog.Folders is null || catalog.FavoritePresetIds is null ||
            catalog.Presets.Any(p => p is null || string.IsNullOrWhiteSpace(p.Id)) ||
            catalog.Folders.Any(f => f is null || string.IsNullOrWhiteSpace(f.Id))) {
            throw new JsonException("Invalid Encore preset metadata.");
        }
        return catalog;
    }

    public IReadOnlyList<EncorePreset> Select(bool favouritesOnly, string? folderId, bool includeSubfolders) {
        HashSet<string> folders = [];
        if (folderId is not null) {
            folders.Add(folderId);
            if (includeSubfolders) {
                // A visited set also bounds malformed/cyclic folder trees.
                bool changed;
                do {
                    changed = false;
                    foreach (var folder in Folders) {
                        if (folder.ParentFolderId is not null && folders.Contains(folder.ParentFolderId))
                            changed |= folders.Add(folder.Id);
                    }
                } while (changed);
            }
        }
        return Presets.Where(p => p.Enabled && p.Command is not null)
            .Where(p => !favouritesOnly || FavoritePresetIds.Contains(p.Id))
            .Where(p => folderId is null || p.FolderId is not null && folders.Contains(p.FolderId))
            .DistinctBy(p => p.Id).ToArray();
    }

    public bool TryRun(string presetId, Func<EncorePreset, bool> canRun, Func<string, bool> dispatch) {
        var preset = Presets.FirstOrDefault(p => p.Id == presetId);
        return preset is { Enabled: true, Command: { } command } && canRun(preset) && dispatch(command);
    }

    public IReadOnlyList<EncoreBarEntry> Children(bool favouritesOnly, string? folderId) {
        var visited = new HashSet<string>();
        while (true) {
            if (folderId is not null && !visited.Add(folderId)) return [];
            var children = DirectChildren(favouritesOnly, folderId)
                .Where(e => e.Folder is null || !visited.Contains(e.Folder.Id)).ToArray();
            if (children.Length != 1 || children[0].Folder is not { } single) return children;
            folderId = single.Id;
        }
    }

    private IReadOnlyList<EncoreBarEntry> DirectChildren(bool favouritesOnly, string? folderId) {
        var folders = Folders.Where(f => !f.IsRoutineFolder).DistinctBy(f => f.Id).ToArray();
        var known = folders.Select(f => f.Id).ToHashSet();
        // Missing parents are exposed at the root instead of silently losing their contents.
        bool AtLevel(string? parent) => folderId is null ? parent is null || !known.Contains(parent) : parent == folderId;
        var order = (FolderOrder ?? []).Select((id, index) => (id, index)).DistinctBy(x => x.id).ToDictionary(x => x.id, x => x.index);
        var children = folders.Where(f => f.Id != folderId && AtLevel(f.ParentFolderId))
            .Where(f => HasTreePresets(f.Id, favouritesOnly))
            .OrderBy(f => order.GetValueOrDefault(f.Id, int.MaxValue))
            .Select(f => new EncoreBarEntry(null, f));
        var presets = Select(favouritesOnly, folderId, false)
            .Where(p => AtLevel(p.FolderId)).Select(p => new EncoreBarEntry(p, null));
        return children.Concat(presets).ToArray();
    }

    private bool HasTreePresets(string folderId, bool favouritesOnly) {
        var descendants = new HashSet<string> { folderId };
        bool changed;
        do {
            changed = false;
            foreach (var folder in Folders.Where(f => !f.IsRoutineFolder)) {
                if (folder.ParentFolderId is not null && descendants.Contains(folder.ParentFolderId))
                    changed |= descendants.Add(folder.Id);
            }
        } while (changed);
        return Presets.Any(p => p.FolderId is not null && descendants.Contains(p.FolderId) && p.Enabled
            && (!favouritesOnly || FavoritePresetIds.Contains(p.Id)) && p.Command is not null);
    }
}

public sealed record EncoreBarEntry(EncorePreset? Preset, EncoreFolder? Folder) {
    public string Key => Folder is { } folder ? "folder:" + folder.Id : "preset:" + Preset!.Id;
}

public sealed record EncorePreset {
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ChatCommand { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public uint? IconId { get; set; }
    public string? CustomIconPath { get; set; }
    public string? FolderId { get; set; }

    public string? Command {
        get {
            var command = (ChatCommand ?? "").TrimStart('/').ToLowerInvariant();
            return command.Length == 0 || command.Any(char.IsWhiteSpace) || command.Contains('/') ||
                command is "encore" or "encorereset" ? null : "/" + command;
        }
    }
}

public sealed record EncoreFolder {
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? ParentFolderId { get; set; }
    public bool IsRoutineFolder { get; set; }
}
