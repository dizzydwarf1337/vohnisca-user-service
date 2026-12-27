using Domain.Common;
using LanguageExt;
using LanguageExt.Common;
using static Serilog.Log;

namespace Application.Core.Extensions;

public static class LanguageExtExtensions
{
    public static Either<Error, Unit> MapToUnit<T>(this Either<Error, T> either)
    {
        return either.Map(_ => Unit.Default);
    }
    
    public static async Task<Either<Error, Unit>> MapToUnitAsync<T>(this Task<Either<Error, T>> either)
    {
        return await either.MapAsync(_ => Unit.Default);
    }

    public static Either<Error, T> Log<T>(this Either<Error, T> either, string prefix)
    {
        if (either.IsLeft)
        {
            var error = either.LeftToSeq().First();
            Error("[{Prefix}] {Message}", prefix, error.Message);
        }
        
        return either;
    }

    public static async Task<Either<Error, T>> LogAsync<T>(this Task<Either<Error, T>> either, string prefix)
    {
        var eitherResult = await either;
        if (eitherResult.IsLeft)
        {
            var error = eitherResult.LeftToSeq().First();
            Error("[{Prefix}] {Message}", prefix, error.Message);
        }

        return eitherResult;
    }

    // For a consumer: a failure that may pass (a database away, a race lost) is thrown, and the bus brings the message
    // again (InfrastructureConfig); one that will not is logged and the message is done with.
    public static async Task<Either<Error, T>> OrRedeliverAsync<T>(this Task<Either<Error, T>> either, string prefix)
    {
        var result = await either.LogAsync(prefix);
        if (result.Case is Error { Code: >= 500 or DomainError.ConflictCode } error)
            throw new RedeliverException(prefix, error);
        return result;
    }

    public static T? Value<T>(this Option<T> option)
    {
        // Match throws on a null result.
        return option.MatchUnsafe(
            Some: x => x,
            None: () => default(T)
        );
    }
}

public sealed class RedeliverException(string consumer, Error error)
    : Exception($"[{consumer}] {error.Message} (code {error.Code}): to be handled again");
