using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common.Exceptions;

namespace ShopFlow.Application.Common;

/// <summary>
/// Retries a unit of work when optimistic concurrency detects that another transaction changed
/// the same rows first (DbUpdateConcurrencyException). Each attempt must re-read fresh data.
/// </summary>
public static class ConcurrencyRetry
{
    public const int MaxAttempts = 3;

    public static async Task<T> ExecuteAsync<T>(
        Func<Task<T>> attempt,
        Action beforeRetry,
        string conflictMessage,
        int maxAttempts = MaxAttempts)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        ArgumentNullException.ThrowIfNull(beforeRetry);

        for (var attemptNumber = 1; ; attemptNumber++)
        {
            try
            {
                return await attempt();
            }
            catch (DbUpdateConcurrencyException ex) when (attemptNumber < maxAttempts)
            {
                _ = ex; // another request won the race; reload and try again
                beforeRetry();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new ConflictException(conflictMessage, ex);
            }
        }
    }

    public static Task ExecuteAsync(Func<Task> attempt, Action beforeRetry, string conflictMessage) =>
        ExecuteAsync(
            async () =>
            {
                await attempt();
                return true;
            },
            beforeRetry,
            conflictMessage);
}
