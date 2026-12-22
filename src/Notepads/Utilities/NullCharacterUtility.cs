namespace Notepads.Utilities
{
    public static class NullCharacterUtility
    {
        private const char NullCharacter = '\0';
        private const char DefaultSymbol = '\u2400';
        private const char FirstPrivateUseSymbol = '\uE000';
        private const char LastPrivateUseSymbol = '\uF8FF';

        public static string Hide(string text, ref char? symbol)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(NullCharacter) < 0) return text;

            if (symbol == null)
            {
                symbol = FindUnusedSymbol(text);
            }

            return text.Replace(NullCharacter, symbol.Value);
        }

        public static string Restore(string text, char? symbol)
        {
            return string.IsNullOrEmpty(text) || symbol == null
                ? text
                : text.Replace(symbol.Value, NullCharacter);
        }

        private static char FindUnusedSymbol(string text)
        {
            if (text.IndexOf(DefaultSymbol) < 0) return DefaultSymbol;

            for (var symbol = FirstPrivateUseSymbol; symbol <= LastPrivateUseSymbol; symbol++)
            {
                if (text.IndexOf(symbol) < 0) return symbol;
            }

            return DefaultSymbol;
        }
    }
}
