using UnityEditor;
using UnityEngine;

namespace Foundation.PlayMode.Editor
{
    [FilePath("ProjectSettings/FoundationPlayModeSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class PlayModeAuditSettings : ScriptableSingleton<PlayModeAuditSettings>
    {
        [SerializeField] private bool checkOnPlay = true;

        internal bool CheckOnPlay
        {
            get => checkOnPlay;
            set
            {
                if (checkOnPlay == value)
                    return;

                checkOnPlay = value;
                Save(true);
            }
        }
    }
}
