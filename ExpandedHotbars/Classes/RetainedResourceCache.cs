using System;
using System.Collections.Generic;

namespace ExpandedHotbars.Classes;

/// <summary>Resources belong to the cache, not the views borrowing them.</summary>
public sealed class RetainedResourceCache<T> : IDisposable where T : class, IDisposable {
    private readonly Dictionary<string, T> values = new(StringComparer.OrdinalIgnoreCase);
    private bool disposed;

    public T? Find(string key) => values.GetValueOrDefault(key);

    public void Store(string key, T resource) {
        if (disposed) { resource.Dispose(); return; }
        if (values.TryGetValue(key, out var previous)) {
            if (ReferenceEquals(previous, resource)) return;
            previous.Dispose();
        }
        values[key] = resource;
    }

    public void Remove(string key) {
        if (values.Remove(key, out var resource)) resource.Dispose();
    }

    public void Dispose() {
        if (disposed) return;
        disposed = true;
        foreach (var resource in values.Values) resource.Dispose();
        values.Clear();
    }
}
