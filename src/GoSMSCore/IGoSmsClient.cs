using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GoSMSCore.Models;

namespace GoSMSCore;

public interface IGoSmsClient
{
    Task<SmsSendResponse> SendAsync(string phoneNumber, string text, bool urgent = false, CancellationToken ct = default);
    Task<SendBulkSmsResponse> SendBulkAsync(string[] phoneNumbers, string text, bool urgent = false, string? noSmsNumber = null, CancellationToken ct = default);
    Task<OtpSendResponse> SendOtpAsync(string phoneNumber, CancellationToken ct = default);
    Task<OtpVerifyResponse> VerifyOtpAsync(string phoneNumber, string hash, string code, CancellationToken ct = default);
    Task<CheckStatusResponse> CheckStatusAsync(int messageId, CancellationToken ct = default);
    Task<BalanceResponse> CheckBalanceAsync(CancellationToken ct = default);
    Task<SenderCreateResponse> CreateSenderAsync(string name, CancellationToken ct = default);

    /// <summary>
    /// Checks whether numbers are blacklisted (opted out). Needs the blacklist <b>read</b> permission
    /// (error 119 otherwise). The API key is sent in the <c>X-Api-Key</c> header.
    /// </summary>
    /// <param name="numbers">1-1000 phone numbers.</param>
    /// <param name="destinationAddr">
    /// Short code (noSmsNumber) to check against. When null, any opt-out in the organization blocks the
    /// number, the same rule /sendsms applies. An invalid short code fails with error 113.
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="ArgumentNullException"><paramref name="numbers"/> or one of its items is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="numbers"/> is empty or has more than 1000 items.</exception>
    Task<BlacklistCheckResponse> BlacklistCheckAsync(IEnumerable<string> numbers, string? destinationAddr = null, CancellationToken ct = default);

    /// <summary>
    /// Reads one page of the blacklist feed, ordered by <c>updatedAt</c>, then id. Needs the blacklist
    /// <b>read</b> permission (error 119 otherwise). The API key is sent in the <c>X-Api-Key</c> header.
    /// <para>
    /// Without <see cref="BlacklistListOptions.UpdatedSince"/> only current entries are returned (a snapshot).
    /// With it, every entry changed at or after that time is returned, including removed ones
    /// (<see cref="BlacklistListItem.Deleted"/> = true). The bound is inclusive, so the last entry of the
    /// previous sync comes back again.
    /// </para>
    /// <para>
    /// Follow <see cref="BlacklistListResponse.NextCursor"/> until it is an empty string, then start the next
    /// sync from the last <see cref="BlacklistListItem.UpdatedAt"/> you saw.
    /// </para>
    /// </summary>
    /// <param name="options">Filters and paging; all optional.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="BlacklistListOptions.Limit"/> is outside 1-500.</exception>
    Task<BlacklistListResponse> BlacklistListAsync(BlacklistListOptions? options = null, CancellationToken ct = default);

#if !NETSTANDARD2_0
    /// <summary>
    /// Iterates over every entry of the blacklist feed, requesting page after page until
    /// <see cref="BlacklistListResponse.NextCursor"/> is empty. Same filters and rules as
    /// <see cref="BlacklistListAsync"/>; <see cref="BlacklistListOptions.Cursor"/>, when set, is the starting page.
    /// </summary>
    /// <param name="options">Filters and paging; all optional. Not modified.</param>
    /// <param name="ct">Cancellation token.</param>
    IAsyncEnumerable<BlacklistListItem> BlacklistListAllAsync(BlacklistListOptions? options = null, CancellationToken ct = default);
#endif

    /// <summary>
    /// Adds numbers to the blacklist so they no longer receive advertising. Needs the blacklist
    /// <b>write</b> permission (error 119 otherwise). The API key is sent in the <c>X-Api-Key</c> header.
    /// Each result's status is <c>added</c>, <c>exists</c> or <c>invalid</c> (see <see cref="BlacklistRowStatus"/>).
    /// </summary>
    /// <param name="entries">1-1000 entries.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entries"/> or one of its items is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="entries"/> is empty or has more than 1000 items.</exception>
    Task<BlacklistMutationResponse> BlacklistAddAsync(IEnumerable<BlacklistEntry> entries, CancellationToken ct = default);

    /// <summary>
    /// Removes numbers from the blacklist. <b>Removing a number lets advertising reach that person again</b>;
    /// only do it when the person asked to receive messages again.
    /// <para>
    /// Needs the blacklist <b>delete</b> permission, which only a GoSMS.ge admin can enable for an API key
    /// (error 119 otherwise). Limits: 100 entries per request and 1000 removals per API key per day,
    /// Tbilisi time (error 117 when the daily limit is reached). The API key is sent in the <c>X-Api-Key</c> header.
    /// </para>
    /// Each result's status is <c>removed</c>, <c>not_found</c> or <c>invalid</c> (see <see cref="BlacklistRowStatus"/>).
    /// </summary>
    /// <param name="entries">1-100 entries.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entries"/> or one of its items is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="entries"/> is empty or has more than 100 items.</exception>
    Task<BlacklistMutationResponse> BlacklistRemoveAsync(IEnumerable<BlacklistEntry> entries, CancellationToken ct = default);
}
