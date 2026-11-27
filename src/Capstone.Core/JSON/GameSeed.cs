using System.Text.Json;
using Capstone.Core.Model;
using Capstone.Core.Storage;

namespace Capstone.Core.Json;


public static class GameSeed
{
    public static async Task FillAsync(GameLibrary library, string path, Action<string>? report = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // No ConfigureAwait(false) on purpose: when a window starts this, the Adds below must run back on the UI thread.
        var text = await File.ReadAllTextAsync(path);

        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException($"'{Path.GetFileName(path)}' should hold a list of games.");

            var mapper = new GameMapper();
            foreach (var element in doc.RootElement.EnumerateArray())
            {
                if (mapper.FromJson(element.GetRawText()) is not Game game)
                    report?.Invoke($"skipped invalid entry: {element.GetRawText()}");
                else if (library.FindById(game.Id) is not null)
                    report?.Invoke($"skipped duplicate Id: {game.Id}");
                else
                    library.Add(game);
            }
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"'{Path.GetFileName(path)}' is not valid JSON: {ex.Message}", ex);
        }
    }
}