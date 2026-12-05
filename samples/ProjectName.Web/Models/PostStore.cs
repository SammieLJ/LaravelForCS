using System.Collections.Concurrent;

namespace ProjectName.Web.Models;

// In-memory placeholder. Data is lost when the application stops.
public sealed class PostStore
{
    private readonly ConcurrentDictionary<int, Post> _items = new();
    private int _lastId;

    public IReadOnlyList<Post> All() => _items.Values.OrderBy(item => item.Id).ToArray();

    public Post? Find(int id) => _items.GetValueOrDefault(id);

    public Post Add(string name)
    {
        var item = new Post(Interlocked.Increment(ref _lastId), name);
        _items[item.Id] = item;
        return item;
    }

    public Post? Update(int id, string name)
    {
        if (!_items.TryGetValue(id, out var current))
        {
            return null;
        }

        var updated = current with { Name = name };
        return _items.TryUpdate(id, updated, current) ? updated : null;
    }

    public bool Remove(int id) => _items.TryRemove(id, out _);
}
