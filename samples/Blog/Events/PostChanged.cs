namespace Blog.Events;

// Raised after a post is created, updated or deleted.
public sealed record PostChanged(int PostId);
