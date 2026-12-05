using Microsoft.EntityFrameworkCore;

namespace ProjectName.Data.Prototypes;

/// <summary>
/// Prototype of a typed model facade over a <see cref="DbContext"/>. Its shape may change.
/// Saving methods persist every pending change of the underlying context.
/// </summary>
public sealed class ModelSet<TModel>(DbContext context)
    where TModel : class
{
    /// <summary>The model's LINQ query.</summary>
    public IQueryable<TModel> Query => context.Set<TModel>();

    /// <summary>Finds a model by its integer key.</summary>
    public ValueTask<TModel?> FindAsync(int id, CancellationToken cancellationToken = default) =>
        context.Set<TModel>().FindAsync([id], cancellationToken);

    /// <summary>Adds a model and saves.</summary>
    public async Task<TModel> CreateAsync(TModel model, CancellationToken cancellationToken = default)
    {
        context.Set<TModel>().Add(model);
        await context.SaveChangesAsync(cancellationToken);
        return model;
    }

    /// <summary>Deletes a model by key and saves. Returns false when it does not exist.</summary>
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var model = await FindAsync(id, cancellationToken);
        if (model is null)
        {
            return false;
        }

        context.Set<TModel>().Remove(model);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
