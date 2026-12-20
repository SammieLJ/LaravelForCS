namespace ProjectName.Validation;

/// <summary>
/// Limits that keep the validation of one request cheap, however the body is shaped.
/// Configure them with <c>services.Configure&lt;FormRequestOptions&gt;(...)</c>.
/// </summary>
public sealed class FormRequestOptions
{
    private int _maxDepth = 8;
    private int _maxCollectionItems = 1000;
    private int _maxObjects = 10_000;

    /// <summary>
    /// How many levels of nested objects are validated below the request itself. Deeper values are rejected
    /// with a validation error. The default is 8.
    /// </summary>
    public int MaxDepth
    {
        get => _maxDepth;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _maxDepth = value;
        }
    }

    /// <summary>
    /// The largest collection (or dictionary) that is accepted. Larger ones are rejected with a validation error
    /// and their items are not validated. The default is 1000.
    /// </summary>
    public int MaxCollectionItems
    {
        get => _maxCollectionItems;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _maxCollectionItems = value;
        }
    }

    /// <summary>
    /// The most objects validated for one request, counting the request, nested objects and collection items.
    /// Past it validation stops with an error. The default is 10000.
    /// </summary>
    public int MaxObjects
    {
        get => _maxObjects;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _maxObjects = value;
        }
    }
}
