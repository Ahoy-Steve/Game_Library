using Capstone.Core.Data_d;

namespace Capstone.Core.Data_d;

/// <summary>
/// The parent: one row per developer. In the contract's words, a "group".
/// A table row, not a domain class: it validates nothing, because the mapper stays the one place that decides what is valid.
/// </summary>
public sealed class DeveloperRow
{
    /// <summary>The key. It only grows, so it is also the order developers were created in.</summary>
    public int Position { get; set; }

    /// <summary>Unique and never blank: a unique index makes the database enforce it too.</summary>
    public required string Name { get; set; }

    /// <summary>The "many" side: every game that points at this developer.</summary>
    public List<GameRow> Games { get; set; } = [];
}
