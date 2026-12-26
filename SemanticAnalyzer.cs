using System;
using System.Collections.Generic;
using System.Globalization;

namespace MiniCompiler
{
    // Synthesized attributes carried on the LR parser stack
    public class Attr
    {
        public string Text = "";     // lexeme
        public string Place = "";    // variable / temp / constant holding the value
        public string Type = "";
        public double Value;
        public bool IsVariable;      // plain identifier, not yet checked
        public int Line;
        public int Count, Depth;     // used by the parentheses grammar
    }

    // Syntax Directed Translation: one action for each production
    public class SemanticAnalyzer
    {
        private readonly HashSymbolTable table;
        private int temps;
        public readonly List<Instruction> Code = new List<Instruction>();
        public readonly List<string> Errors = new List<string>();
        public readonly List<string[]> Log = new List<string[]>();   // production, action result
        public Attr Root;

        public SemanticAnalyzer(HashSymbolTable symbolTable) { table = symbolTable; }

        public Attr Reduce(Production p, List<Attr> c)
        {
            var a = new Attr();
            if (c.Count > 0) a.Line = c[0].Line;
            string rhs = string.Join(" ", p.Right);
            string note = "";

            switch (p.Left)
            {
                case "F":
                    if (rhs == "id") { a.Place = c[0].Text; a.IsVariable = true; note = "F.place = " + a.Place; }
                    else if (rhs == "num") { a = Number(c[0]); note = "F.type = " + a.Type + ", F.val = " + a.Place; }
                    else if (rhs == "chr") { a.Place = c[0].Text; a.Type = "char"; note = "F.type = char"; }
                    else if (rhs == "- F")
                    {
                        Attr x = Use(c[1]);
                        NoChar(x);
                        a = Temp(x.Type, -x.Value, a.Line);
                        Emit(a.Place, x.Place, "neg", null);
                        note = a.Place + " = -" + x.Place;
                    }
                    else { a = Copy(c[1]); a.IsVariable = false; note = "F = (E)"; }
                    break;

                case "E":
                case "T":
                    if (c.Count == 1) { a = c[0]; note = p.Left + " = " + p.Right[0]; }
                    else { a = Binary(Use(c[0]), c[1].Text, Use(c[2])); note = a.Place + " : " + a.Type + " = " + Format(a.Value, a.Type); }
                    break;

                case "Type":
                    a.Type = c[0].Text; note = "Type = " + a.Type;
                    break;

                case "V":
                    a.Text = c[0].Text;
                    a.Line = c[0].Line;
                    if (c.Count == 3) a.Place = "init";
                    Attr init = c.Count == 3 ? Use(c[2]) : null;
                    if (init != null) { a.Place = init.Place; a.Type = init.Type; a.Value = init.Value; }
                    note = "V.name = " + a.Text;
                    break;

                case "L":   // L -> Type V  |  L , V   (the type is passed along in L.type)
                    a.Type = c[0].Type;
                    note = Declare(a.Type, c[c.Count - 1]);
                    break;

                case "S":
                    if (p.Right.Length == 0) { note = "count = 0, depth = 0"; }
                    else if (p.Right[0] == "(")
                    {
                        a.Count = c[1].Count + c[3].Count + 1;
                        a.Depth = Math.Max(c[1].Depth + 1, c[3].Depth);
                        note = "count = " + a.Count + ", depth = " + a.Depth;
                    }
                    else if (rhs == "E ;") { Attr x = Use(c[0]); note = "value = " + Format(x.Value, x.Type); }
                    else note = Assign(c[0], Use(c[2]));
                    break;

                default:
                    note = "-";
                    break;
            }
            Log.Add(new[] { p.ToString(), note });
            Root = a;
            return a;
        }

        // Parentheses grammar: generate code that counts the matched pairs
        public void FinishParentheses()
        {
            int pairs = Root == null ? 0 : Root.Count;
            int depth = Root == null ? 0 : Root.Depth;
            Code.Add(new Instruction("pairs", "0"));
            for (int i = 0; i < pairs; i++) Code.Add(new Instruction("pairs", "pairs", "+", "1"));
            Code.Add(new Instruction("depth", depth.ToString()));
            SetSymbol("pairs", pairs);
            SetSymbol("depth", depth);
        }

        private void SetSymbol(string name, int value)
        {
            SymbolTableEntry e = table.Insert(name, 1);
            e.DataType = "int"; e.Value = value.ToString(); e.Declared = true;
        }

