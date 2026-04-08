using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ERP_Platform_API.API.Middlewares
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext context,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, title) = exception switch
            {
                BadHttpRequestException => (400, "Bad Request"),
                UnauthorizedAccessException => (401, "Unauthorized"),
                KeyNotFoundException => (404, "Not Found"),
                InvalidOperationException => (409, "Conflict"),
                ArgumentException => (422, "Unprocessable Entity"),
                _ => (500, "Internal Server Error")
            };

            // Don't expose internal details on 500s in production
            var detail = statusCode == 500
                ? "An unexpected error occurred. Please try again later."
                : exception.Message;

            if (statusCode == 500)
                _logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                    context.Request.Method, context.Request.Path);
            else
                _logger.LogWarning("Handled exception [{Status}] on {Method} {Path}: {Message}",
                    statusCode, context.Request.Method, context.Request.Path, exception.Message);

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = $"{context.Request.Method} {context.Request.Path}"
            };

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(problem, cancellationToken);

            return true;
        }
    }
}