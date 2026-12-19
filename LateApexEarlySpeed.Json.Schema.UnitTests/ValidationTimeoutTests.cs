using System.Diagnostics;
using LateApexEarlySpeed.Json.Schema.Common;
using Xunit;

namespace LateApexEarlySpeed.Json.Schema.UnitTests;

/// <summary>
/// Tests for <see cref="JsonSchemaOptions.ValidationTimeout"/>, using a recursive union whose 'oneOf' branches all
/// recurse into 'children'. When 'children' comes before the 'kind' discriminator in the instance, every branch
/// validates the whole subtree again, so validation time grows as branches ^ depth (see issue #104).
/// </summary>
public class ValidationTimeoutTests
{
    private const string RecursiveOneOfSchema = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "$ref": "#/$defs/node",
          "$defs": {
            "node": { "oneOf": [{ "$ref": "#/$defs/a" }, { "$ref": "#/$defs/b" }, { "$ref": "#/$defs/c" }] },
            "a": { "type": "object", "required": ["kind"], "properties": { "kind": { "const": "a" }, "children": { "type": "array", "items": { "$ref": "#/$defs/node" } } } },
            "b": { "type": "object", "required": ["kind"], "properties": { "kind": { "const": "b" }, "children": { "type": "array", "items": { "$ref": "#/$defs/node" } } } },
            "c": { "type": "object", "required": ["kind"], "properties": { "kind": { "const": "c" }, "children": { "type": "array", "items": { "$ref": "#/$defs/node" } } } }
          }
        }
        """;

    /// <summary>Without a timeout, this depth runs for several minutes when 'children' comes before 'kind'.</summary>
    private const int DeepNesting = 16;

    [Fact]
    public void Validate_ChildrenBeforeKind_DeepInstance_ThrowsValidationTimeoutException()
    {
        var jsonValidator = new JsonValidator(RecursiveOneOfSchema);
        TimeSpan timeout = TimeSpan.FromMilliseconds(100);
        string instance = CreateNestedInstance(DeepNesting, kindFirst: false);

        Stopwatch stopwatch = Stopwatch.StartNew();
        ValidationTimeoutException exception = Assert.Throws<ValidationTimeoutException>(
            () => jsonValidator.Validate(instance, new JsonSchemaOptions { ValidationTimeout = timeout }));
        stopwatch.Stop();

        Assert.Equal(timeout, exception.ValidationTimeout);

        // The timeout must stop the work early rather than be reported once validation completes.
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10), $"Validation stopped after {stopwatch.Elapsed}.");
    }

    [Fact]
    public void Validate_DefaultOptions_ShallowInstance_IsValid()
    {
        var jsonValidator = new JsonValidator(RecursiveOneOfSchema);

        ValidationResult validationResult = jsonValidator.Validate(CreateNestedInstance(3, kindFirst: false));

        Assert.True(validationResult.IsValid);
    }

    [Fact]
    public void Validate_KindBeforeChildren_DeepInstance_IsValidWithinShortTimeout()
    {
        var jsonValidator = new JsonValidator(RecursiveOneOfSchema);

        ValidationResult validationResult = jsonValidator.Validate(
            CreateNestedInstance(30, kindFirst: true),
            new JsonSchemaOptions { ValidationTimeout = TimeSpan.FromSeconds(2) });

        Assert.True(validationResult.IsValid);
    }

    [Fact]
    public void ValidationTimeout_DefaultsToInfinite()
    {
        Assert.Equal(JsonValidator.InfiniteValidationTimeout, new JsonSchemaOptions().ValidationTimeout);
    }

    /// <summary>
    /// Builds a single chain of <paramref name="depth"/> nodes around a leaf, for example for depth 2:
    /// {"children":[{"children":[{"kind":"a"}],"kind":"a"}],"kind":"a"} when <paramref name="kindFirst"/> is false.
    /// </summary>
    private static string CreateNestedInstance(int depth, bool kindFirst)
    {
        string node = """{"kind":"a"}""";
        for (int i = 0; i < depth; i++)
        {
            node = kindFirst
                ? $$"""{"kind":"a","children":[{{node}}]}"""
                : $$"""{"children":[{{node}}],"kind":"a"}""";
        }

        return node;
    }
}
