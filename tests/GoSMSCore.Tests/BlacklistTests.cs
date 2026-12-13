using System.Net;
using System.Text;
using System.Text.Json;
using GoSMSCore;
using GoSMSCore.Exceptions;
using GoSMSCore.Models;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using Xunit;

namespace GoSMSCore.Tests;

public class BlacklistTests
{
    private const string ApiKey = "test-api-key";

    private readonly GoSmsClientOptions _options = new()
    {
        ApiKey = ApiKey,
        Sender = "TestBrand",
        BaseUrl = "https://api.gosms.ge/api"
    };

    /// <summary>A captured request, with its body read while the request is still alive.</summary>
    private sealed record Captured(HttpMethod Method, Uri Uri, string? ContentType, string? Body, HttpRequestMessage Request);

    private (GoSmsClient client, List<Captured> requests) CreateClient(params HttpResponseMessage[] responses)
    {
        var requests = new List<Captured>();
        var queue = new Queue<HttpResponseMessage>(responses);
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>(async (req, _) =>
            {
                var body = req.Content == null ? null : await req.Content.ReadAsStringAsync();
                requests.Add(new Captured(req.Method, req.RequestUri!, req.Content?.Headers.ContentType?.MediaType, body, req));
                return queue.Dequeue();
            });

        var httpClient = new HttpClient(handler.Object) { BaseAddress = new Uri(_options.BaseUrl) };
        return (new GoSmsClient(httpClient, Options.Create(_options)), requests);
    }

    private static HttpResponseMessage Json(object body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };

    private static HttpResponseMessage EmptyPage(string nextCursor = "") =>
        Json(new { success = true, items = Array.Empty<object>(), nextCursor });

    private static object Item(string number, string updatedAt, bool deleted = false, string? destinationAddr = null) =>
        new { number, destinationAddr, createdAt = "2026-12-01T10:00:00Z", updatedAt, deleted };

    private static void AssertKeyInHeaderOnly(Captured req)
    {
        Assert.Equal(ApiKey, Assert.Single(req.Request.Headers.GetValues("X-Api-Key")));
        Assert.DoesNotContain("api_key", req.Uri.Query);
        Assert.DoesNotContain(ApiKey, req.Uri.Query);
        if (req.Body != null)
        {
            Assert.DoesNotContain("api_key", req.Body);
            Assert.DoesNotContain(ApiKey, req.Body);
        }
    }

    #region Check

    [Fact]
    public async Task Check_PostsNumbersWithKeyInHeader()
    {
        var (client, requests) = CreateClient(Json(new
        {
            success = true,
            results = new object[]
            {
                new { input = "995555123456", number = "995555123456", blocked = true },
                new { input = "abc", blocked = false, invalid = true }
            }
        }));

        var result = await client.BlacklistCheckAsync(new[] { "995555123456", "abc" }, "995322000000");

        var req = Assert.Single(requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Equal("https://api.gosms.ge/api/public/blacklist/check", req.Uri.AbsoluteUri);
        Assert.Equal("application/json", req.ContentType);
        AssertKeyInHeaderOnly(req);

        using var doc = JsonDocument.Parse(req.Body!);
        Assert.Equal(new[] { "995555123456", "abc" }, doc.RootElement.GetProperty("numbers").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal("995322000000", doc.RootElement.GetProperty("destinationAddr").GetString());

        Assert.True(result.Success);
        Assert.True(result.Results[0].Blocked);
        Assert.Equal("995555123456", result.Results[0].Number);
        Assert.True(result.Results[1].Invalid);
        Assert.Null(result.Results[1].Number);
    }

    [Fact]
    public async Task Check_OmitsDestinationAddr_WhenNull()
    {
        var (client, requests) = CreateClient(Json(new { success = true, results = Array.Empty<object>() }));

        await client.BlacklistCheckAsync(new List<string> { "995555123456" });

        using var doc = JsonDocument.Parse(requests.Single().Body!);
        Assert.False(doc.RootElement.TryGetProperty("destinationAddr", out _));
    }

    [Fact]
    public async Task Check_Validation()
    {
        var (client, requests) = CreateClient();

        await Assert.ThrowsAsync<ArgumentNullException>(() => client.BlacklistCheckAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistCheckAsync(Array.Empty<string>()));
        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistCheckAsync(Numbers(1001)));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.BlacklistCheckAsync(new[] { "995555123456", null! }));
        Assert.Empty(requests);
    }

    [Fact]
    public async Task Check_AcceptsMaximumBatch()
    {
        var (client, requests) = CreateClient(Json(new { success = true, results = Array.Empty<object>() }));
        await client.BlacklistCheckAsync(Numbers(1000));
        Assert.Single(requests);
    }

    #endregion

    #region List

