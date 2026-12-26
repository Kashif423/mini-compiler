using System.Collections.Generic;

namespace MiniCompiler
{
    // Translates three address code into assembly for a simple one-register machine
    public class CodeGenerator
    {
        public static List<string> Generate(List<Instruction> code, HashSymbolTable table)
        {
            var asm = new List<string>();
            var floats = new HashSet<string>();
            foreach (SymbolTableEntry e in table.All)
                if (e.DataType == "float") floats.Add(e.Name);

            foreach (Instruction i in code)
            {
                bool isFloat = floats.Contains(i.Result) || IsFloat(i.Arg1, floats) || (i.Arg2 != null && IsFloat(i.Arg2, floats));
                if (isFloat) floats.Add(i.Result);
                string f = isFloat ? "F" : "";

                asm.Add("LOAD" + f + "  R1, " + Operand(i.Arg1));
                if (i.Op == "neg") asm.Add("NEG" + f + "   R1");
                else if (i.Op == "i2f") asm.Add("ITOF   R1");
                else if (i.Op != null)
                {
                    string name = i.Op == "+" ? "ADD" : i.Op == "-" ? "SUB" : i.Op == "*" ? "MUL" : "DIV";
                    asm.Add(name + f + "   R1, " + Operand(i.Arg2));
                }
                asm.Add("STORE" + f + " " + i.Result + ", R1");
            }
            asm.Add("HALT");
            return asm;
        }

        private static bool IsFloat(string arg, HashSet<string> floats)
        {
            return floats.Contains(arg) || (Optimizer.IsConstant(arg) && !arg.StartsWith("'") && arg.Contains("."));
        }

        private static string Operand(string s) { return Optimizer.IsConstant(s) ? "#" + s : s; }
    }
}
