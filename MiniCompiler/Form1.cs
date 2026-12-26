using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace MiniCompiler
{
    public partial class Form1 : Form
    {
        // Sample inputs for each grammar: the first is valid, the others are invalid
        private readonly string[][] samples =
        {
            new[] { "a = 2 + 3 * 4;\nb = a * 1 + 0;\nc = (b - 4) / 2.0;", "x = y + 5;", "a = 10 / (5 - 5);", "a = 5 + * 2;", "a = 5 $ 2;" },
            new[] { "(()(()))()", "(()", "())(", "(a)" },
            new[] { "int a = 5, b = a * 2;\nfloat f = a + 2.5;\nchar c = 'x';", "int a; int a;", "int x = 2.5;", "int a = b + 1;", "int a = 5", "int 2x;" }
        };

        public Form1()
        {
            InitializeComponent();
            cmbGrammar.Items.AddRange(Language.All());
            cmbGrammar.SelectedIndex = 0;
        }

        private void cmbGrammar_SelectedIndexChanged(object sender, EventArgs e)
        {
            cmbSample.Items.Clear();
            string[] list = samples[cmbGrammar.SelectedIndex];
            for (int i = 0; i < list.Length; i++)
                cmbSample.Items.Add((i == 0 ? "Valid: " : "Invalid: ") + list[i].Split('\n')[0]);
            cmbSample.SelectedIndex = 0;
        }

        private void cmbSample_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtSource.Text = samples[cmbGrammar.SelectedIndex][cmbSample.SelectedIndex].Replace("\n", Environment.NewLine);
            ClearOutput();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtSource.Clear();
            ClearOutput();
            txtSource.Focus();
        }

        private void ClearOutput()
        {
            foreach (DataGridView grid in new[] { gridTokens, gridSymbols, gridSets, gridLLTable, gridLLSteps,
                                                  gridLRTable, gridLRSteps, gridSemantic })
            {
                grid.Columns.Clear();
            }
            txtOptimized.Clear();
            txtAssembly.Clear();
            txtResult.Clear();
        }

        private void btnCompile_Click(object sender, EventArgs e)
        {
            ClearOutput();
            var language = (Language)cmbGrammar.SelectedItem;
            var report = new List<string>();
            try { Compile(language, report); }
            catch (Exception ex) { report.Add("Could not compile: " + ex.Message); }
            txtResult.Lines = report.ToArray();
        }

        private void Compile(Language language, List<string> report)
        {
            // Phase 1: lexical analysis
            var lexer = new Lexer();
            lexer.Scan(txtSource.Text);
            Fill(gridTokens, new[] { "Line", "Token type", "Lexeme" },
                 lexer.Tokens.Select(t => new[] { t.Line.ToString(), t.Type, t.Lexeme }));
            ShowSymbols(lexer.Table);
            if (lexer.Errors.Count > 0)
            {
                report.Add("LEXICAL ERROR");
                report.AddRange(lexer.Errors);
                return;
            }
            if (lexer.Tokens.Count == 0) { report.Add("Please type some source code first."); return; }
            if (lexer.Tokens.Count > 2000) { report.Add("Input is too long (limit: 2000 tokens)."); return; }
            report.Add("1. Lexer: OK (" + lexer.Tokens.Count + " tokens)");

            // Phase 2 and 3: parsing
            var ll = new LL1Parser(language.LL);
            var lr = new LR1Parser(language.LR);
            ShowSets(language);
            ShowLLTable(language.LL, ll);
            ShowLRTable(language.LR, lr);
            ParseResult top = ll.Parse(lexer.Tokens);
            ParseResult bottom = lr.Parse(lexer.Tokens, null);
            Fill(gridLLSteps, new[] { "Stack (top on right)", "Input", "Action" }, top.Steps);
            Fill(gridLRSteps, new[] { "Stack", "Input", "Action" }, bottom.Steps);
            report.Add("2. LL(1) parser: " + (top.Accepted ? "ACCEPTED" : "REJECTED - " + top.Error));
            report.Add("3. LR(1) parser: " + (bottom.Accepted ? "ACCEPTED" : "REJECTED - " + bottom.Error));
            if (!top.Accepted || !bottom.Accepted) return;

            // Phase 4: syntax directed translation (actions run during LR reductions)
            var semantic = new SemanticAnalyzer(lexer.Table);
            lr.Parse(lexer.Tokens, semantic.Reduce);
            if (language.Name == "Balanced Parentheses") semantic.FinishParentheses();
            Fill(gridSemantic, new[] { "Production reduced", "Semantic action / attributes" }, semantic.Log);
            ShowSymbols(lexer.Table);
            if (semantic.Errors.Count > 0)
            {
                report.Add("4. Semantic analysis: FAILED");
                report.AddRange(semantic.Errors.Distinct());
                return;
            }
            report.Add("4. Semantic analysis: OK");

            // Phase 5: optimization
            var optimizer = new Optimizer();
            List<string> variables = lexer.Table.All.Where(s => s.Declared).Select(s => s.Name).ToList();
            List<Instruction> optimized = optimizer.Optimize(semantic.Code, variables);
            var text = new List<string> { "--- Three address code (before) ---" };
            text.AddRange(semantic.Code.Select(i => i.ToString()));
            text.Add("");
            text.Add("--- Optimizations applied ---");
            text.AddRange(optimizer.Log);
            text.Add("");
            text.Add("--- Optimized code (after) ---");
            text.AddRange(optimized.Select(i => i.ToString()));
            txtOptimized.Lines = text.ToArray();
            report.Add("5. Optimization: " + semantic.Code.Count + " instructions -> " + optimized.Count);

            // Phase 6: code generation
            List<string> asm = CodeGenerator.Generate(optimized, lexer.Table);
            txtAssembly.Lines = asm.ToArray();
            report.Add("6. Code generation: OK");
        }

        private void ShowSymbols(HashSymbolTable table)
        {
            Fill(gridSymbols, new[] { "Name", "Data type", "Value", "Line", "Hash index" },
                 table.All.Select(s => new[] { s.Name, s.DataType, s.Value, s.Line.ToString(), HashSymbolTable.Hash(s.Name).ToString() }));
        }

        private void ShowSets(Language language)
        {
            var rows = new List<string[]>();
            foreach (var pair in new[] { new { Tag = "LL(1)", G = language.LL }, new { Tag = "LR(1)", G = language.LR } })
                foreach (string n in pair.G.NonTerminals)
                    rows.Add(new[] { pair.Tag, n,
                        // LR(1) rows are numbered: "r3" in the LR table means reduce by production (3)
                        string.Join(" | ", pair.G.Productions.Where(p => p.Left == n).Select(p =>
                            (pair.Tag == "LR(1)" ? "(" + (pair.G.Productions.IndexOf(p) + 1) + ") " : "") + p.ToString().Substring(n.Length + 4))),
                        string.Join("  ", pair.G.First[n]), string.Join("  ", pair.G.Follow[n]) });
            Fill(gridSets, new[] { "Used by", "Non-terminal", "Productions", "FIRST", "FOLLOW" }, rows);
        }

        private void ShowLLTable(Grammar g, LL1Parser parser)
        {
            var columns = new[] { "M[N, t]" }.Concat(g.Terminals).ToArray();
            Fill(gridLLTable, columns, g.NonTerminals.Select(n =>
                new[] { n }.Concat(g.Terminals.Select(t => Convert.ToString(parser.Cell(n, t)))).ToArray()));
        }

        private void ShowLRTable(Grammar g, LR1Parser parser)
        {
            string[] symbols = g.Terminals.Concat(g.NonTerminals).ToArray();
            var rows = Enumerable.Range(0, parser.StateCount).Select(s =>
                new[] { s.ToString() }.Concat(symbols.Select(x => parser.Table[s].ContainsKey(x) ? parser.Table[s][x] : "")).ToArray());
            Fill(gridLRTable, new[] { "State" }.Concat(symbols).ToArray(), rows);
        }

        private static void Fill(DataGridView grid, string[] columns, IEnumerable<string[]> rows)
        {
            grid.Columns.Clear();
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            foreach (string name in columns)
            {
                int i = grid.Columns.Add("c" + grid.Columns.Count, name);
                grid.Columns[i].SortMode = DataGridViewColumnSortMode.NotSortable;
                grid.Columns[i].FillWeight = 1;
            }
            foreach (string[] row in rows.Take(3000)) grid.Rows.Add(row);
            grid.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
        }
    }
}
