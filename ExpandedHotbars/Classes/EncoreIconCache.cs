using System;
using System.Collections.Generic;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;

namespace ExpandedHotbars.Classes;

public sealed class EncoreIconCache : IDisposable {
    private readonly RetainedResourceCache<IDalamudTextureWrap> retained = new();
    private readonly Dictionary<string, long> nextProbe = new(StringComparer.OrdinalIgnoreCase);
    private bool disposed;

    public IDalamudTextureWrap? Get(string? file, uint gameIcon = 60071) {
        if (disposed) return null;
        if (file is not null && Resolve("file:" + file, () => ITextureProvider.Get().GetFromFile(file)) is { } custom) return custom;
        return Resolve("game:" + gameIcon, () => ITextureProvider.Get().GetFromGameIcon(gameIcon))
            ?? (gameIcon == 60071 ? null : Resolve("game:60071", () => ITextureProvider.Get().GetFromGameIcon(60071)));
    }

    private IDalamudTextureWrap? Resolve(string key, Func<ISharedImmediateTexture> request) {
        var cached = retained.Find(key);
        var now = Environment.TickCount64;
        if (nextProbe.TryGetValue(key, out var due) && now < due) return cached;
        nextProbe[key] = now + (cached is null ? 100 : 1000);
        try {
            if (request().TryGetWrap(out var borrowed, out _) && borrowed is not null &&
                (cached is null || cached.Handle.Handle != borrowed.Handle.Handle)) {
                // This owned reference pins Dalamud's shared texture between folder openings.
                // Buttons receive their own references; disposing one cannot clear the cache.
                var owned = borrowed.CreateWrapSharingLowLevelResource();
                retained.Store(key, owned);
                return owned;
            }
        }
        catch (Exception) { /* Keep a previously loaded icon if its source is temporarily unavailable. */ }
        return cached;
    }

    public void Dispose() {
        if (disposed) return;
        disposed = true;
        retained.Dispose();
        nextProbe.Clear();
    }
}
