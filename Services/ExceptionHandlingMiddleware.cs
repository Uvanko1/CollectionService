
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
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            var errorResponse = ErrorResponseFactory.Create(
                "INTERNAL_SERVER_ERROR",
                ex.Message,
                context.TraceIdentifier
            );
            await context.Response.WriteAsJsonAsync(errorResponse);
        }
    }
}
