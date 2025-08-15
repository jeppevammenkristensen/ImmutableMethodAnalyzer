// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Global

namespace ImmutableMethodAnalyzer.Sample;

// If you don't see warnings, build the Analyzers Project.

public class Examples
{
    public class MyCompanyClass // Try to apply quick fix using the IDE.
    {
    }

    public void ToStars()
    {
        var spaceship = new Spaceship();
        spaceship = spaceship.SetSpeed(300000000) // Invalid value, it should be highlighted.
        .SetSpeed(42);
    }
}