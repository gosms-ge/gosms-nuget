using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GoSMSCore.Exceptions;
using GoSMSCore.Models;
using Microsoft.Extensions.Options;

namespace GoSMSCore;

public class GoSmsClient : IGoSmsClient
{
    private readonly HttpClient _httpClient;
    private readonly GoSmsClientOptions _options;

    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GoSmsClient(HttpClient httpClient, IOptions<GoSmsClientOptions> options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<SmsSendResponse> SendAsync(string phoneNumber, string text, bool urgent = false, CancellationToken ct = default)
    {
        if (phoneNumber is null) throw new ArgumentNullException(nameof(phoneNumber));
        if (text is null) throw new ArgumentNullException(nameof(text));

        var payload = new Dictionary<string, object>
        {
            ["api_key"] = _options.ApiKey,
            ["from"] = _options.Sender,
            ["to"] = phoneNumber,
            ["text"] = text,
            ["urgent"] = urgent
        };

        var (result, _) = await PostAsync<SmsSendResponse>("/sendsms", payload, ct);
        return result;
    }

    public async Task<SendBulkSmsResponse> SendBulkAsync(string[] phoneNumbers, string text, bool urgent = false, string? noSmsNumber = null, CancellationToken ct = default)
    {
        if (phoneNumbers is null) throw new ArgumentNullException(nameof(phoneNumbers));
        if (text is null) throw new ArgumentNullException(nameof(text));

        if (phoneNumbers.Length == 0)
            throw new ArgumentException("At least one phone number is required.", nameof(phoneNumbers));

        var payload = new Dictionary<string, object>
        {
            ["api_key"] = _options.ApiKey,
            ["from"] = _options.Sender,
            ["to"] = phoneNumbers,
            ["text"] = text,
            ["urgent"] = urgent
        };

        if (noSmsNumber != null)
            payload["noSmsNumber"] = noSmsNumber;

        var (result, _) = await PostAsync<SendBulkSmsResponse>("/sendbulk", payload, ct);
        return result;
    }

    public async Task<OtpSendResponse> SendOtpAsync(string phoneNumber, CancellationToken ct = default)
    {
        if (phoneNumber is null) throw new ArgumentNullException(nameof(phoneNumber));

        var payload = new Dictionary<string, object>
        {
            ["api_key"] = _options.ApiKey,
            ["phone"] = phoneNumber
        };

        var (result, headers) = await PostAsync<OtpSendResponse>("/otp/send", payload, ct);
        result.RateLimitInfo = RateLimitInfo.FromHeaders(headers);
        return result;
    }

    public async Task<OtpVerifyResponse> VerifyOtpAsync(string phoneNumber, string hash, string code, CancellationToken ct = default)
    {
        if (phoneNumber is null) throw new ArgumentNullException(nameof(phoneNumber));
        if (hash is null) throw new ArgumentNullException(nameof(hash));
        if (code is null) throw new ArgumentNullException(nameof(code));

        var payload = new Dictionary<string, object>
        {
            ["api_key"] = _options.ApiKey,
            ["phone"] = phoneNumber,
            ["hash"] = hash,
            ["code"] = code
        };

        var (result, headers) = await PostAsync<OtpVerifyResponse>("/otp/verify", payload, ct);
        result.RateLimitInfo = RateLimitInfo.FromHeaders(headers);
        return result;
    }

    public async Task<CheckStatusResponse> CheckStatusAsync(int messageId, CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object>
        {
            ["api_key"] = _options.ApiKey,
            ["messageId"] = messageId
        };

        var (result, _) = await PostAsync<CheckStatusResponse>("/checksms", payload, ct);
        return result;
    }

    public async Task<BalanceResponse> CheckBalanceAsync(CancellationToken ct = default)
    {
        var payload = new Dictionary<string, object>
        {
            ["api_key"] = _options.ApiKey
        };

        var (result, _) = await PostAsync<BalanceResponse>("/sms-balance", payload, ct);
        return result;
    }

    public async Task<SenderCreateResponse> CreateSenderAsync(string name, CancellationToken ct = default)
    {
        if (name is null) throw new ArgumentNullException(nameof(name));

        var payload = new Dictionary<string, object>
        {
            ["api_key"] = _options.ApiKey,
            ["name"] = name
        };

        var (result, _) = await PostAsync<SenderCreateResponse>("/sender", payload, ct);
        return result;
    }

    private const string BlacklistPath = "/public/blacklist";
    private const int BlacklistCheckMax = 1000;
    private const int BlacklistAddMax = 1000;
    private const int BlacklistRemoveMax = 100;
    private const int BlacklistListLimitMax = 500;

    /// <inheritdoc />
    public async Task<BlacklistCheckResponse> BlacklistCheckAsync(IEnumerable<string> numbers, string? destinationAddr = null, CancellationToken ct = default)
    {
        var list = RequireItems(numbers, BlacklistCheckMax, nameof(numbers));

        var payload = new Dictionary<string, object> { ["numbers"] = list };
        if (destinationAddr != null)
            payload["destinationAddr"] = destinationAddr;

        var (result, _) = await SendBlacklistAsync<BlacklistCheckResponse>(HttpMethod.Post, BlacklistPath + "/check", null, payload, ct);
        return result;
    }

    /// <inheritdoc />
    public async Task<BlacklistListResponse> BlacklistListAsync(BlacklistListOptions? options = null, CancellationToken ct = default)
    {
        options ??= new BlacklistListOptions();
        if (options.Limit is int limit && (limit < 1 || limit > BlacklistListLimitMax))
            throw new ArgumentOutOfRangeException(nameof(options), limit, $"Limit must be between 1 and {BlacklistListLimitMax}.");

        var query = new List<string>();
        // Tri-state: null leaves the parameter out (all entries); "" sends "destinationAddr=" (entries without a short code).
        if (options.DestinationAddr != null) query.Add("destinationAddr=" + Uri.EscapeDataString(options.DestinationAddr));
        if (!string.IsNullOrEmpty(options.Number)) query.Add("number=" + Uri.EscapeDataString(options.Number!));
        if (!string.IsNullOrEmpty(options.UpdatedSince)) query.Add("updatedSince=" + Uri.EscapeDataString(options.UpdatedSince!));
        if (!string.IsNullOrEmpty(options.Cursor)) query.Add("cursor=" + Uri.EscapeDataString(options.Cursor!));
        if (options.Limit is int l) query.Add("limit=" + l.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var (result, _) = await SendBlacklistAsync<BlacklistListResponse>(HttpMethod.Get, BlacklistPath, string.Join("&", query), null, ct);
        return result;
    }

#if !NETSTANDARD2_0
    /// <inheritdoc />
    public async IAsyncEnumerable<BlacklistListItem> BlacklistListAllAsync(
        BlacklistListOptions? options = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var page = options?.Clone() ?? new BlacklistListOptions();
        while (true)
        {
            var response = await BlacklistListAsync(page, ct);
            foreach (var item in response.Items)
            {
                // The last page makes no further request, so check here too or a cancelled
                // caller would still receive the rest of an already-fetched page.
                ct.ThrowIfCancellationRequested();
                yield return item;
            }

            if (string.IsNullOrEmpty(response.NextCursor))
                yield break;
            page.Cursor = response.NextCursor;
        }
    }
#endif

    /// <inheritdoc />
    public async Task<BlacklistMutationResponse> BlacklistAddAsync(IEnumerable<BlacklistEntry> entries, CancellationToken ct = default)
    {
        var list = RequireItems(entries, BlacklistAddMax, nameof(entries));
        var payload = new Dictionary<string, object> { ["entries"] = list };

        var (result, _) = await SendBlacklistAsync<BlacklistMutationResponse>(HttpMethod.Post, BlacklistPath, null, payload, ct);
        return result;
    }

    /// <inheritdoc />
    public async Task<BlacklistMutationResponse> BlacklistRemoveAsync(IEnumerable<BlacklistEntry> entries, CancellationToken ct = default)
    {
        var list = RequireItems(entries, BlacklistRemoveMax, nameof(entries));
        var payload = new Dictionary<string, object> { ["entries"] = list };

        // DELETE with a JSON body: HttpClient.DeleteAsync has no body overload, so build the request by hand.
        var (result, _) = await SendBlacklistAsync<BlacklistMutationResponse>(HttpMethod.Delete, BlacklistPath, null, payload, ct);
        return result;
    }

    private static List<T> RequireItems<T>(IEnumerable<T> items, int max, string paramName)
    {
        if (items is null) throw new ArgumentNullException(paramName);

        // Read at most max + 1 items: enough to reject an oversized batch without
        // exhausting a large (or unbounded) lazy sequence.
        var list = items.Take(max + 1).ToList();
        if (list.Count == 0)
            throw new ArgumentException("At least one item is required.", paramName);
        if (list.Count > max)
            throw new ArgumentException($"At most {max} items are allowed per request.", paramName);
        if (list.Any(item => item is null))
            throw new ArgumentNullException(paramName, "Items must not be null.");

        return list;
    }

    /// <summary>
    /// Blacklist endpoints authenticate with the X-Api-Key header only; sending api_key in the body or
    /// query is rejected (error 100), so it is never added there.
    /// </summary>
    private Task<(TResponse, System.Net.Http.Headers.HttpResponseHeaders)> SendBlacklistAsync<TResponse>(
        HttpMethod method, string path, string? query, object? body, CancellationToken ct)
    {
        // Not disposed, like HttpClient.PostAsync: JsonContent holds no unmanaged resources.
        var request = new HttpRequestMessage(method, BuildUri(path, query));
        request.Headers.TryAddWithoutValidation("X-Api-Key", _options.ApiKey);
        if (body != null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        return SendRequestAsync<TResponse>(request, ct);
    }

    private async Task<(TResponse, System.Net.Http.Headers.HttpResponseHeaders)> PostAsync<TResponse>(string path, Dictionary<string, object> payload, CancellationToken ct)
    {
        // Not disposed, like HttpClient.PostAsync: JsonContent holds no unmanaged resources.
        var request = new HttpRequestMessage(HttpMethod.Post, BuildUri(path))
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };

        return await SendRequestAsync<TResponse>(request, ct);
    }

    private async Task<(TResponse, System.Net.Http.Headers.HttpResponseHeaders)> SendRequestAsync<TResponse>(HttpRequestMessage request, CancellationToken ct)
    {
        // Identify the SDK unless the caller already set their own User-Agent on the HttpClient.
        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
            request.Headers.TryAddWithoutValidation("User-Agent", SdkUserAgent.Value);

        using var response = await _httpClient.SendAsync(request, ct);
        var headers = response.Headers;

#if NETSTANDARD2_0
        var content = await response.Content.ReadAsStringAsync();
#else
        var content = await response.Content.ReadAsStringAsync(ct);
#endif

        if (!response.IsSuccessStatusCode)
        {
            GoSmsApiError? error = null;
            try
            {
                error = JsonSerializer.Deserialize<GoSmsApiError>(content, JsonOptions);
            }
            catch (JsonException)
            {
                // Response body wasn't valid JSON error
            }

            if (error != null && error.ErrorCode > 0)
            {
                int? retryAfter = ExtractRetryAfter(headers);
                throw GoSmsApiException.FromApiError(error, retryAfter);
            }

            response.EnsureSuccessStatusCode();
        }

        var result = JsonSerializer.Deserialize<TResponse>(content, JsonOptions);

        if (result == null)
        {
            throw new GoSmsApiException(0, "Failed to deserialize API response");
        }

        // Check for error in successful HTTP responses (API returns 200 with error body)
        var errorCheck = JsonSerializer.Deserialize<GoSmsApiError>(content, JsonOptions);
        if (errorCheck != null && errorCheck.ErrorCode > 0)
        {
            int? retryAfter = ExtractRetryAfter(headers);
            throw GoSmsApiException.FromApiError(errorCheck, retryAfter);
        }

        return (result, headers);
    }

    /// <summary>
    /// Joins <paramref name="path"/> onto the client's base URL (the HttpClient's BaseAddress, or
    /// <see cref="GoSmsClientOptions.BaseUrl"/> when none is set). Plain relative resolution would
    /// drop the base path: "https://api.gosms.ge/api" + "/sendsms" resolves to
    /// "https://api.gosms.ge/sendsms", which the API does not serve.
    /// </summary>
    internal Uri BuildUri(string path, string? query = null)
    {
        var baseUrl = _httpClient.BaseAddress?.AbsoluteUri ?? _options.BaseUrl;
        var url = baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
        if (!string.IsNullOrEmpty(query))
            url += "?" + query;
        return new Uri(url, UriKind.Absolute);
    }

    private static int? ExtractRetryAfter(System.Net.Http.Headers.HttpResponseHeaders headers)
    {
        if (headers.TryGetValues("Retry-After", out var values))
        {
            if (int.TryParse(values.FirstOrDefault(), out var seconds))
                return seconds;
        }
        return null;
    }
}
