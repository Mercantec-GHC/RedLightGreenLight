using Microsoft.EntityFrameworkCore;

namespace RedLightGreenLight.Services.Repositories
{
    // Repositories are singletons, so every call gets its own short-lived DbContext
    public abstract class BaseRepository
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        protected BaseRepository(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        // For methods that return something
        protected async Task<T> UseContextAsync<T>(Func<AppDbContext, Task<T>> action)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await action(context);
        }

        // For methods that don't return anything
        protected async Task UseContextAsync(Func<AppDbContext, Task> action)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            await action(context);
        }
    }
}