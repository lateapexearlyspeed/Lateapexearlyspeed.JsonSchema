using System.Collections;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using LateApexEarlySpeed.Json.Schema.Common.interfaces;
using LateApexEarlySpeed.Json.Schema.JSchema.interfaces;

namespace LateApexEarlySpeed.Json.Schema.Common;

public class JsonSchemaOptions
{
    internal JsonValidator? JsonValidator { get; set; }
    internal SchemaRecursionRecorder SchemaRecursionRecorder { get; } = new();
    internal bool InUnevaluatedPropertiesScope { get; private set; }
    internal bool InUnevaluatedItemsScope { get; private set; }
    public ValidationPathStack ValidationPathStack { get; } = new();

    internal ColdSchemaOptions? ColdOptions { get; set; }

    /// <summary>
    /// Gets or sets a value that defines whether JSON schema validates with 'format' keyword.
    /// </summary>
    /// <returns>true if JSON schema should validate with 'format' keyword; otherwise, false. The default is true.</returns>
    public bool ValidateFormat { get; set; } = true;

    /// <summary>
    /// Gets or sets a value that specifies how long a pattern matching method should attempt a match before it times out.
    /// </summary>
    /// <returns>A time-out interval, or <see cref="System.Text.RegularExpressions.Regex.InfiniteMatchTimeout"/> to indicate that the pattern matching method should not time out. The default is <see cref="RegexFactory.DefaultMatchTimeout"/>.</returns>
    public TimeSpan RegexMatchTimeout { get; set; } = RegexFactory.DefaultMatchTimeout;

    private readonly int _validationStartTickCount;

    private int _validationTimeoutMilliseconds = Timeout.Infinite;

