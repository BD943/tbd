namespace Capstone.Core.Checks;

/// <summary>
/// The smallest possible assertions. A check fails by throwing, and this is all Assert.Equal ever does:
/// compare, and throw with a message that says what was expected.
/// </summary>
public static class Expect
{
    public static void True(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{what}: expected \"{expected}\" but got \"{actual}\".");
    }
}
