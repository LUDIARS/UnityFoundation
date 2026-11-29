namespace Foundation.GLabHub
{
    /// <summary>Overall result of a connectivity check. Values double as process exit codes in batchmode.</summary>
    public enum GLabHubCheckOutcome
    {
        Ok = 0,

        /// <summary>URL or token missing / malformed — nothing was sent.</summary>
        ConfigMissing = 2,

        /// <summary>The Hub could not be reached (DNS, refused, TLS, tunnel down).</summary>
        ConnectFailed = 3,

        /// <summary>Close 4401: token unknown, revoked or expired.</summary>
        Unauthorized = 4,

        /// <summary>Close 4403: connecting from outside Japan (geo block), or not a GLab member.</summary>
        Forbidden = 5,

        /// <summary>Anything else (timeout, error frame, unexpected exception).</summary>
        Failed = 6,
    }
}
