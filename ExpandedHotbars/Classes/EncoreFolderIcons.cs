using System;
using System.IO;
using System.Linq;

namespace ExpandedHotbars.Classes;

public static class EncoreFolderIcons {
    public static string Slug(string name) => string.Join('-',
        new string(name.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public static string? Find(string assemblyDirectory, string name) {
        var slug = Slug(name);
        if (slug.Length == 0) return null;
        var path = Path.Combine(assemblyDirectory, "images", "encore-folders", slug + ".png");
        return File.Exists(path) ? path : null;
    }
}