    /// <summary>
    /// Gets or sets a value that specifies how long a validation method should run before it times out.
    /// </summary>
    /// <returns>A time-out interval, or <see cref="Schema.JsonValidator.InfiniteValidationTimeout"/> to indicate that the validation method should not time out. The default is <see cref="Schema.JsonValidator.InfiniteValidationTimeout"/>.</returns>
    public TimeSpan ValidationTimeout
    {
        get => _validationTimeoutMilliseconds == Timeout.Infinite ? JsonValidator.InfiniteValidationTimeout : TimeSpan.FromMilliseconds(_validationTimeoutMilliseconds);

        set
        {
            if (value == JsonValidator.InfiniteValidationTimeout)
            {
                _validationTimeoutMilliseconds = Timeout.Infinite;
            }
            else
            {
                _validationTimeoutMilliseconds = (int)value.TotalMilliseconds;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value that specifies the format of validation output
    /// </summary>
    public OutputFormat OutputFormat { get; set; }

    /// <summary>
    /// Gets or sets a value that defines whether human-readable validation error messages are generated. The primary purpose of setting this property to <see langword="false"/> is to reduce allocations in failure-heavy validation workloads.
    /// The default is <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// When <see langword="false"/>, validation errors retain their result code, keyword, instance location, and schema locations, but <see cref="ValidationError.ErrorMessage"/> is <see cref="string.Empty"/>.
    /// </remarks>
    public bool GenerateErrorMessages { get; set; } = true;

    /// <summary>
    /// Gets or sets the <see cref="JsonCollectionEqualityComparer"/> implementation to use when compare JSON arrays.
    /// Default value is <see cref="JsonCollectionEqualityComparer.Equality"/>.
    /// </summary>
    public JsonCollectionEqualityComparer JsonArrayEqualityComparer { get; set; } = JsonCollectionEqualityComparer.Equality;

    /// <summary>
    /// Gets or sets a value that specifies the string comparison method to use when comparing JSON strings. Note it is not used for JSON property names comparison which can be configured by <see cref="JsonValidatorOptions.PropertyNameCaseInsensitive"/>.
    /// </summary>
    public StringComparison JsonStringComparison { get; set; } = StringComparison.Ordinal;

    /// <summary>
    /// User entry point to create <see cref="JsonSchemaOptions"/> instance
    /// </summary>
    public JsonSchemaOptions()
    {
    }

    /// <summary>
    /// Copy user defined <paramref name="options"/> and set <see cref="JsonValidator"/>
    /// </summary>
    internal JsonSchemaOptions(JsonSchemaOptions? options, JsonValidator jsonValidator)
    {
        JsonValidator = jsonValidator;

        if (options is not null)
        {
            ValidateFormat = options.ValidateFormat;
            RegexMatchTimeout = options.RegexMatchTimeout;
            _validationTimeoutMilliseconds = options._validationTimeoutMilliseconds;

            if (_validationTimeoutMilliseconds != Timeout.Infinite)
            {
                _validationStartTickCount = Environment.TickCount;
            }

            OutputFormat = options.OutputFormat;
            GenerateErrorMessages = options.GenerateErrorMessages;
            JsonArrayEqualityComparer = options.JsonArrayEqualityComparer;
            JsonStringComparison = options.JsonStringComparison;
        }
    }

    /// <returns>Original <see cref="InUnevaluatedPropertiesScope"/> value, which should be passed back to <see cref="ExitUnevaluatedPropertiesScope"/> when leaving current scope.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool EnterUnevaluatedPropertiesScope(bool inUnevaluatedPropertiesScope)
    {
        bool origValue = InUnevaluatedPropertiesScope;
        InUnevaluatedPropertiesScope = inUnevaluatedPropertiesScope;

        return origValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ExitUnevaluatedPropertiesScope(bool origValue)
    {
        InUnevaluatedPropertiesScope = origValue;
    }

    /// <returns>Original <see cref="InUnevaluatedItemsScope"/> value, which should be passed back to <see cref="ExitUnevaluatedItemsScope"/> when leaving current scope.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool EnterUnevaluatedItemsScope(bool inUnevaluatedItemsScope)
    {
        bool origValue = InUnevaluatedItemsScope;
        InUnevaluatedItemsScope = inUnevaluatedItemsScope;

        return origValue;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ExitUnevaluatedItemsScope(bool origValue)
    {
        InUnevaluatedItemsScope = origValue;
    }

    /// <remarks>This method assumes that the bitmap for the specified validation node and instance location already existed in the cache.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal byte[] GetSubSchemaStatusBitmap(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation)
    {
        Debug.Assert(ColdOptions is not null);
        return ColdOptions.GetSubSchemaStatusBitmap(validationNode, instanceLocation);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SetSubSchemaStatusBitmap(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation, byte[] bitmap)
    {
        (ColdOptions ??= new ColdSchemaOptions()).SetSubSchemaStatusBitmap(validationNode, instanceLocation, bitmap);
    }

    /// <remarks>This method assumes that the 'if' subschema status for 'if' node and instance location already existed in the cache.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool GetIfSubSchemaStatus(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation)
    {
        Debug.Assert(ColdOptions is not null);
        return ColdOptions.GetIfSubSchemaStatus(validationNode, instanceLocation);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SetIfSubSchemaStatus(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation, bool status)
    {
        (ColdOptions ??= new ColdSchemaOptions()).SetIfSubSchemaStatus(validationNode, instanceLocation, status);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ThrowIfValidationTimeout()
    {
        if (_validationTimeoutMilliseconds != Timeout.Infinite && unchecked(Environment.TickCount - _validationStartTickCount) > _validationTimeoutMilliseconds)
        {
            throw new ValidationTimeoutException($"Validation timed out: {_validationTimeoutMilliseconds.ToString()} milliseconds", ValidationTimeout);
        }
    }

    internal class ColdSchemaOptions
    {
        /// <summary>
        /// The value in this dictionary is a bitmap, each bit represents whether the corresponding sub-schema has been validated successfully.
        /// </summary>
        private Dictionary<(IValidationNode, LinkedListBasedImmutableJsonPointer), byte[]>? _subSchemaValidationStatusCache;

        /// <summary>
        /// This dictionary is used to cache the validation status of "if" sub-schema and JSON instance location.
        /// </summary>
        private Dictionary<(IValidationNode, LinkedListBasedImmutableJsonPointer), bool>? _ifSubSchemaValidationStatusCache;

        /// <remarks>This method assumes that the bitmap for the specified validation node and instance location already existed in the cache.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte[] GetSubSchemaStatusBitmap(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation)
        {
            Debug.Assert(_subSchemaValidationStatusCache is not null);
            return _subSchemaValidationStatusCache[(validationNode, instanceLocation)];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetSubSchemaStatusBitmap(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation, byte[] bitmap)
        {
            _subSchemaValidationStatusCache ??= new Dictionary<(IValidationNode, LinkedListBasedImmutableJsonPointer), byte[]>();

            _subSchemaValidationStatusCache[(validationNode, instanceLocation)] = bitmap;
        }

        /// <remarks>This method assumes that the 'if' subschema status for 'if' node and instance location already existed in the cache.</remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool GetIfSubSchemaStatus(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation)
        {
            Debug.Assert(_ifSubSchemaValidationStatusCache is not null);
            return _ifSubSchemaValidationStatusCache[(validationNode, instanceLocation)];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetIfSubSchemaStatus(IValidationNode validationNode, LinkedListBasedImmutableJsonPointer instanceLocation, bool status)
        {
            _ifSubSchemaValidationStatusCache ??= new Dictionary<(IValidationNode, LinkedListBasedImmutableJsonPointer), bool>();
            _ifSubSchemaValidationStatusCache[(validationNode, instanceLocation)] = status;
        }
    }
}

/// <summary>
/// Type to indicate the format of validation output
/// </summary>
public enum OutputFormat
{
    /// <summary>
    /// Indicates that only first failed validation node found out will be returned.
    /// This will enable fast-fail pattern (e.g. one of the cases is when one failed validation keyword is found, it may skip follow-up keywords validation inside same json schema)
    /// </summary>
    FailFast,

    /// <summary>
    /// Indicates that all failed validations will be returned
    /// </summary>
    List
}

public class ValidationPathStack
{
    internal RelativeKeywordLocationStack RelativeKeywordLocationStack { get; } = new();

    internal ReferencedSchemaLocationStack ReferencedSchemaLocationStack { get; } = new();

    internal SchemaResourceStack SchemaResourceStack { get; } = new();

    internal void PushRelativeLocation(string name)
    {
        RelativeKeywordLocationStack.Push(name);
    }

    internal void PopRelativeLocation()
    {
        RelativeKeywordLocationStack.Pop();
    }

    internal void PushReferencedSchema(IJsonSchemaResource referencedResource, Uri subSchemaRefFullUri)
    {
        ReferencedSchemaLocationStack.Push(referencedResource, subSchemaRefFullUri);
    }

    internal void PopReferencedSchema()
    {
        ReferencedSchemaLocationStack.Pop();
    }

    internal void PushSchemaResource(IJsonSchemaResource schemaResource)
    {
        SchemaResourceStack.Push(schemaResource);
    }

    internal void PopSchemaResource()
    {
        SchemaResourceStack.Pop();
    }
}

internal class SchemaResourceStack : IEnumerable<IJsonSchemaResource>
{
    private readonly Stack<IJsonSchemaResource> _schemaResources = new();

    public void Push(IJsonSchemaResource schemaResource)
    {
        _schemaResources.Push(schemaResource);
    }

    public void Pop()
    {
        _schemaResources.Pop();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public IEnumerator<IJsonSchemaResource> GetEnumerator()
    {
        return _schemaResources.GetEnumerator();
    }
}

internal class ReferencedSchemaLocationStack : IEnumerable<(IJsonSchemaResource resource, Uri subSchemaRefFullUri)>
{
    private readonly Stack<(IJsonSchemaResource resource, Uri subSchemaRefFullUri)> _schemaLocationStack = new();

    public void Push(IJsonSchemaResource referencedResource, Uri subSchemaRefFullUri)
    {
        _schemaLocationStack.Push((referencedResource, subSchemaRefFullUri));
    }

    public void Pop()
    {
        _schemaLocationStack.Pop();
    }

    public (IJsonSchemaResource resource, Uri subSchemaRefFullUri) Peek()
    {
        return _schemaLocationStack.Peek();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public IEnumerator<(IJsonSchemaResource resource, Uri subSchemaRefFullUri)> GetEnumerator()
    {
        return _schemaLocationStack.GetEnumerator();
    }
}

internal class RelativeKeywordLocationStack
{
    private readonly FifoEnumerableStack _locationStack = new();

    public void Push(string name)
    {
        _locationStack.Push(name);
    }

    public void Pop()
    {
        _locationStack.Pop();
    }

    /// <remarks>This method uses <see cref="ArrayBasedImmutableJsonPointer"/> to represent json pointer, rather than <see cref="LinkedListBasedImmutableJsonPointer"/> which will allocate a large number of linked list nodes (when output large number of failed result nodes, will cause nonnegligible more memory size than one long array)</remarks>
    public ArrayBasedImmutableJsonPointer ToJsonPointer()
    {
        return new ArrayBasedImmutableJsonPointer(_locationStack);
    }

    /// <summary>
    /// This class is designed to provide FIFO enumeration behavior for stack, so that the bottom item is enumerated first.
    /// </summary>
    /// <remarks>
    /// Previously <see cref="RelativeKeywordLocationStack"/> used <see cref="Stack{T}"/> typed field <see cref="_locationStack"/>,
    /// its default enumerator provides LIFO behavior, so <see cref="ToJsonPointer"/> had to call <see cref="Enumerable.Reverse"/> for JSON pointer generation.
    /// This linq method caused nonnegligible array allocation internally thus large cpu time when use <see cref="OutputFormat.List"/> mode with multiple-branch schema structure (e.g. with lots of 'anyOf' and '$ref').
    /// See related schema example: https://github.com/lateapexearlyspeed/Lateapexearlyspeed.JsonSchema/blob/d9e418fa0aa50b2fa5cdc588e785a5821ccd44a9/Json.Schema.Libraries.Benchmark/TestData/schema-json-everything-issues-766.json
    /// </remarks>
    private class FifoEnumerableStack : IReadOnlyCollection<string>
    {
        private readonly List<string> _stack = new();

        public void Push(string item)
        {
            _stack.Add(item);
        }

        public void Pop()
        {
            _stack.RemoveAt(_stack.Count - 1);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public IEnumerator<string> GetEnumerator()
        {
            return _stack.GetEnumerator();
        }

        public int Count => _stack.Count;
    }
}