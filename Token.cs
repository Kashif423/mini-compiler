namespace MiniCompiler
{
    public class Token
    {
        public string Type;    // keyword, identifier, number, char, operator, punctuation
        public string Lexeme;
        public int Line;

        public Token(string type, string lexeme, int line)
        {
            Type = type; Lexeme = lexeme; Line = line;
        }

        // The grammar symbol this token stands for
        public string Terminal
        {
            get
            {
                if (Type == "identifier") return "id";
                if (Type == "number") return "num";
                if (Type == "char") return "chr";
                return Lexeme;
            }
        }
    }
}
