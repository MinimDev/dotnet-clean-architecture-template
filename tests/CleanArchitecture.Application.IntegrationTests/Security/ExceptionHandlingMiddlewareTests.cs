using System.Text.Json;
using CleanArchitecture.WebAPI.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace CleanArchitecture.Application.IntegrationTests.Security;

public class ExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task UnhandledException_InProduction_HidesExceptionDetailsAndIncludesTraceId()
    {
        var context = new DefaultHttpContext { TraceIdentifier = "trace-prod-001" };
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("SELECT * FROM SecretTable failed on SQLHOST01"),
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            new StubEnvironment(Environments.Production));

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        context.Response.Body.Position = 0;
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();

        json.ShouldNotContain("SecretTable");
        json.ShouldNotContain("SQLHOST01");

        var payload = JsonSerializer.Deserialize<ErrorResponse>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        payload.ShouldNotBeNull();
        payload!.Message.ShouldBe("An internal server error occurred");
        payload.Details.ShouldBeNull();
        payload.TraceId.ShouldBe("trace-prod-001");
    }

    [Fact]
    public async Task UnhandledException_InDevelopment_IncludesExceptionDetailsAndTraceId()
    {
        var context = new DefaultHttpContext { TraceIdentifier = "trace-dev-002" };
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("Detailed developer error info"),
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            new StubEnvironment(Environments.Development));

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        context.Response.Body.Position = 0;
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();

        var payload = JsonSerializer.Deserialize<ErrorResponse>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        payload.ShouldNotBeNull();
        payload!.Details.ShouldBe("Detailed developer error info");
        payload.TraceId.ShouldBe("trace-dev-002");
    }

    private sealed class StubEnvironment(string envName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "CleanArchitecture.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
