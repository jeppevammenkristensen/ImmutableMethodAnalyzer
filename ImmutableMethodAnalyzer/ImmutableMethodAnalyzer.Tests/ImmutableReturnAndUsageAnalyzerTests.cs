using System.Threading.Tasks;
using Xunit;
using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.XUnit.AnalyzerVerifier<
    ImmutableMethodAnalyzer.ImmutableReturnAndUsageAnalyzer>;

namespace ImmutableMethodAnalyzer.Tests;

public class ImmutableReturnAndUsageAnalyzerTests
{
    [Fact]
    public async Task MethodWithImmutableMethod_ReturnsWrongType_ReportsIM0001()
    {
        const string text = @"
using System;
class ImmutableMethodAttribute : Attribute {}

class Foo
{
    [ImmutableMethod]
    public {|IM0001:int|} SetX() => 42;
}
";
        await Verifier.VerifyAnalyzerAsync(text);
    }

    [Fact]
    public async Task CallingImmutableMethod_DiscardingResult_ReportsIM0002()
    {
        const string text = @"
using System;
class ImmutableMethodAttribute : Attribute {}

class Foo
{
    [ImmutableMethod]
    public Foo SetX() => this;
}

class C
{
    void M()
    {
        var f = new Foo();
        {|IM0002:f.SetX()|};
        var g = f.SetX();
    }
}
";
        await Verifier.VerifyAnalyzerAsync(text);
    }

    [Fact]
    public async Task CallingImmutableMethod_UsingResult_NoDiagnostic()
    {
        const string text = @"
using System;
class ImmutableMethodAttribute : Attribute {}

class Foo
{
    [ImmutableMethod]
    public Foo SetX() => this;
}

class C
{
    Foo M()
    {
        var f = new Foo();
        var g = f.SetX();
        return g.SetX();
    }
}
";
        await Verifier.VerifyAnalyzerAsync(text);
    }
}
