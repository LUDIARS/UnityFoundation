namespace Foundation.GLabHubEditor
{
    /// <summary>One tab of the GLab Hub window.</summary>
    public interface IGLabHubWindowTab
    {
        string Title { get; }

        /// <summary>Called when the tab becomes visible (load data, subscribe).</summary>
        void OnShow();

        /// <summary>Called when another tab is selected or the window closes (unsubscribe).</summary>
        void OnHide();

        void OnGUI();
    }
}
