namespace Foundation.GLabHub
{
    /// <summary>One step of a connectivity check (接続 / 認証 + hub.whoami / hub.capabilities).</summary>
    public sealed class GLabHubCheckStep
    {
        public string Name;
        public bool Ok;

        /// <summary>Result summary or failure reason. Never contains the token.</summary>
        public string Detail;

        public GLabHubCheckStep(string name, bool ok, string detail)
        {
            Name = name;
            Ok = ok;
            Detail = detail;
        }

        public override string ToString() => $"{(Ok ? "OK  " : "FAIL")} {Name}: {Detail}";
    }
}
