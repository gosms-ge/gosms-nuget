namespace GoSMSCore;

public static class GoSmsErrorCode
{
    public const int InvalidApiKey = 100;
    public const int InvalidSender = 101;
    public const int InsufficientBalance = 102;
    public const int InvalidParameters = 103;
    public const int MessageNotFound = 104;
    public const int InvalidPhone = 105;
    public const int OtpFailed = 106;
    public const int SenderExists = 107;
    public const int NotConfigured = 108;
    public const int TooManyRequests = 109;
    public const int AccountLocked = 110;
    public const int OtpExpired = 111;
    public const int OtpAlreadyUsed = 112;
    public const int InvalidNoSmsNumber = 113;
    /// <summary>Blacklist: the daily removal limit (1000 per API key, Tbilisi time) is reached.</summary>
    public const int BlacklistDeleteLimitReached = 117;
    /// <summary>Too many requests or the service is temporarily unavailable. Retryable.</summary>
    public const int TemporarilyUnavailable = 118;
    /// <summary>Blacklist: the API key lacks the read, write or delete permission the call needs.</summary>
    public const int BlacklistPermissionDenied = 119;
}
