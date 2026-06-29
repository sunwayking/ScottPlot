using NUnit.Framework;

namespace ScottPlotTests;

internal static class NUnitCompatibility
{
    public static void AssertMultiple(Action action) => Assert.Multiple(action);

    public static TException? AssertThrows<TException>(Action action)
        where TException : Exception
    {
        return Assert.Throws<TException>(action);
    }
}
