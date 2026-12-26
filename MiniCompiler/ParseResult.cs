using System.Collections.Generic;

namespace MiniCompiler
{
    public class ParseResult
    {
        public bool Accepted;
        public string Error = "";
        public readonly List<string[]> Steps = new List<string[]>();   // stack, input, action

        public static string Remaining(List<Token> tokens, int pos)
        {
            var parts = new List<string>();
            for (int i = pos; i < tokens.Count && parts.Count < 12; i++) parts.Add(tokens[i].Lexeme);
            if (pos + 12 < tokens.Count) parts.Add("...");
            parts.Add("$");
            return string.Join(" ", parts);
        }

        public static string SyntaxError(List<Token> tokens, int pos, IEnumerable<string> expected)
        {
            string where = pos < tokens.Count
                ? "Line " + tokens[pos].Line + ": unexpected '" + tokens[pos].Lexeme + "'"
                : "Unexpected end of input";
            return where + ", expected: " + string.Join("  ", expected);
        }
    }
}
