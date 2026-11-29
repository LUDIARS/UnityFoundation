using System.Text.RegularExpressions;

namespace Foundation.Melpomene
{
    /// <summary>
    /// Masks secrets and personal data in logs before they leave the machine:
    /// GLab-UnityHub tokens (<c>glu_…</c>), e-mail addresses, and the user name in Windows
    /// profile paths (<c>C:\Users\&lt;name&gt;\</c>, also with forward slashes). Pure — test target.
    /// </summary>
    public static class MelpomeneLogRedactor
    {
        public const string TokenMask = "glu_[REDACTED]";
        public const string EmailMask = "[REDACTED_EMAIL]";
        public const string UserMask = "[USER]";

        static readonly Regex Token = new Regex(@"glu_[A-Za-z0-9_\-]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        static readonly Regex Email = new Regex(
            @"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        // Drive letter, separator, "Users", separator, then the account name up to the next separator.
        static readonly Regex WindowsUserPath = new Regex(
            @"(?<prefix>\b[A-Za-z]:[\\/]+Users[\\/]+)(?<user>[^\\/\r\n""'<>|:*?]+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static string Redact(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // Tokens first: a token-looking string inside an address or path must not survive partially.
            var result = Token.Replace(text, TokenMask);
            result = Email.Replace(result, EmailMask);
            result = WindowsUserPath.Replace(result, m => m.Groups["prefix"].Value + UserMask);
            return result;
        }
    }
}
