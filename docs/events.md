# Events

`LaraSharp.Events` calls listeners inside the current process. See [ADR 0010](decisions/0010-events.md).

```csharp
public sealed record PostPublished(int PostId);

public sealed class SendNotification : IEventListener<PostPublished>
{
    public Task HandleAsync(PostPublished @event, CancellationToken cancellationToken) => Task.CompletedTask;
}

builder.Services.AddListener<PostPublished, SendNotification>();

// in a handler or service that takes IEventDispatcher
await dispatcher.DispatchAsync(new PostPublished(post.Id), cancellationToken);
```

- Listeners run one after another, in the order they were added. Adding one twice has no effect.
- Listeners are scoped and resolved from the caller's scope, so they share the request's `DbContext`.
- A failing listener does not stop the others. Afterwards `DispatchAsync` throws one `AggregateException` with all
  failures, also when only one failed. A listener whose constructor fails stops the dispatch before any listener runs.
- When the token is cancelled, the remaining listeners do not run and `OperationCanceledException` is thrown.
- Listeners are chosen by the type you dispatch (`TEvent`), not by the run-time type of the object.
- There is **no queue, persistence or retry**. The caller waits for the listeners, and work is lost if the process
  stops. Work that must happen needs a queue, which this package does not provide.

## In the sample

`samples/Blog` raises `PostChanged` after a post is created, updated or deleted
([controller](../samples/Blog/Controllers/PostController.cs)), and
[`ForgetCachedPosts`](../samples/Blog/Events/ForgetCachedPosts.cs) drops the cached list. The controller dispatches with
`CancellationToken.None`: the change is already saved, so a client that goes away must not stop the listeners.