    [Fact]
    public async Task List_NoOptions_SendsGetWithoutQueryOrBody()
    {
        var (client, requests) = CreateClient(Json(new
        {
            success = true,
            items = new[] { Item("995555123456", "2026-12-01T10:00:00Z", destinationAddr: "995322000000") },
            nextCursor = ""
        }));

        var page = await client.BlacklistListAsync();

        var req = Assert.Single(requests);
        Assert.Equal(HttpMethod.Get, req.Method);
        Assert.Equal("https://api.gosms.ge/api/public/blacklist", req.Uri.AbsoluteUri);
        Assert.Null(req.Body);
        AssertKeyInHeaderOnly(req);

        var item = Assert.Single(page.Items);
        Assert.Equal("995555123456", item.Number);
        Assert.Equal("995322000000", item.DestinationAddr);
        Assert.False(item.Deleted);
        Assert.Equal("", page.NextCursor);
    }

    [Fact]
    public async Task List_DestinationAddrNull_IsOmitted()
    {
        var (client, requests) = CreateClient(EmptyPage());

        await client.BlacklistListAsync(new BlacklistListOptions { DestinationAddr = null, Limit = 10 });

        Assert.Equal("?limit=10", requests.Single().Uri.Query);
    }

    [Fact]
    public async Task List_DestinationAddrEmpty_IsSentAsEmptyParam()
    {
        var (client, requests) = CreateClient(EmptyPage());

        await client.BlacklistListAsync(new BlacklistListOptions { DestinationAddr = "" });

        Assert.Equal("?destinationAddr=", requests.Single().Uri.Query);
    }

    [Fact]
    public async Task List_AllParams_AreEncoded()
    {
        var (client, requests) = CreateClient(EmptyPage());

        await client.BlacklistListAsync(new BlacklistListOptions
        {
            DestinationAddr = "995322000000",
            Number = "99555",
            UpdatedSince = "2026-12-01T10:00:00+04:00",
            Cursor = "abc/def=",
            Limit = 500
        });

        Assert.Equal(
            "?destinationAddr=995322000000&number=99555&updatedSince=2026-12-01T10%3A00%3A00%2B04%3A00&cursor=abc%2Fdef%3D&limit=500",
            requests.Single().Uri.Query);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    [InlineData(-1)]
    public async Task List_LimitOutOfRange_Throws(int limit)
    {
        var (client, requests) = CreateClient();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            client.BlacklistListAsync(new BlacklistListOptions { Limit = limit }));
        Assert.Empty(requests);
    }

    [Fact]
    public async Task List_DeletedEntries_AreMapped()
    {
        var (client, _) = CreateClient(Json(new
        {
            success = true,
            items = new[] { Item("995555123456", "2026-12-02T10:00:00Z", deleted: true) },
            nextCursor = "next"
        }));

        var page = await client.BlacklistListAsync(new BlacklistListOptions { UpdatedSince = "2026-12-01T00:00:00Z" });

        Assert.True(page.Items.Single().Deleted);
        Assert.Null(page.Items.Single().DestinationAddr);
        Assert.Equal("next", page.NextCursor);
    }

    [Fact]
    public async Task ManualPagination_FollowsNextCursorUntilEmpty()
    {
        var (client, requests) = CreateClient(
            Json(new { success = true, items = new[] { Item("995555000001", "t1") }, nextCursor = "c1" }),
            Json(new { success = true, items = new[] { Item("995555000002", "t2") }, nextCursor = "c2" }),
            Json(new { success = true, items = new[] { Item("995555000003", "t3") }, nextCursor = "" }));

        var numbers = new List<string>();
        string? cursor = null;
        do
        {
            var page = await client.BlacklistListAsync(new BlacklistListOptions { Cursor = cursor, Limit = 1 });
            numbers.AddRange(page.Items.Select(i => i.Number));
            cursor = page.NextCursor;
        } while (!string.IsNullOrEmpty(cursor));

        Assert.Equal(new[] { "995555000001", "995555000002", "995555000003" }, numbers);
        Assert.Equal(new[] { "?limit=1", "?cursor=c1&limit=1", "?cursor=c2&limit=1" }, requests.Select(r => r.Uri.Query));
    }

#if NET8_0_OR_GREATER
    [Fact]
    public async Task ListAll_WalksPagesUntilEmptyCursor_AndKeepsFilters()
    {
        var (client, requests) = CreateClient(
            Json(new { success = true, items = new[] { Item("995555000001", "t1"), Item("995555000002", "t2") }, nextCursor = "c1" }),
            Json(new { success = true, items = Array.Empty<object>(), nextCursor = "c2" }),
            Json(new { success = true, items = new[] { Item("995555000003", "t3", deleted: true) }, nextCursor = "" }));

        var options = new BlacklistListOptions { DestinationAddr = "", UpdatedSince = "t0" };
        var items = new List<BlacklistListItem>();
        await foreach (var item in client.BlacklistListAllAsync(options))
            items.Add(item);

        Assert.Equal(new[] { "995555000001", "995555000002", "995555000003" }, items.Select(i => i.Number));
        Assert.True(items[2].Deleted);
        Assert.Equal(
            new[]
            {
                "?destinationAddr=&updatedSince=t0",
                "?destinationAddr=&updatedSince=t0&cursor=c1",
                "?destinationAddr=&updatedSince=t0&cursor=c2"
            },
            requests.Select(r => r.Uri.Query));
        Assert.Null(options.Cursor); // caller's options are not modified
    }

