using System.Text.Json;
using System.Text.Json.Serialization;
using Capstone.Core.Model;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Json;

public static class LibraryFile
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
    
    
    public static async Task SaveAsync(IItemStore store, string path)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        
        var rows = store.All()
            .Select(item => item is Game game
                ? GameMapper.ToDto(game)
                : throw new ArgumentException($"This library only saves games, not {item.GetType().Name}.", nameof(store)))
            .ToList();

        var folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);

        var temp = path + ".tmp";
        try
        {
            await using (var stream = File.Create(temp))
            {
                await JsonSerializer.SerializeAsync(stream, rows, Options);
            } 

            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }
    }
    
    public static async Task<GameLibrary> LoadAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        
        if (!File.Exists(path))
            return new GameLibrary();

        var name = Path.GetFileName(path);

        List<GameDto?>? rows;
        try
        {
            await using var stream = File.OpenRead(path);
            rows = await JsonSerializer.DeserializeAsync<List<GameDto?>>(stream, Options);
        }
        catch (JsonException ex)  
        {
            throw new InvalidDataException($"'{name}' is not a game library file: {ex.Message}", ex);
        }

        if (rows is null)
            throw new InvalidDataException($"'{name}' holds no list of games.");

        var library = new GameLibrary();
        for (var i = 0; i < rows.Count; i++)
        {
            try
            {
                var game = rows[i] is { } row ? GameMapper.FromDto(row) : null;
                if (game is null)
                    throw new InvalidDataException($"Entry {i + 1} of '{name}' is not a valid game.");

                library.Add(game);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidDataException($"Entry {i + 1} of '{name}' can't be loaded: {ex.Message}", ex);
            }
        }

        return library;
    }
}