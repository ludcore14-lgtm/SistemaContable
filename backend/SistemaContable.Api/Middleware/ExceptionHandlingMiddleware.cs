using Microsoft.AspNetCore.Mvc;

namespace SistemaContable.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Unhandled exception for {Path}",
                context.Request.Path);

            var (status, title) = exception switch
            {
                ArgumentException => (
                    StatusCodes.Status400BadRequest,
                    "The request contains invalid data."
                ),

                InvalidOperationException => (
                    StatusCodes.Status409Conflict,
                    "The request conflicts with the current data."
                ),

                _ => (
                    StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred."
                )
            };

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = environment.IsDevelopment()
                    ? exception.Message
                    : null,
                Instance = context.Request.Path
            };

            context.Response.StatusCode = status;

            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}