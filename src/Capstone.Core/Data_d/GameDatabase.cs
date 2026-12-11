using Capstone.Core.Data_d;
using Capstone.Core.Model;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SharpQuest.Contracts;

namespace Capstone.Core.Data_d;

/// <summary>
/// Your store, kept in a SQLite file. Same rules as Lab 02's: insertion order, a duplicate Id refused, null refused,
/// All() a snapshot. Now it also survives closing the program. The relationship: developers (groups) and games.
/// </summary>
public sealed class GameDatabase : IItemDatabase
{
    private readonly string _connectionString;
    private bool _disposed;

    private GameDatabase(string connectionString) => _connectionString = connectionString;

    /// <summary>
    /// Opens the file, creating it and any folder on the way, and brings it up to date with every migration it hasn't had.
    /// Migrate(), never EnsureCreated(): one can change a database next week, the other can only build one once.
    /// </summary>
    public static GameDatabase Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        var folder = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);   // SQLite creates the file, not the folders on the way to it

        var database = new GameDatabase(new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Pooling = false,        // or the file stays locked after the store is closed
            ForeignKeys = true,     // the relationship is enforced by the database, not just described in C#
        }.ToString());

        try
        {
            using var db = database.Connect();
            db.Database.Migrate();
        }
        catch (Exception ex) when (IsNotADatabase(ex))
        {
            // The same rule as Lab 08: corrupt is not the same as missing. Say it in the contract's terms.
            throw new InvalidDataException($"'{Path.GetFileName(path)}' is not a SQLite database: {ex.Message}", ex);
        }

        return database;
    }

    // One DbContext per call: open, do the work, SaveChanges, close. Nothing reaches the file until SaveChanges().
    private CapstoneDb Connect()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return new CapstoneDb(new DbContextOptionsBuilder<CapstoneDb>().UseSqlite(_connectionString).Options);
    }

    // Every call opens and closes its own connection, so there is nothing left open to close here.
    public void Dispose() => _disposed = true;

    // ---- IItemStore --------------------------------------------------------------------------

    public int Count
    {
        get
        {
            using var db = Connect();
            return db.Games.Count();   // COUNT(*), counted where the data is
        }
    }

    public void Add(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item is not Game game)
            throw new ArgumentException($"This database only holds games, not {item.GetType().Name}.", nameof(item));

        using var db = Connect();

        // Lab 02's exception, not EF Core's: check first, so a duplicate is an ArgumentException and not a DbUpdateException.
        if (db.Games.Any(g => g.Id == game.Id))
            throw new ArgumentException($"A game with Id '{game.Id}' is already in the library.", nameof(item));

        db.Games.Add(GameRow.From(game));
        try
        {
            db.SaveChanges();   // or nothing reaches the file
        }
        catch (DbUpdateException ex) when (IsConstraintViolation(ex))   // two writers at once: the other one won
        {
            throw new ArgumentException($"A game with Id '{game.Id}' is already in the library.", nameof(item), ex);
        }
    }

    public IItem? FindById(string id)
    {
        if (id is null) return null;

        using var db = Connect();
        // On a DbSet, Where and FirstOrDefault become SQL: WHERE Id = @id. Not a ToList() first.
        var row = db.Games.AsNoTracking().FirstOrDefault(g => g.Id == id);
        return row?.ToGame();
    }

    public IReadOnlyList<IItem> All()
    {
        using var db = Connect();
        // ORDER BY: a table has no order, so without it the order is luck. ToList() AFTER the sort, once.
        var rows = db.Games.AsNoTracking().OrderBy(g => g.Position).ToList();
        return Materialize(rows);   // a new list every time: a snapshot
    }

    public bool Remove(string id)
    {
        if (id is null) return false;

        using var db = Connect();
        var row = db.Games.FirstOrDefault(g => g.Id == id);
        if (row is null) return false;

        db.Games.Remove(row);   // its group membership is its own foreign key column, so it goes with the row
        db.SaveChanges();
        return true;
    }

    // ---- IItemDatabase: the groups (developers) -----------------------------------------------

    public IReadOnlyList<string> Groups()
    {
        using var db = Connect();
        return db.Developers.AsNoTracking().OrderBy(d => d.Position).Select(d => d.Name).ToList();
    }

    public void AddGroup(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        using var db = Connect();
        if (db.Developers.Any(d => d.Name == name))   // exactly, case-sensitive
            throw new ArgumentException($"There is already a group called '{name}'.", nameof(name));

        db.Developers.Add(new DeveloperRow { Name = name });
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (IsConstraintViolation(ex))   // the unique index caught a race
        {
            throw new ArgumentException($"There is already a group called '{name}'.", nameof(name), ex);
        }
    }

    public bool RemoveGroup(string name)
    {
        using var db = Connect();
        var developer = db.Developers.FirstOrDefault(d => d.Name == name);
        if (developer is null) return false;

        // The games stay. The foreign key says ON DELETE SET NULL, so the database empties their key by itself.
        db.Developers.Remove(developer);
        db.SaveChanges();
        return true;
    }

    public void Assign(string itemId, string group)
    {
        using var db = Connect();

        // A typo must not quietly create a new group, or an assignment to nothing.
        var developer = db.Developers.FirstOrDefault(d => d.Name == group)
                        ?? throw new ArgumentException($"There is no group called '{group}'.", nameof(group));
        var game = db.Games.FirstOrDefault(g => g.Id == itemId)
                   ?? throw new ArgumentException($"There is no item with Id '{itemId}'.", nameof(itemId));

        // One key column, so one group at a time: assigning again simply replaces it. (A link table would make it many-to-many.)
        game.DeveloperPosition = developer.Position;
        db.SaveChanges();
    }

    public string? GroupOf(string itemId)
    {
        using var db = Connect();
        return db.Games
            .Where(g => g.Id == itemId)
            .Select(g => g.Developer == null ? null : g.Developer.Name)
            .FirstOrDefault();   // null: in no group, or no such item
    }

    public IReadOnlyList<IItem> ItemsIn(string group)
    {
        if (group is null) return [];

        using var db = Connect();
        var rows = db.Games.AsNoTracking()
            .Where(g => g.Developer != null && g.Developer.Name == group)
            .OrderBy(g => g.Position)   // the same column All() sorts by
            .ToList();
        return Materialize(rows);
    }

    // ---- helpers -----------------------------------------------------------------------------

    private static List<IItem> Materialize(List<GameRow> rows) => rows.Select(row => (IItem)row.ToGame()).ToList();

    private static bool IsConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteErrorCode: 19 };   // SQLITE_CONSTRAINT

    private static bool IsNotADatabase(Exception ex)
    {
        for (Exception? e = ex; e is not null; e = e.InnerException)
        {
            if (e is SqliteException { SqliteErrorCode: 26 or 11 })   // SQLITE_NOTADB, SQLITE_CORRUPT
                return true;
        }

        return false;
    }
}