    [Fact]
    public async Task ListAll_StopsWithinAFetchedPage_WhenCancelled()
    {
        // Single (last) page: no further request would observe the token.
        var (client, requests) = CreateClient(
            Json(new { success = true, items = new[] { Item("995555000001", "t1"), Item("995555000002", "t2"), Item("995555000003", "t3") }, nextCursor = "" }));

        using var cts = new CancellationTokenSource();
        var seen = new List<string>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var item in client.BlacklistListAllAsync(null, cts.Token))
            {
                seen.Add(item.Number);
                cts.Cancel();
            }
        });

        Assert.Equal(new[] { "995555000001" }, seen);
        Assert.Single(requests);
    }
#endif

    #endregion

    #region Add / Remove

    [Fact]
    public async Task Add_PostsEntries()
    {
        var (client, requests) = CreateClient(Json(new
        {
            success = true,
            results = new object[]
            {
                new { input = "995555123456", number = "995555123456", status = "added" },
                new { input = "995555654321", number = "995555654321", destinationAddr = "995322000000", status = "exists" },
                new { input = "x", status = "invalid", error = "invalid number" }
            }
        }));

        var result = await client.BlacklistAddAsync(new[]
        {
            new BlacklistEntry("995555123456"),
            new BlacklistEntry("995555654321", "995322000000"),
            new BlacklistEntry("x")
        });

        var req = Assert.Single(requests);
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Equal("https://api.gosms.ge/api/public/blacklist", req.Uri.AbsoluteUri);
        AssertKeyInHeaderOnly(req);

        using var doc = JsonDocument.Parse(req.Body!);
        var entries = doc.RootElement.GetProperty("entries").EnumerateArray().ToList();
        Assert.Equal("995555123456", entries[0].GetProperty("number").GetString());
        Assert.False(entries[0].TryGetProperty("destinationAddr", out _));
        Assert.Equal("995322000000", entries[1].GetProperty("destinationAddr").GetString());

        Assert.Equal(BlacklistRowStatus.Added, result.Results[0].Status);
        Assert.Equal(BlacklistRowStatus.Exists, result.Results[1].Status);
        Assert.Equal("995322000000", result.Results[1].DestinationAddr);
        Assert.Equal(BlacklistRowStatus.Invalid, result.Results[2].Status);
        Assert.Equal("invalid number", result.Results[2].Error);
    }

    [Fact]
    public async Task Remove_SendsDeleteWithJsonBody()
    {
        var (client, requests) = CreateClient(Json(new
        {
            success = true,
            results = new object[]
            {
                new { input = "995555123456", number = "995555123456", status = "removed" },
                new { input = "995555654321", number = "995555654321", status = "not_found" }
            }
        }));

        var result = await client.BlacklistRemoveAsync(new[]
        {
            new BlacklistEntry("995555123456", "995322000000"),
            new BlacklistEntry("995555654321")
        });

        var req = Assert.Single(requests);
        Assert.Equal(HttpMethod.Delete, req.Method);
        Assert.Equal("https://api.gosms.ge/api/public/blacklist", req.Uri.AbsoluteUri);
        Assert.Equal("application/json", req.ContentType);
        Assert.NotNull(req.Body);
        AssertKeyInHeaderOnly(req);

        using var doc = JsonDocument.Parse(req.Body!);
        var entries = doc.RootElement.GetProperty("entries").EnumerateArray().ToList();
        Assert.Equal(2, entries.Count);
        Assert.Equal("995322000000", entries[0].GetProperty("destinationAddr").GetString());

        Assert.Equal(BlacklistRowStatus.Removed, result.Results[0].Status);
        Assert.Equal(BlacklistRowStatus.NotFound, result.Results[1].Status);
    }

    [Fact]
    public async Task AddAndRemove_Validation()
    {
        var (client, requests) = CreateClient(
            Json(new { success = true, results = Array.Empty<object>() }),
            Json(new { success = true, results = Array.Empty<object>() }));

        await Assert.ThrowsAsync<ArgumentNullException>(() => client.BlacklistAddAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistAddAsync(Array.Empty<BlacklistEntry>()));
        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistAddAsync(Entries(1001)));
        await Assert.ThrowsAsync<ArgumentNullException>(() => client.BlacklistAddAsync(new BlacklistEntry[] { null! }));

        await Assert.ThrowsAsync<ArgumentNullException>(() => client.BlacklistRemoveAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistRemoveAsync(Array.Empty<BlacklistEntry>()));
        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistRemoveAsync(Entries(101)));
        Assert.Throws<ArgumentNullException>(() => new BlacklistEntry(null!));
        Assert.Empty(requests);

        await client.BlacklistAddAsync(Entries(1000));
        await client.BlacklistRemoveAsync(Entries(100));
        Assert.Equal(2, requests.Count);
    }

    [Fact]
    public async Task Validation_RejectsOversizedLazySequence_WithoutExhaustingIt()
    {
        var (client, requests) = CreateClient();
        var pulled = 0;
        IEnumerable<BlacklistEntry> Endless()
        {
            for (var i = 0; ; i++)
            {
                pulled++;
                yield return new BlacklistEntry("9955550" + i.ToString("D5"));
            }
        }

        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistRemoveAsync(Endless()));
        Assert.Equal(101, pulled); // max (100) + 1, never the whole sequence

        pulled = 0;
        await Assert.ThrowsAsync<ArgumentException>(() => client.BlacklistAddAsync(Endless()));
        Assert.Equal(1001, pulled);
        Assert.Empty(requests);
    }

    #endregion

    #region Errors and headers

    [Theory]
    [InlineData(GoSmsErrorCode.BlacklistDeleteLimitReached, 117)]
    [InlineData(GoSmsErrorCode.TemporarilyUnavailable, 118)]
    [InlineData(GoSmsErrorCode.BlacklistPermissionDenied, 119)]
    public async Task Errors_ArePassedThrough(int constant, int code)
    {
        Assert.Equal(code, constant);
        var response = Json(new { errorCode = code, message = "blacklist error" }, HttpStatusCode.BadRequest);
        response.Headers.TryAddWithoutValidation("Retry-After", "30");
        var (client, _) = CreateClient(response);

        var ex = await Assert.ThrowsAsync<GoSmsApiException>(() =>
            client.BlacklistRemoveAsync(new[] { new BlacklistEntry("995555123456") }));

        Assert.Equal(code, ex.ErrorCode);
        Assert.Equal("blacklist error", ex.ErrorMessage);
        Assert.Equal(30, ex.RetryAfter);
    }

    [Fact]
    public async Task Errors_OnListAndCheck_ArePassedThrough()
    {
        var (client, _) = CreateClient(
            Json(new { errorCode = 119, message = "no read permission" }, HttpStatusCode.BadRequest),
            Json(new { errorCode = 113, message = "invalid destinationAddr" }, HttpStatusCode.BadRequest));

        var listEx = await Assert.ThrowsAsync<GoSmsApiException>(() => client.BlacklistListAsync());
        Assert.Equal(GoSmsErrorCode.BlacklistPermissionDenied, listEx.ErrorCode);

        var checkEx = await Assert.ThrowsAsync<GoSmsApiException>(() => client.BlacklistCheckAsync(new[] { "995555123456" }, "bad"));
        Assert.Equal(GoSmsErrorCode.InvalidNoSmsNumber, checkEx.ErrorCode);
    }

    [Fact]
    public async Task UserAgent_SentOnBlacklistRequests()
    {
        var (client, requests) = CreateClient(EmptyPage());

        await client.BlacklistListAsync();

        var ua = string.Join(" ", requests.Single().Request.Headers.GetValues("User-Agent"));
        Assert.Matches(@"^gosms-dotnet/\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)? dotnet/\d+\.\d+\.\d+(\.\d+)?$", ua);
        Assert.Equal(SdkUserAgent.Value, ua);
    }

    [Fact]
    public async Task ExistingEndpoints_StillSendApiKeyInBody_NotHeader()
    {
        var (client, requests) = CreateClient(Json(new { success = true, balance = 5 }));

        await client.CheckBalanceAsync();

        var req = requests.Single();
        Assert.False(req.Request.Headers.Contains("X-Api-Key"));
        using var doc = JsonDocument.Parse(req.Body!);
        Assert.Equal(ApiKey, doc.RootElement.GetProperty("api_key").GetString());
    }

    #endregion

    private static string[] Numbers(int count) =>
        Enumerable.Range(0, count).Select(i => $"9955550{i:D5}").ToArray();

    private static BlacklistEntry[] Entries(int count) =>
        Numbers(count).Select(n => new BlacklistEntry(n)).ToArray();
}
