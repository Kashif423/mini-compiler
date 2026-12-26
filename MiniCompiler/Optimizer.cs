using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MiniCompiler
{
    public class Optimizer
    {
        public readonly List<string> Log = new List<string>();

        // temps = names created by the compiler; user variables are never removed
        public List<Instruction> Optimize(List<Instruction> input, ICollection<string> userVariables)
        {
            var known = new Dictionary<string, string>();   // name -> constant or copy source
            var output = new List<Instruction>();

            foreach (Instruction source in input)
            {
                var i = new Instruction(source.Result, source.Arg1, source.Op, source.Arg2);
                string before = i.ToString();

                // 1. algebraic simplification  (x+0, x*1, x*0 ...)
                Simplify(i);
                Note("Algebraic simplification", before, i);

                // 2. constant and copy propagation
                before = i.ToString();
                if (known.ContainsKey(i.Arg1)) i.Arg1 = known[i.Arg1];
                if (i.Arg2 != null && known.ContainsKey(i.Arg2)) i.Arg2 = known[i.Arg2];
                Note("Propagation", before, i);

                // 3. constant folding
                before = i.ToString();
                if (i.Op != null && IsConstant(i.Arg1) && (i.Arg2 == null || IsConstant(i.Arg2))) Fold(i);
                Note("Constant folding", before, i);

                // forget facts that are no longer true
                known.Remove(i.Result);
                foreach (string key in known.Where(k => k.Value == i.Result).Select(k => k.Key).ToList()) known.Remove(key);
                if (i.Op == null && i.Arg1 != i.Result) known[i.Result] = i.Arg1;
                output.Add(i);
            }

            // 4. dead code elimination (backwards): drop temps nobody reads and overwritten values
            var live = new HashSet<string>(userVariables);
            var result = new List<Instruction>();
            for (int k = output.Count - 1; k >= 0; k--)
            {
                Instruction i = output[k];
                if (!live.Contains(i.Result)) { Log.Add("Dead code removed: " + i); continue; }
                live.Remove(i.Result);
                if (!IsConstant(i.Arg1)) live.Add(i.Arg1);
                if (i.Arg2 != null && !IsConstant(i.Arg2)) live.Add(i.Arg2);
                result.Insert(0, i);
            }
            return result;
        }

        private void Note(string rule, string before, Instruction after)
        {
            if (before != after.ToString()) Log.Add(rule + ": " + before + "   =>   " + after);
        }

        public static bool IsConstant(string s)
        {
            return s.StartsWith("'") || char.IsDigit(s[0]) || (s.Length > 1 && s[0] == '-');
        }

        private static void Fold(Instruction i)
        {
            double a = double.Parse(i.Arg1, CultureInfo.InvariantCulture);
            double b = i.Arg2 == null ? 0 : double.Parse(i.Arg2, CultureInfo.InvariantCulture);
            bool isFloat = i.Op == "i2f" || i.Arg1.Contains(".") || (i.Arg2 != null && i.Arg2.Contains("."));
            double v;
            switch (i.Op)
            {
                case "+": v = a + b; break;
                case "-": v = a - b; break;
                case "*": v = a * b; break;
                case "/": if (b == 0) return; v = a / b; break;
                case "neg": v = -a; break;
                default: v = a; break;   // i2f
            }
            if (!isFloat) v = Math.Truncate(v);
            i.Arg1 = SemanticAnalyzer.Format(v, isFloat ? "float" : "int");
            i.Op = null; i.Arg2 = null;
        }

        private static void Simplify(Instruction i)
        {
            if (i.Op == null || i.Arg2 == null) return;
            string a = i.Arg1, b = i.Arg2, keep = null;
            if (i.Op == "+") keep = b == "0" ? a : a == "0" ? b : null;
            else if (i.Op == "-") keep = b == "0" ? a : null;
            else if (i.Op == "*") keep = (a == "0" || b == "0") ? "0" : b == "1" ? a : a == "1" ? b : null;
            else if (i.Op == "/") keep = b == "1" ? a : null;
            if (keep == null) return;
            i.Arg1 = keep; i.Op = null; i.Arg2 = null;
        }
    }
}
