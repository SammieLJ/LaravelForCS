using LaraSharp.Cache.Prototypes;
using LaraSharp.Events;

namespace Blog.Events;

// The cached list is stale once a post changes.
public sealed class ForgetCachedPosts(IAppCache cache) : IEventListener<PostChanged>
{
    public const string Tag = "posts";

    public async Task HandleAsync(PostChanged @event, CancellationToken cancellationToken) =>
        await cache.ForgetTagAsync(Tag, cancellationToken);
}
