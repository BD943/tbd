using Capstone.Core.Data;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

//Tells the Lab 11 tests how to open the music library's database.
public sealed class Lab11Wiring : ILab11Wiring
{
    // Same contract as Lab 02.
    public IItem CreateSample(int seed) => new Lab02Wiring().CreateSample(seed);

    // Same kinds as Lab 04.
    public IReadOnlyList<Type> KindTypes => new Lab04Wiring().KindTypes;

    public IItem CreateOfKind(int kindIndex, int seed) => new Lab04Wiring().CreateOfKind(kindIndex, seed);

    public IItemDatabase Open(string path) => TrackDatabase.Open(path);
}
