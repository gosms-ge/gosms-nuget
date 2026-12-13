// Live smoke test for the GoSMSCore package. One real request to production with a deliberately
// invalid key, through the SDK's public API exactly as a customer uses it (AddGoSmsClient + DI).
// PASS only when the SDK throws GoSmsApiException with ErrorCode 100 (invalid API key): that proves
// the URL, method, encoding, response parsing and error mapping work end to end.
// Retries (3 attempts, 10 s apart) only on network errors and HTTP 5xx (including a 5xx whose body
// carries a JSON errorCode, which the SDK surfaces as GoSmsApiException).
//
//   dotnet run --project smoke                          # latest GoSMSCore from nuget.org
//   dotnet run --project smoke -p:GoSmsVersion=6.2.0    # a specific version
//   GOSMS_SMOKE_BASE_URL=https://... dotnet run --project smoke
using System.Net;
using System.Reflection;
using GoSMSCore;
using GoSMSCore.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

const string InvalidKey = "invalid-smoke-test-key";
const int Attempts = 3;

var baseUrl = Environment.GetEnvironmentVariable("GOSMS_SMOKE_BASE_URL");
var sdkVersion = typeof(IGoSmsClient).Assembly
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
Console.WriteLine($"GoSMSCore {sdkVersion}, base URL {(string.IsNullOrEmpty(baseUrl) ? "(SDK default)" : baseUrl)}");

var services = new ServiceCollection();
services.AddGoSmsClient(o =>
{
    o.ApiKey = InvalidKey;
    o.Sender = "SMOKE";
    if (!string.IsNullOrEmpty(baseUrl)) o.BaseUrl = baseUrl!;
});
// Record the HTTP status of every response on the SDK's HttpClient. AddGoSmsClient registers it through
// IHttpClientFactory, so a handler added to all factory clients sits in its pipeline (any SDK version).
var lastStatus = new StatusRecorder();
services.ConfigureAll<HttpClientFactoryOptions>(o =>
    o.HttpMessageHandlerBuilderActions.Add(b => b.AdditionalHandlers.Add(new StatusHandler(lastStatus))));
using var provider = services.BuildServiceProvider();
var client = provider.GetRequiredService<IGoSmsClient>();

for (var attempt = 1; attempt <= Attempts; attempt++)
{
    string retryReason;
    lastStatus.Code = null;
    try
    {
        var balance = await client.CheckBalanceAsync();
        return Fail($"call succeeded with an invalid key (balance {balance.Balance}); expected errorCode 100");
    }
    catch (Exception ex) when (lastStatus.Code >= 500)
    {
        // Server-side trouble, whatever the SDK turned it into (e.g. 503 + {"errorCode":118}).
        retryReason = $"HTTP {lastStatus.Code}: {ex.GetType().Name}: {ex.Message}";
    }
    catch (GoSmsApiException ex) when (ex.ErrorCode == GoSmsErrorCode.InvalidApiKey)
    {
        Console.WriteLine($"PASS: errorCode {ex.ErrorCode} ({ex.ErrorMessage})");
        return 0;
    }
    catch (GoSmsApiException ex)
    {
        return Fail($"errorCode {ex.ErrorCode} ({ex.ErrorMessage}); expected 100");
    }
    catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode status && (int)status < 500)
    {
        return Fail($"HTTP {(int)status} {status} without errorCode 100: {ex.Message}");
    }
    catch (HttpRequestException ex)
    {
        retryReason = ex.StatusCode is HttpStatusCode status ? $"HTTP {(int)status}" : $"network error: {ex.Message}";
    }
    catch (TaskCanceledException ex)
    {
        retryReason = $"timeout: {ex.Message}";
    }
    catch (Exception ex)
    {
        return Fail($"{ex.GetType().Name}: {ex.Message}");
    }

    if (attempt == Attempts)
        return Fail($"{retryReason} (after {Attempts} attempts)");
    Console.WriteLine($"attempt {attempt}/{Attempts}: {retryReason}; retrying in 10 s");
    await Task.Delay(TimeSpan.FromSeconds(10));
}
return Fail("unreachable");

static int Fail(string reason)
{
    Console.Error.WriteLine($"FAIL: {reason}");
    return 1;
}

sealed class StatusRecorder
{
    public int? Code;
}

sealed class StatusHandler(StatusRecorder recorder) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var response = await base.SendAsync(request, ct);
        recorder.Code = (int)response.StatusCode;
        return response;
    }
}
