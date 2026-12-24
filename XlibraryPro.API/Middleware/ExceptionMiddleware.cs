using XlibraryPro.Domain.Entities;

namespace XlibraryPro.API.Middleware;

public class ExceptionMiddleware
{
    public const string GenericError = "Something went wrong. Please try again.";

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            // The domain's own checks are written for the caller. Anything else stays in the log.
            var refused = ex is ArgumentException
                && ex.TargetSite?.DeclaringType?.Assembly == typeof(Book).Assembly;
            context.Response.StatusCode = refused ? 400 : 500;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new { error = refused ? ex.Message : GenericError });
        }
    }
}
