using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Compilation;

namespace Reflex.Editor.DebuggingWindow.DefineSymbolsManagement
{
    internal class SymbolsManagerBuildProfile : ISymbolsManager
    {
        private readonly BuildProfile _buildProfile;

        public SymbolsManagerBuildProfile(BuildProfile buildProfile)
        {
            _buildProfile = buildProfile;
        }

        public ISet<string> GetSymbols()
        {
            return new HashSet<string>(_buildProfile.scriptingDefines);
        }

        public void SetSymbols(ISet<string> symbols)
        {
            _buildProfile.scriptingDefines = symbols.ToArray();
            EditorUtility.SetDirty(_buildProfile);
            AssetDatabase.SaveAssetIfDirty(_buildProfile);
            CompilationPipeline.RequestScriptCompilation();
        }
    }
}