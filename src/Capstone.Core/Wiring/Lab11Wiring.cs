using Capstone.Core.Data_d;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab11Wiring : ILab11Wiring
{
    // Samples and kinds are the ones from Labs 02 and 04, so we ask those wirings rather than copy their tables.
    public IItem CreateSample(int seed) => new Lab02Wiring().CreateSample(seed);

    public IReadOnlyList<Type> KindTypes => new Lab04Wiring().KindTypes;

    public IItem CreateOfKind(int kindIndex, int seed) => new Lab04Wiring().CreateOfKind(kindIndex, seed);

    public IItemDatabase Open(string path) => GameDatabase.Open(path);
}
