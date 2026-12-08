using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SiteDiary.Api.DTOs.Auth;

namespace SiteDiary.Tests.Integration;

public class AuthTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task T01_Login_ValidAndInvalidCredentials_BehavesAsExpected()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        // 1. Invalid password -> 401 and no auth cookie
        var invalidResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "engineer1@example.test",
            Password = "WrongPassword123!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
        Assert.False(invalidResponse.Headers.Contains("Set-Cookie"));

        // 2. Valid credentials -> 200, auth cookie set, GET /api/auth/me returns role
        var validResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "engineer1@example.test",
            Password = "Test@12345!"
        });

        Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
        Assert.True(validResponse.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.Contains(cookies, c => c.StartsWith("SiteDiary.Auth="));

        var meResponse = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);

        var me = await meResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(me);
        Assert.Equal("engineer1@example.test", me.Email);
        Assert.Equal("SiteEngineer", me.Role);
    }
}