namespace PiranhaCommerce.Core.Identity;

/// <summary>Every permission known to the running application: the built-in ones and those packages contributed.</summary>
public sealed class PermissionCatalog
{
    private readonly Dictionary<string, Permission> _byKey;

    public PermissionCatalog(IEnumerable<IPermissionContributor> contributors)
    {
        _byKey = new(StringComparer.Ordinal);
        foreach (var p in contributors.SelectMany(c => c.GetPermissions()))
            _byKey.TryAdd(p.Key, p);
    }

    public IReadOnlyCollection<Permission> All => _byKey.Values;

    public Permission? Find(string key) => _byKey.GetValueOrDefault(key);

    public bool Exists(string key) => _byKey.ContainsKey(key);

    /// <summary>The permissions grouped under their headings, in the order they were contributed.</summary>
    public IEnumerable<IGrouping<string, Permission>> Groups => _byKey.Values.GroupBy(p => p.Group);

    /// <summary>The given keys plus everything they imply, ignoring keys that are not known.</summary>
    public HashSet<string> Expand(IEnumerable<string> keys)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(keys);
        while (pending.Count > 0)
        {
            var key = pending.Pop();
            if (!_byKey.TryGetValue(key, out var p) || !result.Add(key)) continue;
            foreach (var implied in p.Implies ?? []) pending.Push(implied);
        }
        return result;
    }
}
