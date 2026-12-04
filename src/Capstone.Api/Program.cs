using Capstone.Api;
using Capstone.Core.Json;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCatalogue();

var app = builder.Build();
app.MapCatalogue();

var seedFile = Path.Combine(AppContext.BaseDirectory, "data", "games.json");
if (File.Exists(seedFile) && app.Services.GetRequiredService<IItemStore>() is GameLibrary library)
    await GameSeed.FillAsync(library, seedFile, message => app.Logger.LogWarning("games.json: {Message}", message));

app.Run();