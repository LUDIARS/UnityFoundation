using System;
using System.Security.Cryptography;

namespace Foundation.Tests.Editor.GLabHub
{
    /// <summary>
    /// Random tokens in the Hub's format (<c>glu_</c> + base64url of 32 random bytes).
    /// Never use literal tokens in tests: they look like leaked secrets to scanners.
    /// </summary>
    static class GLabHubTestTokens
    {
        public static string NewToken()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return "glu_" + Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
