using System.Text.Json;
using ATM.Api.Middleware;
using ATM.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ATM.UnitTests;

public sealed class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData(true, StatusCodes.Status404NotFound)]
    [InlineData(false, StatusCodes.Status400BadRequest)]
    public async Task Expected_errors_keep_problem_details_and_are_not_logged_as_errors(bool notFound, int statusCode)
    {
        var exception = notFound ? (Exception)new AccountNotFoundException(99) : new BusinessRuleException("Insufficient funds.");
        var logger = new RecordingLogger();
        var middleware = new ExceptionHandlingMiddleware(_ => Task.FromException(exception), logger);
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(statusCode, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(exception.Message, body.RootElement.GetProperty("detail").GetString());
        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
    }

    [Fact]
    public async Task Unexpected_error_is_logged_and_does_not_expose_exception_details()
    {
        var logger = new RecordingLogger();
        var middleware = new ExceptionHandlingMiddleware(_ => Task.FromException(new InvalidOperationException("Sensitive detail")), logger);
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("Please try again later.", body.RootElement.GetProperty("detail").GetString());
        Assert.Equal(LogLevel.Error, Assert.Single(logger.Levels));
    }

    [Fact]
    public async Task Client_cancellation_is_propagated_without_a_server_error()
    {
        var logger = new RecordingLogger();
        var middleware = new ExceptionHandlingMiddleware(_ => Task.FromException(new OperationCanceledException()), logger);
        var context = CreateContext();
        context.RequestAborted = new CancellationToken(canceled: true);

        await Assert.ThrowsAsync<OperationCanceledException>(() => middleware.InvokeAsync(context));

        Assert.Equal(LogLevel.Information, Assert.Single(logger.Levels));
        Assert.Equal(0, context.Response.Body.Length);
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddOptions().BuildServiceProvider()
        };
        context.Response.Body = new MemoryStream();
        return context;
    }

    private sealed class RecordingLogger : ILogger<ExceptionHandlingMiddleware>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Levels.Add(logLevel);
    }
}
