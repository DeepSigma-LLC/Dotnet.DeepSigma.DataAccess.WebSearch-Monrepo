namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>The error codes Brave documents for its <c>error.code</c> field.</summary>
public static class BraveErrorCodes
{
    /// <summary>The API key is invalid (HTTP 422).</summary>
    public const string SubscriptionTokenInvalid = "SUBSCRIPTION_TOKEN_INVALID";

    /// <summary>No plan was found for the API key (HTTP 404).</summary>
    public const string SubscriptionNotFound = "SUBSCRIPTION_NOT_FOUND";

    /// <summary>The key may not use this resource (HTTP 403).</summary>
    public const string ResourceNotAllowed = "RESOURCE_NOT_ALLOWED";

    /// <summary>The plan does not include this endpoint or option (HTTP 400).</summary>
    public const string OptionNotInPlan = "OPTION_NOT_IN_PLAN";

    /// <summary>The per-second rate limit was hit (HTTP 429). Retry after about a second.</summary>
    public const string RateLimited = "RATE_LIMITED";

    /// <summary>The monthly quota is used up (HTTP 429). Retrying won't help until it resets.</summary>
    public const string QuotaLimited = "QUOTA_LIMITED";

    /// <summary>A user-set monthly usage limit was reached (HTTP 402).</summary>
    public const string UsageLimitExceeded = "USAGE_LIMIT_EXCEEDED";

    /// <summary>The prepaid credit balance is too low (HTTP 402).</summary>
    public const string CreditExhausted = "CREDIT_EXHAUSTED";

    /// <summary>A URL in the request is invalid.</summary>
    public const string InvalidUrl = "INVALID_URL";

    /// <summary>The <c>Api-Version</c> header names a version the endpoint does not have (HTTP 404).</summary>
    public const string ApiVersionNotFound = "API_VERSION_NOT_FOUND";

    /// <summary>An internal Brave error.</summary>
    public const string Internal = "INTERNAL";
}
