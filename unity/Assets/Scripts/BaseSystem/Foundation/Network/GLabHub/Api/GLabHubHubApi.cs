using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Foundation.GLabHub
{
    /// <summary><c>hub.*</c>: identity of the token owner and what the Hub offers.</summary>
    public sealed class GLabHubHubApi
    {
        readonly IGLabHubInvoker _invoker;

        public GLabHubHubApi(IGLabHubInvoker invoker)
        {
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
        }

        public async UniTask<GLabHubWhoAmI> WhoAmIAsync(CancellationToken ct = default)
        {
            var result = await _invoker.InvokeAsync(GLabHubMethods.HubWhoAmI, null, ct);
            return GLabHubWhoAmI.FromJson(result);
        }

        public async UniTask<GLabHubCapabilities> CapabilitiesAsync(CancellationToken ct = default)
        {
            var result = await _invoker.InvokeAsync(GLabHubMethods.HubCapabilities, null, ct);
            return GLabHubCapabilities.FromJson(result);
        }
    }
}
