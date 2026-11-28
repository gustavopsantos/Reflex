using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;

namespace Reflex.Editor.DebuggingWindow.DefineSymbolsManagement
{
    internal class SymbolsManagerBuildTarget : ISymbolsManager
    {
        private readonly NamedBuildTarget _namedBuildTarget;

        public SymbolsManagerBuildTarget(BuildTargetGroup buildTarget)
        {
            _namedBuildTarget = NamedBuildTarget.FromBuildTargetGroup(buildTarget);
        }

        public ISet<string> GetSymbols()
        {
            var defines = PlayerSettings.GetScriptingDefineSymbols(_namedBuildTarget);
            return new HashSet<string>(defines.Split(';'));
        }

        public void SetSymbols(ISet<string> symbols)
        {
            var defines = string.Join(";", symbols);
            PlayerSettings.SetScriptingDefineSymbols(_namedBuildTarget, defines);
        }
    }
}