        private static Attr Copy(Attr x)
        {
            return new Attr { Place = x.Place, Type = x.Type, Value = x.Value, IsVariable = x.IsVariable, Line = x.Line };
        }

        private void Error(int line, string message) { Errors.Add("Line " + line + ": " + message); }

        // Looks up an identifier when its value is actually needed
        private Attr Use(Attr x)
        {
            if (!x.IsVariable) return x;
            Attr a = Copy(x);
            a.IsVariable = false;
            SymbolTableEntry e = table.Lookup(x.Place);
            if (e == null || !e.Declared)
            {
                Error(x.Line, "variable '" + x.Place + "' used before it is declared/assigned");
                a.Type = "error";
                return a;
            }
            a.Type = e.DataType;
            if (e.Value == "-") Error(x.Line, "variable '" + x.Place + "' has no value");
            else if (e.DataType != "char") a.Value = double.Parse(e.Value, CultureInfo.InvariantCulture);
            return a;
        }

        private Attr Number(Attr token)
        {
            var a = new Attr { Line = token.Line, Type = token.Text.Contains(".") ? "float" : "int", Place = token.Text };
            a.Value = double.Parse(token.Text, CultureInfo.InvariantCulture);
            CheckRange(a.Value, a.Type, a.Line);
            return a;
        }

        private void CheckRange(double v, string type, int line)
        {
            if (type == "int" && (v > int.MaxValue || v < int.MinValue)) Error(line, "integer overflow");
            if (type == "float" && Math.Abs(v) > float.MaxValue) Error(line, "float overflow");
        }

        private void NoChar(Attr x)
        {
            if (x.Type == "char") Error(x.Line, "arithmetic on char is not allowed");
        }

        private Attr Temp(string type, double value, int line)
        {
            return new Attr { Place = "t" + NextTemp(), Type = type, Value = value, Line = line };
        }

        private int NextTemp()
        {
            do temps++; while (table.Lookup("t" + temps) != null);   // never clash with a user variable
            return temps;
        }

        private void Emit(string result, string a, string op, string b) { Code.Add(new Instruction(result, a, op, b)); }

        private Attr Binary(Attr x, string op, Attr y)
        {
            NoChar(x); NoChar(y);
            string type = (x.Type == "float" || y.Type == "float") ? "float" : "int";
            double v = 0;
            if (op == "+") v = x.Value + y.Value;
            else if (op == "-") v = x.Value - y.Value;
            else if (op == "*") v = x.Value * y.Value;
            else if (y.Value == 0) { if (x.Type != "error" && y.Type != "error") Error(y.Line, "division by zero"); }
            else v = x.Value / y.Value;
            if (type == "int") v = Math.Truncate(v);
            CheckRange(v, type, x.Line);
            Attr a = Temp(type, v, x.Line);
            Emit(a.Place, x.Place, op, y.Place);
            return a;
        }

        private string Assign(Attr left, Attr right)
        {
            if (!left.IsVariable) { Error(left.Line, "left side of '=' must be a variable"); return "error"; }
            if (right.Type == "char") { Error(left.Line, "cannot assign a char in an arithmetic statement"); return "error"; }
            SymbolTableEntry e = table.Insert(left.Place, left.Line);
            e.DataType = right.Type; e.Value = Format(right.Value, right.Type); e.Declared = true;
            Emit(e.Name, right.Place, null, null);
            return e.Name + " : " + e.DataType + " = " + e.Value;
        }

        private string Declare(string type, Attr v)
        {
            SymbolTableEntry e = table.Insert(v.Text, v.Line);
            if (e.Declared) { Error(v.Line, "variable '" + v.Text + "' is already declared"); return "error"; }
            e.DataType = type; e.Declared = true; e.Line = v.Line;
            if (v.Place == "") return "declare " + type + " " + e.Name;

            bool ok = v.Type == type || (type == "float" && v.Type == "int");
            if (!ok)
            {
                if (v.Type != "error") Error(v.Line, "type mismatch: cannot assign " + v.Type + " to " + type + " '" + e.Name + "'");
                return "error";
            }
            if (type == "char") e.Value = v.Place.StartsWith("'") ? v.Place : table.Lookup(v.Place).Value;
            else e.Value = Format(v.Value, type);
            Emit(e.Name, v.Place, type == "float" && v.Type == "int" ? "i2f" : null, null);
            return "declare " + type + " " + e.Name + " = " + e.Value;
        }

        public static string Format(double v, string type)
        {
            if (type == "float") return v.ToString("0.0#########", CultureInfo.InvariantCulture);
            return v.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
