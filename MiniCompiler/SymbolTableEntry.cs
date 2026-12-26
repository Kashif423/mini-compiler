namespace MiniCompiler
{
    public class SymbolTableEntry
    {
        public string Name;
        public string DataType = "-";
        public string Value = "-";
        public int Line;
        public bool Declared;   // true once declared / assigned
    }
}
