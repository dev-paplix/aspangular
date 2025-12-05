using Employees.Controllers.MVC;

namespace Employees.Middleware;

/// <summary>
/// Custom middleware to track requests and update application state
/// Demonstrates middleware pattern in ASP.NET Core
/// </summary>
public class RequestTrackingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTrackingMiddleware> _logger;

    public RequestTrackingMiddleware(RequestDelegate next, ILogger<RequestTrackingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ApplicationStateService appState)
    {
        // Increment total requests
        appState.IncrementRequests();

        // Log request details
        _logger.LogInformation(
            "Request: {Method} {Path} from {IP}",
            context.Request.Method,
            context.Request.Path,
            context.Connection.RemoteIpAddress);

        // Track request timing
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // Call the next middleware in the pipeline
        await _next(context);

        sw.Stop();

        // Log response details
        _logger.LogInformation(
            "Response: {StatusCode} in {ElapsedMs}ms",
            context.Response.StatusCode,
            sw.ElapsedMilliseconds);
    }
}

/// <summary>
/// Extension method to easily add the middleware to the pipeline
/// </summary>
public static class RequestTrackingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestTracking(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RequestTrackingMiddleware>();
    }
}
