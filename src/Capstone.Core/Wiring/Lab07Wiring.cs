using Capstone.Core.Functions;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab07Wiring : ILab07Wiring
{
    public IItemStore CreateStore() => new GameLibrary();
    
    public IItem CreateSample(int seed) => new Lab02Wiring().CreateSample(seed);

    // The static class that declares the Longest extension.
    public Type ExtensionHost => typeof(ItemExtensions);
    
    public IEnumerable<string> Names(IItemStore store)
    {
        ArgumentNullException.ThrowIfNull(store);

        if (store is not IEnumerable<IItem> sequence)
            throw new ArgumentException($"{store.GetType().Name} is not a collection of items.", nameof(store));

        return sequence.Select(item => item.DisplayName);
    }

    public IReadOnlyList<IItem> Sorted(IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        // OrderBy builds a new sequence; the caller's list is left alone.
        return InNameOrder(items).ToList();
    }

    public IReadOnlyList<IItem> Page(IEnumerable<IItem> items, int skip, int take)
    {
        ArgumentNullException.ThrowIfNull(items);
        // Skip and Take shrug at negatives, so say what we mean.
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegative(take);

        // Order first, then skip, then take: skipping before ordering answers a different question.
        return InNameOrder(items).Skip(skip).Take(take).ToList();
    }

   
    public IReadOnlyList<IItem> Longest(IEnumerable<IItem> items, int n) => items.Longest(n).ToList();

    public StoreStats Summary(IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        // One pass over the source, then every question asks the list.
        var all = items.ToList();

        // Average() and Max() throw on nothing, so nothing gets an answer of its own.
        if (!all.Any())
            return new StoreStats(0, 0, null, 0);

        var distinctInitials = all
            .Select(item => item.DisplayName)
            .Where(name => name.Length > 0)
            .Select(name => char.ToUpperInvariant(name[0]))
            .Distinct()
            .Count();
        
        var longestName = all.Longest(1).Single().DisplayName;

        // Average over ints gives a double: no rounding on the way out.
        var averageNameLength = all.Average(item => item.DisplayName.Length);

        return new StoreStats(all.Count, distinctInitials, longestName, averageNameLength);
    }

    // Name order: DisplayName ignoring case, ties broken by Id.
    private static IOrderedEnumerable<IItem> InNameOrder(IEnumerable<IItem> items) =>
        items
            .OrderBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Id, StringComparer.Ordinal);
}