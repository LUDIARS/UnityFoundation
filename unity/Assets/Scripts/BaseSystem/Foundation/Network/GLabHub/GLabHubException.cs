using System;

namespace Foundation.GLabHub
{
    /// <summary>Failure of a Hub request (wire error frame, timeout or disconnect).</summary>
    public class GLabHubException : Exception
    {
        public GLabHubErrorCode Code { get; }

        /// <summary>Wire code as received (may differ from <see cref="Code"/> when Unknown).</summary>
        public string WireCode { get; }

        public GLabHubException(GLabHubErrorCode code, string message, string wireCode = null)
            : base(string.IsNullOrEmpty(message) ? GLabHubErrorCodes.Describe(code) : message)
        {
            Code = code;
            WireCode = wireCode ?? GLabHubErrorCodes.ToWire(code);
        }
    }
}
