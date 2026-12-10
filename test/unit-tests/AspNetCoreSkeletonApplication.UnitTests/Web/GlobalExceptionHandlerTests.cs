using AspNetCoreSkeletonApplication.Common.Errors;
using AspNetCoreSkeletonApplication.Common.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace AspNetCoreSkeletonApplication.UnitTests.Web;

/// <summary>
/// 4xx 경고 로그에는 코드와 사용자 문장만 남는다 — 예외 메시지(바인딩 실패의 입력값 등)와 예외 객체는 남지 않는다.
/// </summary>
public class GlobalExceptionHandlerTests
{
    private const string Marker = "LEAK-MARKER-xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx";

    [Fact]
    public async Task BadHttpRequest_LogsWarningWithoutExceptionOrInput()
    {
        var logger = new FakeLogger<GlobalExceptionHandler>();
        var exception = new BadHttpRequestException($"Failed to bind parameter \"int id\" from \"{Marker}\".", StatusCodes.Status400BadRequest);

        var context = await HandleAsync(logger, exception);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        var record = Assert.Single(logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Null(record.Exception);
        Assert.DoesNotContain(Marker, record.Message);
    }

    [Fact]
    public async Task CodedException4xx_LogsCodeAndUserMessageWithoutException()
    {
        var logger = new FakeLogger<GlobalExceptionHandler>();

        var context = await HandleAsync(logger, new ItemNotFoundException("대상이 없어요."));

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        var record = Assert.Single(logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Null(record.Exception);
        Assert.Contains(ErrorCode.NotFound.Code, record.Message);
        Assert.Contains("대상이 없어요.", record.Message);
    }

    [Fact]
    public async Task UnhandledException_LogsErrorWithException()
    {
        var logger = new FakeLogger<GlobalExceptionHandler>();
        var exception = new InvalidOperationException("internal detail");

        var context = await HandleAsync(logger, exception);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        var record = Assert.Single(logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.Same(exception, record.Exception);
    }

    private static async Task<HttpContext> HandleAsync(FakeLogger<GlobalExceptionHandler> logger, Exception exception)
    {
        var context = new DefaultHttpContext();
        var handler = new GlobalExceptionHandler(new NoOpProblemDetailsService(), logger);
        await handler.TryHandleAsync(context, exception, CancellationToken.None);
        return context;
    }

    private sealed class NoOpProblemDetailsService : IProblemDetailsService
    {
        public ValueTask WriteAsync(ProblemDetailsContext context) => ValueTask.CompletedTask;

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context) => ValueTask.FromResult(true);
    }
}
