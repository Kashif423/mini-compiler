using System;
using System.Collections.Generic;
using System.Linq;

namespace MiniCompiler
{
    // Canonical LR(1) parser (bottom-up)
    public class LR1Parser
    {
        private struct Item
        {
            public int Prod, Dot;
            public string Look;
            public Item(int prod, int dot, string look) { Prod = prod; Dot = dot; Look = look; }
            public override string ToString() { return Prod + "." + Dot + "," + Look; }
        }

        private readonly Grammar g;
        private readonly List<Production> prods;                  // [0] is the augmented S'' -> Start
        private readonly List<List<Item>> states = new List<List<Item>>();
        public readonly List<Dictionary<string, string>> Table = new List<Dictionary<string, string>>(); // s3, r2, acc, 5
        public readonly List<string> Conflicts = new List<string>();
        public int StateCount { get { return states.Count; } }

        public LR1Parser(Grammar grammar)
        {
            g = grammar;
            prods = new List<Production> { new Production { Left = "Start'", Right = new[] { g.Start } } };
            prods.AddRange(g.Productions);
            Build();
        }

        private List<Item> Closure(IEnumerable<Item> kernel)
        {
            var list = new List<Item>(kernel);
            var seen = new HashSet<Item>(list);
            for (int i = 0; i < list.Count; i++)
            {
                Item it = list[i];
                string[] right = prods[it.Prod].Right;
                if (it.Dot >= right.Length || !g.IsNonTerminal(right[it.Dot])) continue;
                HashSet<string> looks = g.FirstOf(right.Skip(it.Dot + 1).Concat(new[] { it.Look }));
                for (int p = 1; p < prods.Count; p++)
                {
                    if (prods[p].Left != right[it.Dot]) continue;
                    foreach (string b in looks)
                    {
                        var item = new Item(p, 0, b);
                        if (seen.Add(item)) list.Add(item);
                    }
                }
            }
            return list;
        }

        private static string Key(IEnumerable<Item> items)
        {
            return string.Join(";", items.Select(i => i.ToString()).OrderBy(s => s, StringComparer.Ordinal));
        }

        private void Build()
        {
            var index = new Dictionary<string, int>();
            var start = new[] { new Item(0, 0, "$") };
            states.Add(Closure(start));
            index[Key(start)] = 0;

            for (int s = 0; s < states.Count; s++)
            {
                var row = new Dictionary<string, string>();
                Table.Add(row);

                // GOTO on every symbol that follows a dot
                var moves = states[s].Where(i => i.Dot < prods[i.Prod].Right.Length)
                                     .GroupBy(i => prods[i.Prod].Right[i.Dot]);
                foreach (var move in moves)
                {
                    List<Item> kernel = move.Select(i => new Item(i.Prod, i.Dot + 1, i.Look)).ToList();
                    string key = Key(kernel);
                    int target;
                    if (!index.TryGetValue(key, out target))
                    {
                        target = states.Count;
                        index[key] = target;
                        states.Add(Closure(kernel));
                    }
                    Set(row, s, move.Key, g.IsNonTerminal(move.Key) ? target.ToString() : "s" + target);
                }

                foreach (Item i in states[s].Where(i => i.Dot == prods[i.Prod].Right.Length))
                    Set(row, s, i.Look, i.Prod == 0 ? "acc" : "r" + i.Prod);
            }
        }

        private void Set(Dictionary<string, string> row, int state, string symbol, string action)
        {
            if (row.ContainsKey(symbol) && row[symbol] != action)
                Conflicts.Add("State " + state + " on " + symbol);
            else row[symbol] = action;
        }

        // onReduce (optional) runs the semantic action of each production as it is reduced
        public ParseResult Parse(List<Token> tokens, Func<Production, List<Attr>, Attr> onReduce)
        {
            var r = new ParseResult();
            var stack = new List<int> { 0 };
            var symbols = new List<string>();
            var values = new List<Attr>();
            int pos = 0;
            while (true)
            {
                int state = stack[stack.Count - 1];
                string look = pos < tokens.Count ? tokens[pos].Terminal : "$";
                string shown = "0";
                for (int i = 0; i < symbols.Count; i++) shown += " " + symbols[i] + " " + stack[i + 1];
                string input = ParseResult.Remaining(tokens, pos);

                string action;
                if (!Table[state].TryGetValue(look, out action))
                {
                    r.Error = ParseResult.SyntaxError(tokens, pos, g.Terminals.Where(t => Table[state].ContainsKey(t)));
                    r.Steps.Add(new[] { shown, input, "ERROR: " + r.Error });
                    return r;
                }
                if (action == "acc")
                {
                    r.Steps.Add(new[] { shown, input, "ACCEPT" });
                    r.Accepted = true;
                    return r;
                }
                int n = int.Parse(action.Substring(1));
                if (action[0] == 's')
                {
                    r.Steps.Add(new[] { shown, input, "shift " + n });
                    stack.Add(n);
                    symbols.Add(tokens[pos].Lexeme);
                    values.Add(new Attr { Text = tokens[pos].Lexeme, Line = tokens[pos].Line });
                    pos++;
                }
                else
                {
                    Production p = prods[n];
                    r.Steps.Add(new[] { shown, input, "reduce " + p });
                    int k = p.Right.Length;
                    List<Attr> children = values.GetRange(values.Count - k, k);
                    values.RemoveRange(values.Count - k, k);
                    symbols.RemoveRange(symbols.Count - k, k);
                    stack.RemoveRange(stack.Count - k, k);
                    values.Add(onReduce == null ? new Attr() : onReduce(p, children));
                    symbols.Add(p.Left);
                    stack.Add(int.Parse(Table[stack[stack.Count - 1]][p.Left]));
                }
            }
        }
    }
}
