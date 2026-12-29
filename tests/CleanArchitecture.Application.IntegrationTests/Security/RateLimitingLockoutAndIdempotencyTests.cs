using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CleanArchitecture.Application.Common.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace CleanArchitecture.Application.IntegrationTests.Security;

public class RateLimitingLockoutAndIdempotencyTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public RateLimitingLockoutAndIdempotencyTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ─── P1-6: Per-IP Rate Limiting ──────────────────────────────────────────────

    [Fact]
    public async Task AuthRateLimiter_WhenOneIpExceedsLimit_DoesNotBlockDifferentClientIp()
    {
        await using var rateLimitedApp = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "3");
            builder.UseSetting("RateLimiting:Auth:WindowSeconds", "60");
            builder.ConfigureServices(services =>
            {
                // TestServer sets RemoteIpAddress = null by default.
                // Seed loopback RemoteIpAddress so ASP.NET Core's UseForwardedHeaders()
                // parses X-Forwarded-For just like behind a trusted reverse proxy.
                services.AddTransient<IStartupFilter, LoopbackRemoteIpStartupFilter>();
            });
        });

        using var client = rateLimitedApp.CreateClient();

        // Exhaust IP A's quota (3 requests allowed, 4th rejected with 429)
        HttpStatusCode lastIpAStatus = HttpStatusCode.OK;
        for (var i = 0; i < 4; i++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "api/v1/Auth/login")
            {
                Content = JsonContent.Create(new { Email = "nobody@test.com", Password = "Wrong1!" })
            };
            req.Headers.Add("X-Forwarded-For", "203.0.113.10");
            using var resp = await client.SendAsync(req);
            lastIpAStatus = resp.StatusCode;
        }

        lastIpAStatus.ShouldBe(HttpStatusCode.TooManyRequests);

        // IP B must NOT be affected by IP A's brute-force traffic
        using var ipBReq = new HttpRequestMessage(HttpMethod.Post, "api/v1/Auth/login")
        {
            Content = JsonContent.Create(new { Email = "testadmin@test.com", Password = "Admin123!" })
        };
        ipBReq.Headers.Add("X-Forwarded-For", "203.0.113.20");

        using var ipBResp = await client.SendAsync(ipBReq);
        ipBResp.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // ─── P1-6: Account Lockout ───────────────────────────────────────────────────

    [Fact]
    public async Task Login_AfterFiveFailedPasswordAttempts_LocksAccountEvenWithCorrectPassword()
    {
        using var client = _factory.CreateClient();
        var email = $"lockout-{Guid.NewGuid():N}@test.com";
        const string validPassword = "ValidUser123!";

        var regResp = await client.PostAsJsonAsync("api/v1/Auth/register", new
        {
            Email = email,
            Password = validPassword,
            FullName = "Lockout Target"
        });
        regResp.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 5 failed attempts trigger lockout (default MaxFailedAccessAttempts = 5)
        for (var i = 0; i < 5; i++)
        {
            var wrongResp = await client.PostAsJsonAsync("api/v1/Auth/login", new
            {
                Email = email,
                Password = "WrongPassword999!"
            });
            wrongResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        // 6th attempt with the VALID password must still fail while locked out
        var lockedResp = await client.PostAsJsonAsync("api/v1/Auth/login", new
        {
            Email = email,
            Password = validPassword
        });
        lockedResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ─── P2-3: Self-Registration Flag (SEC-09) ───────────────────────────────────

    [Fact]
    public async Task Register_WhenSelfRegistrationDisabled_ReturnsForbidden()
    {
        await using var disabledRegApp = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Registration:Enabled", "false");
        });

        using var client = disabledRegApp.CreateClient();
        var resp = await client.PostAsJsonAsync("api/v1/Auth/register", new
        {
            Email = "blocked@test.com",
            Password = "ValidUser123!",
            FullName = "Blocked User"
        });

        resp.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

#if (IncludeSample)
    // ─── P1-7: Scoped Idempotency, Payload Fingerprint (422), Concurrent Lock ───

    [Fact]
    public async Task Idempotency_ConcurrentDuplicateRequests_ExecutesHandlerOnceAndRejectsMismatchedPayloadWith422()
    {
        using var client = _factory.CreateClient();
        var adminToken = await LoginAsync(client, "testadmin@test.com", "Admin123!");
        var idempotencyKey = Guid.NewGuid().ToString();

        var payload = new
        {
            Name = $"Idempotent Product {Guid.NewGuid():N}",
            Description = "Concurrent duplicate test",
            Price = 150.00m,
            Stock = 10
        };

        // Fire two concurrent POST requests with the exact same Idempotency-Key & payload
        HttpRequestMessage BuildCreateRequest(object body)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "api/v1/Products")
            {
                Content = JsonContent.Create(body)
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            req.Headers.Add("Idempotency-Key", idempotencyKey);
            return req;
        }

        using var req1 = BuildCreateRequest(payload);
        using var req2 = BuildCreateRequest(payload);

        var responses = await Task.WhenAll(client.SendAsync(req1), client.SendAsync(req2));

        responses[0].IsSuccessStatusCode.ShouldBeTrue();
        responses[1].IsSuccessStatusCode.ShouldBeTrue();

        var res1 = await responses[0].Content.ReadFromJsonAsync<Result<Guid>>();
        var res2 = await responses[1].Content.ReadFromJsonAsync<Result<Guid>>();

        res1.ShouldNotBeNull();
        res2.ShouldNotBeNull();
        res1!.Data.ShouldBe(res2!.Data);

        // Reuse the SAME Idempotency-Key with a DIFFERENT payload -> must return 422 UnprocessableEntity
        using var tamperedReq = BuildCreateRequest(new
        {
            Name = "Different Payload Under Same Key",
            Description = "Concurrent duplicate test",
            Price = 999.00m,
            Stock = 1
        });
        using var tamperedResp = await client.SendAsync(tamperedReq);
        tamperedResp.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }
#endif

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("api/v1/Auth/login", new { Email = email, Password = password });
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<AuthTokenDto>();
        return body!.AccessToken;
    }

    private record AuthTokenDto(string AccessToken);

    private sealed class LoopbackRemoteIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (ctx, nxt) =>
                {
                    ctx.Connection.RemoteIpAddress ??= IPAddress.Loopback;
                    await nxt();
                });
                next(app);
            };
        }
    }
}
