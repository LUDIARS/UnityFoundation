using System;

namespace Foundation.GLabHub
{
    /// <summary>Marshals callbacks from the receive loop back to the thread that owns the client.</summary>
    public interface IGLabHubDispatcher
    {
        void Post(Action action);
    }
}
