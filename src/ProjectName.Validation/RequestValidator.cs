using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;

namespace ProjectName.Validation;

/// <summary>
/// Validates a <see cref="FormRequest"/> and everything reachable from it: nested objects, items of collections
/// and values of dictionaries. Error keys are paths such as <c>lines[0].quantity</c>.
/// </summary>
/// <remarks>
/// Each object is checked with <see cref="Validator"/>, so attributes and <see cref="IValidatableObject"/> work
/// as usual. Framework types (namespaces starting with System or Microsoft) are not entered. Cycles are visited
/// once. The limits in <see cref="FormRequestOptions"/> bound the work; messages never contain request values.
/// </remarks>
internal sealed class RequestValidator(IServiceProvider services, FormRequestOptions options)
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropertyCache = new();
    private static readonly ConcurrentDictionary<Type, bool> LeafCache = new();

    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);
    private readonly HashSet<object> _active = new(ReferenceEqualityComparer.Instance);
    private int _objects;
    private bool _stopped;

    /// <summary>Returns the errors by key. Empty when the request is valid.</summary>
    public Dictionary<string, string[]> Validate(FormRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        Visit(request, string.Empty, 0);

        // Cross-field rules run only when every attribute rule, at any depth, has passed.
        if (_errors.Count == 0)
        {
            var context = new ValidationContext(request, services, items: null);
            foreach (var result in request.Rules(context).Where(result => result != ValidationResult.Success))
            {
                AddResult(result, string.Empty);
            }
        }

        return _errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
    }

    private void Visit(object instance, string path, int depth)
    {
        if (_stopped)
        {
            return;
        }

        if (depth > options.MaxDepth)
        {
            Add(path, $"The value is nested more than {options.MaxDepth} levels deep.");
            return;
        }

        if (++_objects > options.MaxObjects)
        {
            Add(string.Empty, "The request is too complex to validate.");
            _stopped = true;
            return;
        }

        // An object that is already being validated is part of a cycle; its errors are reported once.
        if (!_active.Add(instance))
        {
            return;
        }

        try
        {
            var results = new List<ValidationResult>();
            var context = new ValidationContext(instance, services, items: null);
            Validator.TryValidateObject(instance, context, results, validateAllProperties: true);
            foreach (var result in results)
            {
                AddResult(result, path);
            }

            foreach (var property in PropertiesOf(instance.GetType()))
            {
                if (property.GetValue(instance) is { } value)
                {
                    VisitValue(value, Combine(path, property.Name), depth + 1);
                }
            }
        }
        finally
        {
            _active.Remove(instance);
        }
    }

    private void VisitValue(object value, string path, int depth)
    {
        var type = value.GetType();
        if (_stopped || IsLeaf(type))
        {
            return;
        }

        if (value is IEnumerable sequence)
        {
            if (sequence is ICollection collection && collection.Count > options.MaxCollectionItems)
            {
                Add(path, $"The collection has more than {options.MaxCollectionItems} items.");
                return;
            }

            var index = 0;
            foreach (var item in sequence)
            {
                if (++index > options.MaxCollectionItems)
                {
                    Add(path, $"The collection has more than {options.MaxCollectionItems} items.");
                    return;
                }

                if (_stopped)
                {
                    return;
                }

                var (key, element) = Unwrap(item, index - 1);
                if (element is not null)
                {
                    VisitValue(element, $"{path}[{key}]", depth);
                }
            }

            return;
        }

        if (!IsFrameworkType(type))
        {
            Visit(value, path, depth);
        }
    }

    // Dictionary entries are validated by value and reported by key; list items by index.
    private static (object Key, object? Element) Unwrap(object? item, int index)
    {
        if (item is DictionaryEntry entry)
        {
            return (entry.Key, entry.Value);
        }

        if (item is not null
            && item.GetType() is { IsGenericType: true } type
            && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
        {
            return (type.GetProperty("Key")!.GetValue(item)!, type.GetProperty("Value")!.GetValue(item));
        }

        return (index, item);
    }

    private void AddResult(ValidationResult result, string path)
    {
        var message = result.ErrorMessage ?? "The value is invalid.";
        foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
        {
            Add(member.Length == 0 ? path : Combine(path, member), message);
        }
    }

    private void Add(string key, string message)
    {
        if (!_errors.TryGetValue(key, out var messages))
        {
            _errors[key] = messages = [];
        }

        messages.Add(message);
    }

    private static string Combine(string path, string member)
    {
        var name = JsonNamingPolicy.CamelCase.ConvertName(member);
        return path.Length == 0 ? name : $"{path}.{name}";
    }

    private static PropertyInfo[] PropertiesOf(Type type) =>
        PropertyCache.GetOrAdd(
            type,
            static type => type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
                .ToArray());

    private static bool IsLeaf(Type type) =>
        LeafCache.GetOrAdd(
            type,
            static type =>
            {
                type = Nullable.GetUnderlyingType(type) ?? type;
                return type.IsPrimitive
                    || type.IsEnum
                    || type == typeof(string)
                    || type == typeof(byte[])
                    || type == typeof(decimal)
                    || type == typeof(DateTime)
                    || type == typeof(DateTimeOffset)
                    || type == typeof(DateOnly)
                    || type == typeof(TimeOnly)
                    || type == typeof(TimeSpan)
                    || type == typeof(Guid)
                    || type == typeof(Uri);
            });

    private static bool IsFrameworkType(Type type) =>
        type.Namespace is { } ns
        && (ns == "System" || ns.StartsWith("System.", StringComparison.Ordinal)
            || ns == "Microsoft" || ns.StartsWith("Microsoft.", StringComparison.Ordinal));
}
