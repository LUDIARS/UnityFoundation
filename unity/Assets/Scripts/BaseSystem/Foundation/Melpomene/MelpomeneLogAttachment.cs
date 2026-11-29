namespace Foundation.Melpomene
{
    /// <summary>A redacted log attached to a report (sent as <c>{name, contentBase64}</c>).</summary>
    public sealed class MelpomeneLogAttachment
    {
        public string Name;

        /// <summary>Already redacted text (see <see cref="MelpomeneLogRedactor"/>).</summary>
        public string Content;

        public MelpomeneLogAttachment(string name, string content)
        {
            Name = name;
            Content = content ?? string.Empty;
        }
    }
}
