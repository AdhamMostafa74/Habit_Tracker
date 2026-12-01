using Habit_Tracker.Application.Common;

namespace Habit_Tracker.Api.Common;

public static class ResultExtensions
{
    public static IResult ToHttpResult(this Result result)
    {
        return result.IsSuccess
            ? Results.NoContent()
            : ToErrorResult(result.Error!);
    }

    public static IResult ToHttpResult<T>(this Result<T> result)
    {
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error!);
    }

    public static IResult ToCreatedResult<T>(
        this Result<T> result,
        string routeName,
        Func<T, object> routeValuesFactory)
    {
        return result.IsSuccess
            ? Results.CreatedAtRoute(routeName, routeValuesFactory(result.Value!), result.Value)
            : ToErrorResult(result.Error!);
    }

    private static IResult ToErrorResult(Error error) =>
        error.Type switch
        {
            ErrorType.Validation => Results.ValidationProblem(error.ValidationErrors!),
            ErrorType.NotFound => Results.Problem(
                title: error.Title,
                detail: error.Detail,
                statusCode: StatusCodes.Status404NotFound),
            ErrorType.Conflict => Results.Problem(
                title: error.Title,
                detail: error.Detail,
                statusCode: StatusCodes.Status409Conflict),
            _ => Results.Problem(
                title: error.Title,
                detail: error.Detail,
                statusCode: StatusCodes.Status500InternalServerError)
        };
}

