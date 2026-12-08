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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request was canceled by the client");
            throw;
        }
        catch (Exception exception)
        {
            var statusCode = exception switch
            {
                AccountNotFoundException => StatusCodes.Status404NotFound,
                BusinessRuleException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };
            if (statusCode == StatusCodes.Status500InternalServerError)
                logger.LogError(exception, "Unhandled request error");
            else
                logger.LogInformation("Request rejected: {Reason}", exception.Message);

            if (context.Response.HasStarted)
                throw;

            context.Response.StatusCode = statusCode;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = statusCode,
                Title = statusCode == 500 ? "An unexpected error occurred." : "The request could not be completed.",
                Detail = statusCode == 500 ? "Please try again later." : exception.Message
            }, options: null, contentType: "application/problem+json", cancellationToken: context.RequestAborted);
        }
    }
}
