using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Common;
using ShopFlow.Application.Common.Exceptions;

namespace ShopFlow.Application.Tests.Common;

public class ConcurrencyRetryTests
{
    [Fact]
    public async Task ExecuteAsync_WhenSecondAttemptSucceeds_ReturnsResultAfterOneRetry()
    {
        var attempts = 0;
        var retries = 0;

        var result = await ConcurrencyRetry.ExecuteAsync(
            () => ++attempts == 1 ? throw new DbUpdateConcurrencyException() : Task.FromResult(42),
            () => retries++,
            "conflict");

        result.ShouldBe(42);
        attempts.ShouldBe(2);
        retries.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEveryAttemptConflicts_ThrowsConflictAfterThreeAttempts()
    {
        var attempts = 0;

        var ex = await Should.ThrowAsync<ConflictException>(() => ConcurrencyRetry.ExecuteAsync<int>(
            () =>
            {
                attempts++;
                throw new DbUpdateConcurrencyException();
            },
            () => { },
            "Stock changed"));

        attempts.ShouldBe(ConcurrencyRetry.MaxAttempts);
        ex.Message.ShouldBe("Stock changed");
    }

    [Fact]
    public async Task ExecuteAsync_DoesNotRetryOtherExceptions()
    {
        var attempts = 0;

        await Should.ThrowAsync<InvalidOperationException>(() => ConcurrencyRetry.ExecuteAsync<int>(
            () =>
            {
                attempts++;
                throw new InvalidOperationException();
            },
            () => { },
            "conflict"));

        attempts.ShouldBe(1);
    }
}
