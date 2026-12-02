using Microsoft.CodeAnalysis.CSharp;
using Slopwatch.Baseline;
using Slopwatch.Detection;
using Slopwatch.Detection.Rules;
using Xunit;

namespace Slopwatch.Tests.Detection;

/// <summary>
/// Tests for SW021 - Dynamic Keyword Ban
/// </summary>
public class DynamicKeywordRuleTests
{
    private readonly DynamicKeywordRule _rule = new();

    [Fact]
    public void Test_DetectsDynamicParameter()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void Process(dynamic input)
    {
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Contains("dynamic", result.Message);
        Assert.Equal(DetectionSeverity.Error, result.Severity);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicReturnType()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public dynamic GetValue()
    {
        return 42;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicLocalVariable()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void Run()
    {
        dynamic value = 42;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(6, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicField()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    private dynamic _value;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicProperty()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public dynamic Value { get; set; }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicGenericTypeArgument()
    {
        // Arrange
        const string code = @"
using System.Collections.Generic;
public class TestClass
{
    public List<dynamic> Values { get; set; } = new();
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(5, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicCast()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void Run(object input)
    {
        var value = (dynamic)input;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(6, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsAsDynamic()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void Run(object input)
    {
        var value = input as dynamic;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(6, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicArrayElementType()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void Run()
    {
        dynamic[] values = new dynamic[1];
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.Equal("SW021", r.RuleId));
    }

    [Fact]
    public void Test_DoesNotFlagObjectOrVar()
    {
        // Arrange
        const string code = @"
using System.Collections.Generic;
public class TestClass
{
    public object GetValue(object input)
    {
        var value = input;
        List<object> items = new();
        return value;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_DoesNotFlagIdentifierNamedDynamic()
    {
        // Arrange - 'dynamic' used as a variable name, not a type
        const string code = @"
public class TestClass
{
    public void Run()
    {
        var dynamic = 42;
        var text = dynamic.ToString();
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_RespectsLineScope()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void First(dynamic a)
    {
    }

    public void Second(dynamic b)
    {
    }
}";
        var context = CreateTestContextWithLineScope(code, addedLines: new[] { 4 });

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_RespectsSuppressionAttribute()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    [SlopwatchSuppress(""SW021"", ""COM interop requires late-bound dispatch here"", ""Interop"")]
    public void Run(dynamic comObject)
    {
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_SuppressionRequiresJustification()
    {
        // Arrange - justification too short, so the suppression is invalid
        const string code = @"
public class TestClass
{
    [SlopwatchSuppress(""SW021"", ""too short"")]
    public void Run(dynamic comObject)
    {
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
    }

    [Fact]
    public void Test_DetectsDynamicInTestFile()
    {
        // Arrange - the ban applies to test code too
        const string code = @"
using Xunit;
public class TestClass
{
    [Fact]
    public void TestMethod()
    {
        dynamic value = 42;
        Assert.NotNull(value);
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
    }

    [Fact]
    public void Test_DetectsDynamicInGenericConstraint()
    {
        // Arrange
        const string code = @"
public class TestClass<T> where T : dynamic
{
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(2, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicInIsPattern()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void Run(object input)
    {
        if (input is dynamic d)
        {
        }
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(6, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicInIsTypeCheck()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public bool Run(object input)
    {
        return input is dynamic;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(6, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicInSwitchPattern()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public int Run(object input)
    {
        return input switch
        {
            dynamic d => 1,
            _ => 2
        };
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(8, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicUsingAlias()
    {
        // Arrange
        const string code = @"
using D = dynamic;
public class TestClass
{
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(2, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicIndexerReturnType()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public dynamic this[int index] => null;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicInFunctionPointer()
    {
        // Arrange
        const string code = @"
public unsafe class TestClass
{
    public delegate*<dynamic, void> Pointer;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicEventType()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public event dynamic? Changed;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(4, result.LineNumber);
    }

    [Fact]
    public void Test_DetectsDynamicInTopLevelStatement()
    {
        // Arrange - top-level statements have no enclosing declaration
        const string code = @"
dynamic value = 42;
System.Console.WriteLine(value);
";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(2, result.LineNumber);
    }

    [Fact]
    public void Test_TopLevelSnippetsAreDistinct()
    {
        // Arrange - two top-level dynamics must not share a baseline hash
        const string code = @"
dynamic first = 1;
dynamic second = 2;
";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.NotEqual(results[0].BaselineIdentity, results[1].BaselineIdentity);
    }

    [Fact]
    public void Test_SameDeclarationSnippetsAreDistinct()
    {
        // Arrange - two dynamics in one signature must not share a baseline hash
        const string code = @"
public class TestClass
{
    public dynamic Convert(dynamic input) => input;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.NotEqual(results[0].BaselineIdentity, results[1].BaselineIdentity);
    }

    [Fact]
    public void Test_SuppressionOnConstructor()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    [SlopwatchSuppress(""SW021"", ""COM interop requires late-bound dispatch here"", ""Interop"")]
    public TestClass(dynamic comObject)
    {
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_SuppressionOnDelegate()
    {
        // Arrange
        const string code = @"
[SlopwatchSuppress(""SW021"", ""COM interop requires late-bound dispatch here"", ""Interop"")]
public delegate dynamic Handler(dynamic input);
";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_SuppressionOnIndexer()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    [SlopwatchSuppress(""SW021"", ""COM interop requires late-bound dispatch here"", ""Interop"")]
    public dynamic this[int index] => null!;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_DetectsDynamicLambdaReturnType()
    {
        // Arrange
        const string code = @"
public class TestClass
{
    public void Run()
    {
        var factory = static dynamic () => null;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(6, result.LineNumber);
    }

    [Fact]
    public void Test_DoesNotFlagNameofDynamic()
    {
        // Arrange - nameof produces a string, not a dynamic-typed slot
        const string code = @"
public class TestClass
{
    public string Run()
    {
        return nameof(dynamic);
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_DoesNotFlagDynamicInAttributeArgument()
    {
        // Arrange - attribute arguments are metadata, not runtime type slots
        const string code = @"
public class TestClass
{
    [System.Obsolete(nameof(dynamic))]
    public void Run()
    {
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_IdenticalStatementsInDifferentMethodsHaveDistinctSnippets()
    {
        // Arrange - same statement text in two methods must not share a baseline hash
        const string code = @"
public class TestClass
{
    public void A()
    {
        dynamic x = 1;
    }

    public void B()
    {
        dynamic x = 1;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.NotEqual(results[0].BaselineIdentity, results[1].BaselineIdentity);
    }

    [Fact]
    public void Test_OrdinalsAreStableUnderLineScope()
    {
        // Arrange - ordinals must not shift when only one line is in scope
        const string code = @"
public class TestClass
{
    public dynamic Convert(
        dynamic input) => input;
}";
        var fullContext = CreateTestContext(code);
        var scopedContext = CreateTestContextWithLineScope(code, addedLines: new[] { 5 });

        // Act
        var fullResults = RunRule(fullContext);
        var scopedResults = RunRule(scopedContext);

        // Assert - the parameter is occurrence 2 of 2 in both modes
        var fullParam = fullResults.Single(r => r.LineNumber == 5);
        var scopedParam = Assert.Single(scopedResults);
        Assert.Equal(fullParam.BaselineIdentity, scopedParam.BaselineIdentity);
        Assert.Contains("occurrence 2 of 2", scopedParam.CodeSnippet);
    }

    [Fact]
    public void Test_DoesNotFlagQualifiedNameDynamic()
    {
        // Arrange - `N.dynamic` refers to a named type, not the builtin keyword
        const string code = @"
public class TestClass
{
    public N.dynamic Value;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_DoesNotFlagGlobalQualifiedDynamic()
    {
        // Arrange - `global::dynamic` refers to a named type, not the builtin keyword
        const string code = @"
public class TestClass
{
    public global::dynamic Value;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_OverloadsProduceDistinctSnippets()
    {
        // Arrange - overloads with identical bodies must not share a baseline hash
        const string code = @"
public class TestClass
{
    public void M()
    {
        dynamic x = 1;
    }

    public void M(int arg)
    {
        dynamic x = 1;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.NotEqual(results[0].BaselineIdentity, results[1].BaselineIdentity);
    }

    [Fact]
    public void Test_SameNamedMembersInDifferentTypesProduceDistinctSnippets()
    {
        // Arrange
        const string code = @"
public class A
{
    public void M()
    {
        dynamic x = 1;
    }
}

public class B
{
    public void M()
    {
        dynamic x = 1;
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.NotEqual(results[0].BaselineIdentity, results[1].BaselineIdentity);
    }

    [Fact]
    public void Test_BaselineDoesNotAbsorbNewOverload()
    {
        // Arrange - baseline the single-overload version, then add an overload
        const string before = @"
public class TestClass
{
    public void M()
    {
        dynamic x = 1;
    }
}";
        const string after = @"
public class TestClass
{
    public void M()
    {
        dynamic x = 1;
    }

    public void M(int arg)
    {
        dynamic x = 1;
    }
}";

        var baseline = Slopwatch.Baseline.BaselineFile.Create(
            RunRule(CreateTestContext(before)), "/test");

        // Act
        var newFindings = RunRule(CreateTestContext(after))
            .Where(r => !baseline.IsBaselined(r, "/test"))
            .ToList();

        // Assert - the newly added overload must still be reported
        var finding = Assert.Single(newFindings);
        Assert.Equal("SW021", finding.RuleId);
    }

    [Fact]
    public void Test_SiblingBlocksProduceDistinctSnippets()
    {
        // Arrange - identical statements in sibling if/else blocks must not share a hash
        const string code = @"
public class TestClass
{
    public void Foo(bool condition)
    {
        if (condition)
        {
            dynamic value = 1;
        }
        else
        {
            dynamic value = 1;
        }
    }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.NotEqual(results[0].BaselineIdentity, results[1].BaselineIdentity);
    }

    [Fact]
    public void Test_BaselineDoesNotAbsorbNewSiblingBlock()
    {
        // Arrange - baseline the if-branch, then add an else-branch with the same statement
        const string before = @"
public class TestClass
{
    public void Foo(bool condition)
    {
        if (condition)
        {
            dynamic value = 1;
        }
    }
}";
        const string after = @"
public class TestClass
{
    public void Foo(bool condition)
    {
        if (condition)
        {
            dynamic value = 1;
        }
        else
        {
            dynamic value = 1;
        }
    }
}";

        var baseline = Slopwatch.Baseline.BaselineFile.Create(
            RunRule(CreateTestContext(before)), "/test");

        // Act
        var newFindings = RunRule(CreateTestContext(after))
            .Where(r => !baseline.IsBaselined(r, "/test"))
            .ToList();

        // Assert - the newly added else-branch must still be reported
        var finding = Assert.Single(newFindings);
        Assert.Equal("SW021", finding.RuleId);
    }

    [Fact]
    public void Test_DoesNotFlagNamespaceImportNamedDynamic()
    {
        // Arrange - `using dynamic;` imports a namespace named `dynamic`, not a type slot
        const string code = @"
using dynamic;

namespace dynamic
{
    public class X { }
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_DoesNotFlagStaticImportNamedDynamic()
    {
        // Arrange - `using static dynamic;` imports a type named `dynamic`, not a type slot
        const string code = @"
using static dynamic;

public class dynamic
{
    public static int Field;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_DoesNotFlagAliasNamedDynamic()
    {
        // Arrange - `using dynamic = System.String;` names the alias, not a type slot
        const string code = @"
using dynamic = System.String;
";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void Test_FlagsDynamicTypeArgumentInUsingAlias()
    {
        // Arrange - the alias target is a real type slot even though it sits in a using
        const string code = @"
using D = System.Collections.Generic.List<dynamic>;

public class TestClass
{
    public D Values = new();
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(2, result.LineNumber);
    }

    [Fact]
    public void Test_FlagsDynamicSlotAdjacentToNamespaceImport()
    {
        // Arrange - the import is excluded but a genuine slot in the same file is not
        const string code = @"
using dynamic;

namespace dynamic
{
    public class X { }
}

public class TestClass
{
    public dynamic Value = 1;
}";
        var context = CreateTestContext(code);

        // Act
        var results = RunRule(context);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("SW021", result.RuleId);
        Assert.Equal(11, result.LineNumber);
    }

    #region Display Snippet vs Baseline Identity

    [Fact]
    public void Test_CodeSnippetDoesNotLeakStructuralPath()
    {
        // The structural path + sibling fingerprint is a baseline hash input, not display text.
        // Every other rule keeps it in DetectionResult.Identity; SW021 must too, otherwise the
        // JSON `codeSnippet` field and console `Code:` line show Roslyn node paths and SHA-256
        // fingerprints to the user.
        const string code = @"
namespace Billing;

public sealed class RenewalDateConverter() : ValueConverter<dynamic, DateTimeOffset>(
    v => v.Value,
    v => v);";
        var result = Assert.Single(RunRule(CreateTestContext(code)));

        Assert.NotNull(result.CodeSnippet);
        Assert.StartsWith("public sealed class RenewalDateConverter()", result.CodeSnippet);
        Assert.DoesNotContain("CompilationUnit", result.CodeSnippet);
        Assert.DoesNotContain("IdentifierName", result.CodeSnippet);

        Assert.NotNull(result.Identity);
        Assert.Contains("CompilationUnit", result.Identity);
        Assert.NotEqual(result.CodeSnippet, result.Identity);
    }

    [Fact]
    public void Test_BaselineIdentityUnchangedFromV050()
    {
        // Hash written by `slopwatch init` (v0.5.0) for this exact file at src/TestFile.cs.
        // Separating display text from identity must not invalidate existing SW021 baselines.
        const string code = "public class TestClass\n{\n    public void Process(dynamic input)\n    {\n    }\n}\n";
        var result = Assert.Single(RunRule(CreateTestContext(code)));

        Assert.Equal(
            "94217e8a5068556b",
            BaselineEntry.ComputeStructuralHash(result.RuleId, "src/TestFile.cs", result.BaselineIdentity));
    }

    #endregion

    #region Helper Methods

    private DetectionContext CreateTestContext(string code)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        return new DetectionContext(
            FilePath: "/test/TestFile.cs",
            FileName: "TestFile.cs",
            Content: code,
            SyntaxTree: syntaxTree,
            IsTestFile: true
        );
    }

    private DetectionContext CreateTestContextWithLineScope(string code, int[]? addedLines = null, int[]? modifiedLines = null)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        return new DetectionContext(
            FilePath: "/test/TestFile.cs",
            FileName: "TestFile.cs",
            Content: code,
            SyntaxTree: syntaxTree,
            IsTestFile: true,
            AddedLines: addedLines != null ? new HashSet<int>(addedLines) : null,
            ModifiedLines: modifiedLines != null ? new HashSet<int>(modifiedLines) : null
        );
    }

    private List<DetectionResult> RunRule(DetectionContext context)
    {
        var results = new List<DetectionResult>();
        var enumerable = _rule.AnalyzeAsync(context);

        var enumerator = enumerable.GetAsyncEnumerator();
        try
        {
            while (enumerator.MoveNextAsync().AsTask().Result)
            {
                results.Add(enumerator.Current);
            }
        }
        finally
        {
            enumerator.DisposeAsync().AsTask().Wait();
        }

        return results;
    }

    #endregion
}
