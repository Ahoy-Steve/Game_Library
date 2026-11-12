using Capstone.Core.Model;

namespace Capstone.Core.Functions;

/// <summary>One genre and the hours you put into it.</summary>
public sealed record GenreHours(string Genre, double Hours);

/// <summary>One game and what each hour of it cost you.</summary>
public sealed record GameCost(Game Game, decimal CostPerHour);


public static class LibraryQueries
{
    /// <summary>Hours played in each genre, most hours first.</summary>
    public static IEnumerable<GenreHours> HoursPerGenre(this IEnumerable<Game> games)
    {
        ArgumentNullException.ThrowIfNull(games);

        return games
            .GroupBy(g => g.Genre, StringComparer.OrdinalIgnoreCase)
            .Select(genre => new GenreHours(genre.Key, genre.Sum(g => g.HoursPlayed)))
            .OrderByDescending(row => row.Hours)
            .ThenBy(row => row.Genre, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Cost per hour played, worst (most expensive hour) first.
    /// A game with zero hours has no cost per hour (dividing by zero), so it is left out rather than called free.
    /// </summary>
    public static IEnumerable<GameCost> WorstValue(this IEnumerable<Game> games)
    {
        ArgumentNullException.ThrowIfNull(games);

        return games
            .Where(g => g.HoursPlayed > 0)
            .Select(g => new GameCost(g, g.PricePaid / (decimal)g.HoursPlayed))
            .OrderByDescending(cost => cost.CostPerHour)
            .ThenBy(cost => cost.Game.Title, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The genre with the most abandoned games, or null if you never gave one up. A tie goes to the first alphabetically.</summary>
    public static string? MostAbandonedGenre(this IEnumerable<Game> games)
    {
        ArgumentNullException.ThrowIfNull(games);

        return games
            .Where(g => g.Status == Status.Abandoned)
            .GroupBy(g => g.Genre, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(genre => genre.Count())
            .ThenBy(genre => genre.Key, StringComparer.OrdinalIgnoreCase)
            .Select(genre => genre.Key)
            .FirstOrDefault();   // not First(): an empty library must answer, not throw
    }

    /// <summary>The highest-rated game you never finished. Unrated games are skipped: null means "haven't rated it", not zero.</summary>
    public static Game? HighestRatedUnfinished(this IEnumerable<Game> games)
    {
        ArgumentNullException.ThrowIfNull(games);

        return games
            .Where(g => g.Status != Status.Completed && g.Rating is not null)
            .OrderByDescending(g => g.Rating)
            .ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }
}