namespace CollectionService.Services;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            int statusCode;
            string errorCode;
            string message;
            Dictionary<string, string>? fields = null;

            if (ex is ApiException apiException)
            {
                statusCode = apiException.StatusCode;
                errorCode = apiException.ErrorCode;
                message = apiException.Message;
                fields = apiException.Fields;
            }
            else
            {
                statusCode = StatusCodes.Status500InternalServerError;
                errorCode = "INTERNAL_SERVER_ERROR";
                message = "Внутренняя ошибка сервиса";
            }

            context.Response.StatusCode = statusCode;

            var errorResponse = ErrorResponseFactory.Create(
                errorCode,
                message,
                context.TraceIdentifier,
                fields
            );

            await context.Response.WriteAsJsonAsync(errorResponse);
        }
    }
}