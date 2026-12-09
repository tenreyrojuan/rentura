namespace Rentura.SharedKernel;

public static class Guard
{
    public static Result Against(bool condition, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return condition ? Result.Failure(error) : Result.Success();
    }

    public static Result AgainstNullOrWhiteSpace(string? value, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return string.IsNullOrWhiteSpace(value) ? Result.Failure(error) : Result.Success();
    }

    public static Result AgainstNegative(decimal value, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return value < 0m ? Result.Failure(error) : Result.Success();
    }

    public static Result AgainstOutOfRange(int value, int min, int max, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return value < min || value > max ? Result.Failure(error) : Result.Success();
    }

    public static Result FirstFailureOrSuccess(params Result[] results)
    {
        ArgumentNullException.ThrowIfNull(results);

        foreach (var result in results)
        {
            ArgumentNullException.ThrowIfNull(result);

            if (result.IsFailure)
            {
                return result;
            }
        }

        return Result.Success();
    }
}
