using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Audit;

/// <summary>Records a change entry for every create, change or delete of an entity marked [Audited], in the same save.</summary>
internal sealed class AuditInterceptor(AuditActor actor) : SaveChangesInterceptor
{
    private const int MaxValue = 300;
    private static readonly string[] LabelProperties = ["Name", "Sku", "Code", "Number", "Reference"];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Record(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Record(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Record(DbContext? db)
    {
        if (db is null) return;
        var now = DateTimeOffset.UtcNow;
        var found = new List<AuditEntry>();
        foreach (var e in db.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList())
        {
            var clr = e.Metadata.ClrType;
            if (clr.GetCustomAttribute<AuditedAttribute>() is null) continue;

            var action = e.State switch { EntityState.Added => AuditAction.Created, EntityState.Deleted => AuditAction.Deleted, _ => AuditAction.Updated };
            var changes = new List<AuditChange>();
            foreach (var p in e.Properties)
            {
                var name = p.Metadata.Name;
                if (name is "CreatedUtc" or "UpdatedUtc" || p.Metadata.IsShadowProperty()) continue;
                var hidden = p.Metadata.PropertyInfo?.GetCustomAttribute<AuditMaskAttribute>() is not null;
                if (action == AuditAction.Updated)
                {
                    if (!p.IsModified || Equals(p.OriginalValue, p.CurrentValue)) continue;
                    changes.Add(hidden ? new(name, null, null, true) : new(name, Format(p.OriginalValue), Format(p.CurrentValue)));
                }
                else
                {
                    var value = action == AuditAction.Created ? p.CurrentValue : p.OriginalValue;
                    if (value is null) continue;
                    changes.Add(hidden ? new(name, null, null, true) : action == AuditAction.Created ? new(name, null, Format(value)) : new(name, Format(value), null));
                }
            }
            if (action == AuditAction.Updated && changes.Count == 0) continue;

            var key = e.Metadata.FindPrimaryKey()!.Properties.Select(k => Format(e.Property(k.Name).CurrentValue) ?? "").ToArray();
            found.Add(new AuditEntry
            {
                WhenUtc = now, Actor = actor.Name, Action = action, EntityType = clr.Name, EntityId = string.Join('/', key), Label = Label(e),
                Changes = JsonSerializer.Serialize(changes),
            });
        }
        if (found.Count > 0) db.Set<AuditEntry>().AddRange(found);
    }

    private static string? Label(EntityEntry e)
    {
        foreach (var name in LabelProperties)
            if (e.Metadata.FindProperty(name) is { } prop && prop.PropertyInfo?.GetCustomAttribute<AuditMaskAttribute>() is null)
                if (Format(e.Property(name).CurrentValue) is { Length: > 0 } text) return text.Length > 200 ? text[..200] : text;
        return null;
    }

    private static string? Format(object? value)
    {
        var text = value switch
        {
            null => null,
            DateTimeOffset d => d.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            decimal m => m.ToString("0.############################", CultureInfo.InvariantCulture), // 10.0000 and 10 are the same price
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
        return text is { Length: > MaxValue } ? text[..MaxValue] + "…" : text;
    }
}
