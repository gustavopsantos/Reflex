using UnityEditor;

namespace Reflex.Editor.DebuggingWindow.DefineSymbolsManagement
{
    public static class DefineSymbolsManager
    {
        public static ISymbolsManager GetSymbolsManagerForCurrentlyActiveBuildStrategy()
        {
#if UNITY_6000_0_OR_NEWER
            var buildProfile = UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile();
            var isUsingBuildProfile = buildProfile != null;

            if (isUsingBuildProfile)
            {
                return new SymbolsManagerBuildProfile(buildProfile);
            }
#endif
            var buildTarget = EditorUserBuildSettings.selectedBuildTargetGroup;
            return new SymbolsManagerBuildTarget(buildTarget);
        }
    }
}