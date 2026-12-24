namespace PiranhaCommerce.Catalog;

/// <summary>Reading the location tree. There are only ever a few locations, so it is walked in memory.</summary>
public static class StockLocationTree
{
    /// <summary>Every location once, each followed by those inside it, siblings by name, with how deep it sits (the root is 0).</summary>
    public static IReadOnlyList<(StockLocationDto Location, int Depth)> Flatten(IReadOnlyList<StockLocationDto> all)
    {
        var children = all.Where(l => l.ParentId is not null).ToLookup(l => l.ParentId!.Value);
        var result = new List<(StockLocationDto, int)>();
        var seen = new HashSet<Guid>();
        void Add(StockLocationDto location, int depth)
        {
            if (!seen.Add(location.Id)) return;
            result.Add((location, depth));
            foreach (var child in children[location.Id].OrderBy(l => l.Name, StringComparer.CurrentCultureIgnoreCase)) Add(child, depth + 1);
        }
        foreach (var root in all.Where(l => l.ParentId is null)) Add(root, 0);
        foreach (var stray in all) Add(stray, 1); // never hide a location, whatever the data says
        return result;
    }

    /// <summary>The location and everything inside it, at any depth.</summary>
    public static IReadOnlySet<Guid> SelfAndBelow(IReadOnlyList<StockLocationDto> all, Guid id)
    {
        var children = all.Where(l => l.ParentId is not null).ToLookup(l => l.ParentId!.Value, l => l.Id);
        var found = new HashSet<Guid>();
        var next = new Stack<Guid>([id]);
        while (next.TryPop(out var current))
            if (found.Add(current))
                foreach (var child in children[current]) next.Push(child);
        return found;
    }
}
