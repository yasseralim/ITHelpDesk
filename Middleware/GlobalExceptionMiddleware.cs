using Microsoft.Data.SqlClient;

namespace IThelp.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "Database connectivity error on {Path}", context.Request.Path);
            if (!context.Response.HasStarted)
            {
                context.Response.Redirect("/Error?code=db");
            }
        }
        catch (UnauthorizedAccessException uaEx)
        {
            _logger.LogWarning(uaEx, "Unauthorized access attempt on {Path}", context.Request.Path);
            if (!context.Response.HasStarted)
            {
                context.Response.Redirect("/account/access-denied");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Path}", context.Request.Path);
            if (!context.Response.HasStarted)
            {
                context.Response.Redirect("/Error");
            }
        }
    }
}
