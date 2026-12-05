using Microsoft.AspNetCore.Http;

namespace ProjectName.Routing;

/// <summary>The five actions of a JSON resource.</summary>
/// <typeparam name="TInput">The request body for creating and updating the resource.</typeparam>
public interface IResourceController<in TInput>
    where TInput : class
{
    /// <summary>Lists resources.</summary>
    Task<IResult> Index(CancellationToken cancellationToken);

    /// <summary>Returns one resource.</summary>
    Task<IResult> Show(int id, CancellationToken cancellationToken);

    /// <summary>Creates a resource.</summary>
    Task<IResult> Store(TInput input, CancellationToken cancellationToken);

    /// <summary>Replaces a resource.</summary>
    Task<IResult> Update(int id, TInput input, CancellationToken cancellationToken);

    /// <summary>Deletes a resource.</summary>
    Task<IResult> Destroy(int id, CancellationToken cancellationToken);
}
