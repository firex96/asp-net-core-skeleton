using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AspNetCoreSkeletonApplication.Common.Web;
using AspNetCoreSkeletonApplication.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace AspNetCoreSkeletonApplication.IntegrationTests;

/// <summary>
/// 패스키 API 의 서버 쪽 — 옵션 JSON(RP ID 는 <c>App:PublicOrigin</c> 의 호스트), 잘못된 세리머니 결과의 거절, 관리 API.
/// 실제 등록 · 로그인 세리머니는 브라우저 테스트(가상 인증기)가 본다.
/// </summary>
[Collection(InfrastructureCollection.Name)]
public class PasskeyTests(InfrastructureFixture infrastructure) : IAsyncLifetime
{
    private const string Database = "passkey";

    private WebApplicationFactory<Program> _factory = null!;

    public async ValueTask InitializeAsync()
    {
        await infrastructure.RecreateDatabaseAsync(Database);
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => infrastructure.ConfigureApp(builder, Database));
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task LoginOptions_AreForThisSite_AndNameNoUser()
    {
        var response = await _factory.CreateClient(TestUsers.Https).PostAsync("/api/auth/passkey/options", null, Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var options = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(new Uri(InfrastructureFixture.PublicOrigin).Host, options.GetProperty("rpId").GetString());
        Assert.False(string.IsNullOrEmpty(options.GetProperty("challenge").GetString()));
        Assert.True(!options.TryGetProperty("allowCredentials", out var allowed) || allowed.GetArrayLength() == 0);
    }

    [Fact]
    public async Task Login_WithABrokenCredential_Is401()
    {
        var client = _factory.CreateClient(TestUsers.Https);
        await client.PostAsync("/api/auth/passkey/options", null, Token);

        var response = await client.PostAsJsonAsync("/api/auth/passkey/login", new { credential = "{\"id\":\"AAAA\",\"type\":\"public-key\"}" }, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me", Token)).StatusCode);
    }

    [Fact]
    public async Task Management_CreatesOptionsForTheUser_AndRejectsBrokenOrUnknownPasskeys()
    {
        var (client, userId) = await TestUsers.SignInAsync(_factory, "passkey-manager@example.com", administrator: false);

        var options = await (await client.PostAsync("/api/account/passkeys/options", null, Token)).Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(new Uri(InfrastructureFixture.PublicOrigin).Host, options.GetProperty("rp").GetProperty("id").GetString());
        Assert.Equal("passkey-manager@example.com", options.GetProperty("user").GetProperty("name").GetString());

        var broken = await client.PostAsJsonAsync("/api/account/passkeys", new { credential = "{\"id\":\"AAAA\",\"type\":\"public-key\"}", name = "노트북" }, Token);
        Assert.Equal(HttpStatusCode.BadRequest, broken.StatusCode);

        Assert.Empty((await client.GetFromJsonAsync<JsonElement>("/api/account/passkeys", Token)).EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/account/passkeys/AAAA", Token)).StatusCode);
        Assert.True(userId > 0);
    }

    [Fact]
    public async Task Management_BrokenPasskey_LogsOnlyTheFailureType()
    {
        // 확인 실패 예외의 메시지는 브라우저가 보낸 자격 증명 내용을 담을 수 있다 — 로그에는 실패 종류만 남는다
        await using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddFakeLogging()));
        var (client, _) = await TestUsers.SignInAsync(factory, "passkey-logger@example.com", administrator: false);
        await client.PostAsync("/api/account/passkeys/options", null, Token);
        var collector = factory.Services.GetFakeLogCollector();
        collector.Clear();

        var broken = await client.PostAsJsonAsync("/api/account/passkeys", new { credential = "{\"id\":\"LEAK-MARKER\",\"type\":\"public-key\"}", name = "노트북" }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, broken.StatusCode);
        var record = Assert.Single(collector.GetSnapshot(), r => r.Category == typeof(PasskeyEndpoints).FullName);
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Null(record.Exception);
        Assert.StartsWith("패스키 등록 확인 실패 — ", record.Message);
        Assert.DoesNotContain("LEAK-MARKER", record.Message);
    }

    [Fact]
    public async Task Management_NeedsASession()
    {
        var response = await _factory.CreateClient(TestUsers.Https).GetAsync("/api/account/passkeys", Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
