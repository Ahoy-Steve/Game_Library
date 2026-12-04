using Capstone.Core.Json;
using Capstone.Core.Storage;
using Capstone.Core.Wiring;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SharpQuest.Contracts;

namespace Capstone.Api;

/// <summary>How the Lab 10 tests start your API. It lives here, not in Capstone.Core: HTTP is a front end.</summary>
public sealed class Lab10Wiring : ILab10Wiring
{
    public IItemStore CreateStore() => new GameLibrary();

    public IItem CreateSample(int seed) => new Lab02Wiring().CreateSample(seed);

    public IItemMapper CreateMapper() => new GameMapper();

    public IReadOnlyList<Type> KindTypes => new Lab04Wiring().KindTypes;

    public IItem CreateOfKind(int kindIndex, int seed) => new Lab04Wiring().CreateOfKind(kindIndex, seed);

    public void AddServices(IServiceCollection services) => services.AddCatalogue();

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapCatalogue();
}