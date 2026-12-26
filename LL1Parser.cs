using System.Collections.Generic;
using System.Linq;

namespace MiniCompiler
{
    // Top-down predictive parser
    public class LL1Parser
    {
        private readonly Grammar g;
        public readonly Dictionary<string, Production> Table = new Dictionary<string, Production>();
        public readonly List<string> Conflicts = new List<string>();

        public LL1Parser(Grammar grammar)
        {
            g = grammar;
            foreach (Production p in g.Productions)
            {
                HashSet<string> first = g.FirstOf(p.Right);
                foreach (string t in first.Where(x => x != "ε")) Set(p.Left, t, p);
                if (first.Contains("ε"))
                    foreach (string t in g.Follow[p.Left]) Set(p.Left, t, p);
            }
        }

        private void Set(string n, string t, Production p)
        {
            string key = n + " " + t;
            if (Table.ContainsKey(key) && Table[key] != p) Conflicts.Add(key);
            else Table[key] = p;
        }

        public Production Cell(string n, string t)
        {
            Production p;
            return Table.TryGetValue(n + " " + t, out p) ? p : null;
        }

        public ParseResult Parse(List<Token> tokens)
        {
            var r = new ParseResult();
            var stack = new Stack<string>();
            stack.Push("$");
            stack.Push(g.Start);
            int pos = 0;
            while (true)
            {
                string top = stack.Peek();
                string look = pos < tokens.Count ? tokens[pos].Terminal : "$";
                string shown = string.Join(" ", stack.Reverse());
                string input = ParseResult.Remaining(tokens, pos);

                if (top == "$" && look == "$")
                {
                    r.Steps.Add(new[] { shown, input, "ACCEPT" });
                    r.Accepted = true;
                    return r;
                }
                if (g.IsNonTerminal(top))
                {
                    Production p = Cell(top, look);
                    if (p == null)
                    {
                        r.Error = ParseResult.SyntaxError(tokens, pos, g.Terminals.Where(t => Cell(top, t) != null));
                        break;
                    }
                    r.Steps.Add(new[] { shown, input, p.ToString() });
                    stack.Pop();
                    for (int i = p.Right.Length - 1; i >= 0; i--) stack.Push(p.Right[i]);
                }
                else if (top == look)
                {
                    r.Steps.Add(new[] { shown, input, "match " + tokens[pos].Lexeme });
                    stack.Pop();
                    pos++;
                }
                else
                {
                    r.Error = ParseResult.SyntaxError(tokens, pos, new[] { top });
                    break;
                }
            }
            r.Steps.Add(new[] { string.Join(" ", stack.Reverse()), ParseResult.Remaining(tokens, pos), "ERROR: " + r.Error });
            return r;
        }
    }
}
