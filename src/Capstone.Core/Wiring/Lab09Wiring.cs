using Capstone.Core.Storage;
using Capstone.Core.ViewModels;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab09Wiring : ILab09Wiring
{
    public IItemStore CreateStore() => new GameLibrary();
    
    public IItem CreateSample(int seed) => new Lab02Wiring().CreateSample(seed);
    
    public ICatalogueViewModel CreateViewModel(IItemStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        
        return new CatalogueViewModel(store as GameLibrary
                                      ?? throw new ArgumentException($"Expected a {nameof(GameLibrary)}, got {store.GetType().Name}.", nameof(store)));
    }
}