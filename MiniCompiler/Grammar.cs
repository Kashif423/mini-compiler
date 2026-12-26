using System.Collections.Generic;
using System.Linq;

namespace MiniCompiler
{
    public class Production
    {
        public string Left;
        public string[] Right;
        public override string ToString()
        {
            return Left + " -> " + (Right.Length == 0 ? "ε" : string.Join(" ", Right));
        }
    }

    // A grammar is written as text lines: "E -> E + T | T"   (ε = empty)
    public class Grammar
    {
        public readonly List<Production> Productions = new List<Production>();
        public readonly List<string> NonTerminals = new List<string>();
        public readonly List<string> Terminals = new List<string>();
        public readonly Dictionary<string, HashSet<string>> First = new Dictionary<string, HashSet<string>>();
        public readonly Dictionary<string, HashSet<string>> Follow = new Dictionary<string, HashSet<string>>();
        public string Start { get { return NonTerminals[0]; } }

        public Grammar(params string[] rules)
        {
            foreach (string rule in rules)
            {
                int arrow = rule.IndexOf("->");
                string left = rule.Substring(0, arrow).Trim();
                if (!NonTerminals.Contains(left)) NonTerminals.Add(left);
                foreach (string alt in rule.Substring(arrow + 2).Split(new[] { " | " }, System.StringSplitOptions.None))
                {
                    string[] right = alt.Trim().Split(' ').Where(s => s != "ε").ToArray();
                    Productions.Add(new Production { Left = left, Right = right });
                }
            }
            foreach (Production p in Productions)
                foreach (string s in p.Right)
                    if (!NonTerminals.Contains(s) && !Terminals.Contains(s)) Terminals.Add(s);
            Terminals.Add("$");
            ComputeSets();
        }

        public bool IsNonTerminal(string s) { return NonTerminals.Contains(s); }

        // FIRST of a sequence of symbols; contains "ε" if the whole sequence can vanish
        public HashSet<string> FirstOf(IEnumerable<string> symbols)
        {
            var result = new HashSet<string>();
            foreach (string s in symbols)
            {
                if (!IsNonTerminal(s)) { result.Add(s); return result; }
                result.UnionWith(First[s].Where(x => x != "ε"));
                if (!First[s].Contains("ε")) return result;
            }
            result.Add("ε");
            return result;
        }

        private void ComputeSets()
        {
            foreach (string n in NonTerminals) { First[n] = new HashSet<string>(); Follow[n] = new HashSet<string>(); }
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (Production p in Productions)
                {
                    int before = First[p.Left].Count;
                    First[p.Left].UnionWith(FirstOf(p.Right));
                    if (First[p.Left].Count != before) changed = true;
                }
            }
            Follow[Start].Add("$");
            changed = true;
            while (changed)
            {
                changed = false;
                foreach (Production p in Productions)
                    for (int i = 0; i < p.Right.Length; i++)
                    {
                        string b = p.Right[i];
                        if (!IsNonTerminal(b)) continue;
                        int before = Follow[b].Count;
                        HashSet<string> rest = FirstOf(p.Right.Skip(i + 1));
                        Follow[b].UnionWith(rest.Where(x => x != "ε"));
                        if (rest.Contains("ε")) Follow[b].UnionWith(Follow[p.Left]);
                        if (Follow[b].Count != before) changed = true;
                    }
            }
        }
    }

    // The three test grammars. LL(1) needs left recursion removed; LR(1) keeps it.
    public class Language
    {
        public string Name;
        public Grammar LL;
        public Grammar LR;

        public override string ToString() { return Name; }

        public static Language[] All()
        {
            string[] exprLL = {
                "E -> T E'", "E' -> + T E' | - T E' | ε",
                "T -> F T'", "T' -> * F T' | / F T' | ε",
                "F -> ( E ) | - F | id | num | chr" };
            string[] exprLR = {
                "E -> E + T | E - T | T",
                "T -> T * F | T / F | F",
                "F -> ( E ) | - F | id | num | chr" };

            return new[]
            {
                new Language
                {
                    Name = "Arithmetic Operations",
                    LL = new Grammar(new[] { "P -> S P'", "P' -> S P' | ε", "S -> E S' ;", "S' -> = E | ε" }.Concat(exprLL).ToArray()),
                    LR = new Grammar(new[] { "P -> P S | S", "S -> E = E ; | E ;" }.Concat(exprLR).ToArray())
                },
                new Language
                {
                    Name = "Balanced Parentheses",
                    LL = new Grammar("S -> ( S ) S | ε"),
                    LR = new Grammar("S -> ( S ) S | ε")
                },
                new Language
                {
                    Name = "Variable Declaration",
                    LL = new Grammar(new[] { "P -> D P'", "P' -> D P' | ε", "D -> Type V L' ;", "L' -> , V L' | ε",
                        "Type -> int | float | char", "V -> id I", "I -> = E | ε" }.Concat(exprLL).ToArray()),
                    LR = new Grammar(new[] { "P -> P D | D", "D -> L ;", "L -> L , V | Type V",
                        "Type -> int | float | char", "V -> id = E | id" }.Concat(exprLR).ToArray())
                }
            };
        }
    }
}
