using System.Threading.Tasks;
using Xunit;
using Verifier = Microsoft.CodeAnalysis.CSharp.Testing.XUnit.CodeFixVerifier<
    ImmutableMethodAnalyzer.ImmutableReturnAndUsageAnalyzer,
    ImmutableMethodAnalyzer.ImmutableUsageCodeFixProvider>;

namespace ImmutableMethodAnalyzer.Tests;

public class ImmutableUsageCodeFixProviderTests
{
    [Fact]
    public async Task DiscardedInvocation_WrapsWithVarUnderscore()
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
    }
}
";
        const string newText = @"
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
        var _ = f.SetX();
    }
}
";
        await Verifier.VerifyCodeFixAsync(text, newText);
    }
}
