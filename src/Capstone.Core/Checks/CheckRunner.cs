using System.Reflection;
using SharpQuest.Contracts;

namespace Capstone.Core.Checks;

/// <summary>
/// A test runner: finds the methods carrying a marker attribute, runs each on a fresh instance,
/// and reports how each one ended. It works for any marker, not only [Check], because it only ever
/// asks "does this method carry the attribute I was given?".
/// </summary>
public static class CheckRunner
{
    // Public methods only, instance or static, including the ones inherited from a base class.
    private const BindingFlags PublicMethods = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    //Runs every public method of "fixture" that carries "marker".
    public static IReadOnlyList<CheckResult> Run(Type fixture, Type marker)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        RequireAttribute(marker);

        var results = new List<CheckResult>();

        foreach (var method in fixture.GetMethods(PublicMethods).Where(m => m.IsDefined(marker, inherit: true)))
        {
            // The try/catch is inside RunOne, so it wraps each check on its own:
            // one check failing never stops the others.
            results.Add(RunOne(fixture, method, marker));
        }

        return results;
    }

    //Runs "Run" for every non-abstract class of the assembly that has at least one such method.
    public static IReadOnlyList<CheckResult> RunAll(Assembly assembly, Type marker)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        RequireAttribute(marker);

        var results = new List<CheckResult>();

        foreach (var type in TypesOf(assembly))
        {
            if (!type.IsClass || type.IsAbstract)
                continue;   // an abstract class can't be created: the classes deriving from it run what it passes down

            if (type.GetMethods(PublicMethods).Any(m => m.IsDefined(marker, inherit: true)))
                results.AddRange(Run(type, marker));
        }

        return results;
    }

    private static void RequireAttribute(Type marker)
    {
        ArgumentNullException.ThrowIfNull(marker);

        if (!typeof(Attribute).IsAssignableFrom(marker))
            throw new ArgumentException($"{marker.Name} is not an attribute, so no method can carry it.", nameof(marker));
    }

    private static CheckResult RunOne(Type fixture, MethodInfo method, Type marker)
    {
        try
        {
            // 1. Skipped checks never run. The marker may have a public string Skip property, like [Fact(Skip = "...")].
            //    The marker's type isn't known at compile time, so the property is asked for by name.
            var attribute = method.GetCustomAttributes(marker, inherit: true).Cast<Attribute>().FirstOrDefault();
            var skip = marker.GetProperty("Skip", typeof(string))?.GetValue(attribute) as string;
            if (!string.IsNullOrEmpty(skip))
                return new CheckResult(fixture.Name, method.Name, CheckOutcome.Skipped, skip);

            // 2. A runner has nothing to pass as arguments.
            var parameterCount = method.GetParameters().Length;
            if (parameterCount > 0)
                return new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed,
                    $"{method.Name} takes {parameterCount} argument(s), and a runner has nothing to give it.");

            // 3. A fresh instance for every check, so one check can never leave a mess for the next.
            var instance = method.IsStatic ? null : Activator.CreateInstance(fixture);

            var returned = method.Invoke(instance, null);

            // 4. An async check hands back a Task that fails later: wait for it and look at how it ended.
            //    GetAwaiter().GetResult() rethrows the check's own exception, not an AggregateException.
            switch (returned)
            {
                case Task task:
                    task.GetAwaiter().GetResult();
                    break;
                case ValueTask valueTask:
                    valueTask.AsTask().GetAwaiter().GetResult();
                    break;
            }

            return new CheckResult(fixture.Name, method.Name, CheckOutcome.Passed, null);
        }
        catch (Exception ex)
        {
            // Invoke and CreateInstance wrap whatever was thrown inside, and a check can itself be doing
            // reflection, so unwrap for as long as there is a wrapper. The real reason is the innermost one.
            var reason = ex;
            while (reason is TargetInvocationException { InnerException: { } inner })
                reason = inner;

            var message = string.IsNullOrWhiteSpace(reason.Message) ? reason.GetType().Name : reason.Message;
            return new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed, message);
        }
    }

    private static IEnumerable<Type> TypesOf(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();   // the ones that did load
        }
    }
}