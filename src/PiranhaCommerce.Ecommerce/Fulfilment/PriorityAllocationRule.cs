using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

/// <summary>As few locations as possible; between equal choices, the more preferred ones.</summary>
public sealed class PriorityAllocationRule : IOrderAllocationRule
{
    public const string RuleKey = "priority";

    // Above this many sources, trying every combination costs too much: they are simply used in order.
    private const int MostToCombine = 12;

    public string Key => RuleKey;
    public string Title => "Priority order";
    public string Description => "Send the whole order from the first location that has it all. If none does, use as few locations as possible, preferring those higher in the list.";

    public Task<IReadOnlyList<AllocationShare>?> AllocateAsync(AllocationRequest request, CancellationToken ct = default)
    {
        if (request.Sources.Count <= MostToCombine)
            for (var size = 1; size <= request.Sources.Count; size++)
                foreach (var chosen in Combinations(request.Sources.Count, size))
                    if (Fill(request.Lines, chosen.Select(i => request.Sources[i]).ToList()) is { } shares)
                        return Task.FromResult<IReadOnlyList<AllocationShare>?>(shares);
        return Task.FromResult<IReadOnlyList<AllocationShare>?>(request.Sources.Count > MostToCombine ? Fill(request.Lines, request.Sources) : null);
    }

    // Each line from these sources in order, splitting a line when one cannot give all of it. Null when together they are short.
    private static List<AllocationShare>? Fill(IReadOnlyList<AllocationLine> lines, IReadOnlyList<AllocationSource> sources)
    {
        var shares = new List<AllocationShare>();
        var taken = new Dictionary<(Guid, Guid), int>();
        foreach (var line in lines)
        {
            var wanted = line.Quantity;
            foreach (var source in sources)
            {
                var had = taken.GetValueOrDefault((source.LocationId, line.ProductId));
                var give = Math.Min(wanted, source.Available.GetValueOrDefault(line.ProductId) - had);
                if (give <= 0) continue;
                shares.Add(new(line.LineId, source.LocationId, give));
                taken[(source.LocationId, line.ProductId)] = had + give;
                if ((wanted -= give) == 0) break;
            }
            if (wanted > 0) return null;
        }
        return shares;
    }

    // In order of preference: {0}, {1}, ..., then {0,1}, {0,2}, ...
    private static IEnumerable<int[]> Combinations(int count, int size)
    {
        var chosen = Enumerable.Range(0, size).ToArray();
        while (true)
        {
            yield return chosen.ToArray();
            var i = size - 1;
            while (i >= 0 && chosen[i] == count - size + i) i--;
            if (i < 0) yield break;
            chosen[i]++;
            for (var j = i + 1; j < size; j++) chosen[j] = chosen[j - 1] + 1;
        }
    }
}
