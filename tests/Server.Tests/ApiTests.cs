using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TUnit.Assertions;
using TUnit.Core;

namespace Server.Tests;

public class ApiTests
{
    [Test]
    public async Task Register_Login_Me_Roundtrip_Works()
    {
        await using var app = new WebApplicationFactory<Program>();
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var email = $"user{Guid.NewGuid():N}@test.local";
        var password = "P@ssw0rd!";

        var reg = await client.PostAsJsonAsync("/api/v1/auth/register", new { email, password });
        await Assert.That(reg.StatusCode).IsEqualTo(HttpStatusCode.Created);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        await Assert.That(login.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var me = await client.GetAsync("/api/v1/auth/me");
        await Assert.That(me.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Todos_Etag_Revalidation_Returns_304()
    {
        await using var app = new WebApplicationFactory<Program>();
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var email = $"user{Guid.NewGuid():N}@test.local";
        var password = "P@ssw0rd!";
        await client.PostAsJsonAsync("/api/v1/auth/register", new { email, password });
        await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

        var first = await client.GetAsync("/api/v1/todos");
        await Assert.That(first.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var etag = first.Headers.ETag?.Tag ?? first.Headers.GetValues("ETag").FirstOrDefault();
        await Assert.That(etag).IsNotNull();

        var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/todos");
        req.Headers.TryAddWithoutValidation("If-None-Match", etag);
        var second = await client.SendAsync(req);
        await Assert.That(second.StatusCode).IsEqualTo(HttpStatusCode.NotModified);
    }
}
