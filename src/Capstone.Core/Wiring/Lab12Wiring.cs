using System.Reflection;
using Capstone.Core.Checks;
using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

//Tells the Lab 12 tests where the attributes are and how to call the reflection code.
public sealed class Lab12Wiring : ILab12Wiring
{
    //Part 1: the label attribute and the feature it drives

    public Type LabelAttribute => typeof(ShowAttribute);

    // Same kinds as Lab 04.
    public IReadOnlyList<Type> KindTypes => new Lab04Wiring().KindTypes;

    public IItem CreateOfKind(int kindIndex, int seed) => new Lab04Wiring().CreateOfKind(kindIndex, seed);

    public IReadOnlyList<DetailRow> Describe(object item) => ItemDescriber.Describe(item);

    //Part 2: the runner

    // Written with its namespace: inside this class, the bare name CheckAttribute means this property.
    public Type CheckAttribute => typeof(Capstone.Core.Checks.CheckAttribute);

    public IReadOnlyList<CheckResult> Run(Type fixture, Type marker) => CheckRunner.Run(fixture, marker);

    public IReadOnlyList<CheckResult> RunAll(Assembly assembly, Type marker) => CheckRunner.RunAll(assembly, marker);
}