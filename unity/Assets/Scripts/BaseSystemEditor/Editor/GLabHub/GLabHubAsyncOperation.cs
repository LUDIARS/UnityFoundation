using System;
using Cysharp.Threading.Tasks;
using Foundation.GLabHub;

namespace Foundation.GLabHubEditor
{
    /// <summary>
    /// Runs one async UI action at a time and keeps its busy / error state for IMGUI.
    /// Errors are captured for display instead of escaping as unobserved exceptions.
    /// </summary>
    public sealed class GLabHubAsyncOperation
    {
        readonly Action _repaint;

        public bool IsBusy { get; private set; }

        public string Error { get; private set; }

        /// <summary>Last success message (e.g. "投稿しました").</summary>
        public string Info { get; private set; }

        public GLabHubAsyncOperation(Action repaint)
        {
            _repaint = repaint;
        }

        public void Run(Func<UniTask> action, string successInfo = null)
        {
            if (IsBusy) return;
            RunAsync(action, successInfo).Forget();
        }

        public void ClearMessages()
        {
            Error = null;
            Info = null;
        }

        async UniTaskVoid RunAsync(Func<UniTask> action, string successInfo)
        {
            IsBusy = true;
            Error = null;
            Info = null;
            _repaint?.Invoke();
            try
            {
                await action();
                Info = successInfo;
            }
            catch (GLabHubException e)
            {
                Error = $"[{e.WireCode}] {e.Message}";
            }
            catch (OperationCanceledException)
            {
                Error = "キャンセルされました。";
            }
            catch (Exception e)
            {
                Error = e.Message;
            }
            finally
            {
                IsBusy = false;
                _repaint?.Invoke();
            }
        }
    }
}
