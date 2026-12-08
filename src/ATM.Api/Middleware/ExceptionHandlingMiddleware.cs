using ATM.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace ATM.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled request error");
            var statusCode = exception switch
            {
                AccountNotFoundException => StatusCodes.Status404NotFound,
                BusinessRuleException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = statusCode,
                Title = statusCode == 500 ? "An unexpected error occurred." : "The request could not be completed.",
                Detail = statusCode == 500 ? "Please try again later." : exception.Message
            });
        }
    }
}
