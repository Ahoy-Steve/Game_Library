using Capstone.Core.Json;
using Capstone.Core.Model;

namespace Capstone.Core.Data_d;

/// <summary>
/// The child: one row per game. Your Lab 08 DTO again, plus what a table needs: a key and a foreign key.
/// Every field the domain class has gets a column, or it is lost on the way in, quietly.
/// </summary>
public sealed class GameRow
{
    /// <summary>The key. It only grows, so it is the order games were added in: a table has no order of its own.</summary>
    public int Position { get; set; }

    public required string Id { get; set; }
    public required string Title { get; set; }
    public required string DeveloperName { get; set; }
    public Platform Platform { get; set; }
    public required string Genre { get; set; }
    public int ReleaseYear { get; set; }
    public Status Status { get; set; }
    public double HoursPlayed { get; set; }
    public decimal PricePaid { get; set; }
    public int? Rating { get; set; }

    // Which kind it is: exactly like the Lab 08 DTO, whichever of these is filled in says so.
    public string? Shelf { get; set; }
    public string? Store { get; set; }
    public string? Service { get; set; }
    public DateOnly? LeavesOn { get; set; }

    /// <summary>The foreign key. Nullable: a game belongs to one developer or to none.</summary>
    public int? DeveloperPosition { get; set; }

    /// <summary>The navigation property: the "one" side.</summary>
    public DeveloperRow? Developer { get; set; }

    public static GameRow From(Game game)
    {
        // The mapper already knows which field is each kind's own.
        var kindFields = GameMapper.ToDto(game);

        return new GameRow
        {
            Id = game.Id,
            Title = game.Title,
            DeveloperName = game.DeveloperName,
            Platform = game.Platform,
            Genre = game.Genre,
            ReleaseYear = game.ReleaseYear,
            Status = game.Status,
            HoursPlayed = game.HoursPlayed,
            PricePaid = game.PricePaid,
            Rating = game.Rating,
            Shelf = kindFields.Shelf,
            Store = kindFields.Store,
            Service = kindFields.Service,
            LeavesOn = kindFields.LeavesOn,
        };
    }

    /// <summary>Back to a game, through the mapper: it decides what a valid game is, and which kind this row is.</summary>
    public Game ToGame()
    {
        var dto = new GameDto(Id, Title, DeveloperName, Platform, Genre, ReleaseYear, Status, HoursPlayed, PricePaid, Rating,
            Shelf, Store, Service, LeavesOn);

        return GameMapper.FromDto(dto)
               ?? throw new InvalidDataException($"The database holds a row for '{Id}' that isn't a valid game.");
    }
}
