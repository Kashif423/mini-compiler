using System.Collections.Generic;

namespace MiniCompiler
{
    public class Lexer
    {
        public readonly List<Token> Tokens = new List<Token>();
        public readonly List<string> Errors = new List<string>();
        public readonly HashSymbolTable Table = new HashSymbolTable();

        private static bool IsLetter(char c) { return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_'; }
        private static bool IsDigit(char c) { return c >= '0' && c <= '9'; }

        public void Scan(string src)
        {
            int i = 0, line = 1;
            while (i < src.Length)
            {
                char c = src[i];
                int start = i;
                if (c == '\n') { line++; i++; }
                else if (char.IsWhiteSpace(c)) i++;
                else if (c == '/' && i + 1 < src.Length && src[i + 1] == '/')
                {
                    while (i < src.Length && src[i] != '\n') i++;
                }
                else if (IsLetter(c))
                {
                    while (i < src.Length && (IsLetter(src[i]) || IsDigit(src[i]))) i++;
                    string word = src.Substring(start, i - start);
                    if (word == "int" || word == "float" || word == "char") Add("keyword", word, line);
                    else { Add("identifier", word, line); Table.Insert(word, line); }
                }
                else if (IsDigit(c))
                {
                    while (i < src.Length && (IsDigit(src[i]) || IsLetter(src[i]) || src[i] == '.')) i++;
                    string num = src.Substring(start, i - start);
                    if (IsNumber(num)) Add("number", num, line);
                    else Errors.Add("Line " + line + ": invalid number or identifier '" + num + "'");
                }
                else if (c == '\'')
                {
                    if (i + 2 < src.Length && src[i + 2] == '\'' && src[i + 1] != '\n' && src[i + 1] != '\'')
                    {
                        Add("char", src.Substring(i, 3), line);
                        i += 3;
                    }
                    else
                    {
                        Errors.Add("Line " + line + ": invalid character literal");
                        while (i < src.Length && src[i] != ';' && src[i] != '\n') i++;
                    }
                }
                else if ("+-*/=".IndexOf(c) >= 0) { Add("operator", c.ToString(), line); i++; }
                else if ("();,".IndexOf(c) >= 0) { Add("punctuation", c.ToString(), line); i++; }
                else { Errors.Add("Line " + line + ": unknown symbol '" + c + "'"); i++; }
            }
        }

        // digits, optionally followed by . and more digits
        private static bool IsNumber(string s)
        {
            string[] parts = s.Split('.');
            if (parts.Length > 2) return false;
            foreach (string p in parts)
            {
                if (p.Length == 0) return false;
                foreach (char c in p) if (!IsDigit(c)) return false;
            }
            return true;
        }

        private void Add(string type, string lexeme, int line) { Tokens.Add(new Token(type, lexeme, line)); }
    }
}
