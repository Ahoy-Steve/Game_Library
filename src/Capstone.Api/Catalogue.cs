using System.Text.Json.Serialization;
using Capstone.Core.Json;
using Capstone.Core.Model;
using Capstone.Core.Storage;
using Microsoft.AspNetCore.Http.HttpResults;
using SharpQuest.Contracts;

namespace Capstone.Api;

/// <summary>
/// The four endpoints and what they need from the container.
/// Program.cs calls these two methods, and so does Lab10Wiring: the tests start the app you run.
/// </summary>
public static class CatalogueExtensions
{
    /// <summary>What goes in the container: the store, once, for the life of the application.</summary>
    public static IServiceCollection AddCatalogue(this IServiceCollection services)
    {
        // Singleton: an in-memory store has to outlive the requests that use it. Transient or Scoped would hand
        // every request its own empty store. Registered as the interface, so something else can be put in its place.
        services.AddSingleton<IItemStore, GameLibrary>();

        // The Lab 08 DTO is the JSON on the wire, and it says "Backlog", not 0.
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });

        return services;
    }

    /// <summary>Reading is public. Changing needs the key.</summary>
    public static IEndpointRouteBuilder MapCatalogue(this IEndpointRouteBuilder endpoints)
    {
        var items = endpoints.MapGroup(ApiConventions.ItemsRoute);

        items.MapGet("/", CatalogueEndpoints.ListAll);
        items.MapGet("/{id}", CatalogueEndpoints.GetOne);
        items.MapPost("/", CatalogueEndpoints.Add).AddEndpointFilter<ApiKeyFilter>();
        items.MapDelete("/{id}", CatalogueEndpoints.Remove).AddEndpointFilter<ApiKeyFilter>();

        return endpoints;
    }
}

/// <summary>
/// The status code is the answer; the body is the detail. A 4xx says "you asked badly", a 5xx says "I broke",
/// and nothing a client sends should ever be the second.
/// </summary>
public static class CatalogueEndpoints
{
    // The store comes from the container: it is a parameter, nobody here says `new`.
    // The DTO goes out, never the domain object: declared as IItem it would write an Id and a name and nothing else.

    public static Ok<List<GameDto>> ListAll(IItemStore store) =>
        TypedResults.Ok(store.All().OfType<Game>().Select(GameMapper.ToDto).ToList());

    public static Results<Ok<GameDto>, NotFound> GetOne(string id, IItemStore store) =>
        store.FindById(id) is Game game
            ? TypedResults.Ok(GameMapper.ToDto(game))
            : TypedResults.NotFound();
    
    public static Results<Created<GameDto>, BadRequest<string>, Conflict<string>> Add(GameDto dto, IItemStore store)
    {
        if (GameMapper.FromDto(dto) is not { } game)
            return TypedResults.BadRequest("That is not a valid game: it needs at least an id, a title, a developer, a platform, a genre, a release year, a status, hours played and a price.");

        if (store.FindById(game.Id) is not null)
            return TypedResults.Conflict($"There is already an entry with id '{game.Id}'.");

        try
        {
            store.Add(game);
        }
        catch (ArgumentException) 
        {
            return TypedResults.Conflict($"There is already an entry with id '{game.Id}'.");
        }

        return TypedResults.Created($"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(game.Id)}", GameMapper.ToDto(game));
    }
    
    public static Results<NoContent, NotFound> Remove(string id, IItemStore store) =>
        store.Remove(id) ? TypedResults.NoContent() : TypedResults.NotFound();
}
