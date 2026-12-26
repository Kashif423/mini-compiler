namespace MiniCompiler
{
    // Three address code:  Result = Arg1 Op Arg2
    public class Instruction
    {
        public string Result, Arg1, Op, Arg2;

        public Instruction(string result, string arg1, string op = null, string arg2 = null)
        {
            Result = result; Arg1 = arg1; Op = op; Arg2 = arg2;
        }

        public override string ToString()
        {
            if (Op == null) return Result + " = " + Arg1;
            if (Op == "neg") return Result + " = -" + Arg1;
            if (Op == "i2f") return Result + " = inttofloat " + Arg1;
            return Result + " = " + Arg1 + " " + Op + " " + Arg2;
        }
    }
}
