using System.Collections.Generic;

namespace Reflex.Editor.DebuggingWindow.DefineSymbolsManagement
{
    public interface ISymbolsManager
    {
        ISet<string> GetSymbols();
        void SetSymbols(ISet<string> symbols);

        void ToggleSymbol(string symbol)
        {
            var symbols = GetSymbols();

            if (symbols.Contains(symbol))
            {
                symbols.Remove(symbol);
            }
            else
            {
                symbols.Add(symbol);
            }

            SetSymbols(symbols);
        }
    }
}