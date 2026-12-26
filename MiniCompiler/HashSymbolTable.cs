using System.Collections.Generic;

namespace MiniCompiler
{
    // Hash table with chaining
    public class HashSymbolTable
    {
        public const int Size = 31;
        private readonly List<SymbolTableEntry>[] buckets = new List<SymbolTableEntry>[Size];
        public readonly List<SymbolTableEntry> All = new List<SymbolTableEntry>();

        public static int Hash(string name)
        {
            int h = 0;
            foreach (char c in name) h = (h * 31 + c) % Size;
            return h;
        }

        public SymbolTableEntry Lookup(string name)
        {
            List<SymbolTableEntry> chain = buckets[Hash(name)];
            if (chain == null) return null;
            return chain.Find(e => e.Name == name);
        }

        public SymbolTableEntry Insert(string name, int line)
        {
            SymbolTableEntry entry = Lookup(name);
            if (entry != null) return entry;
            int i = Hash(name);
            if (buckets[i] == null) buckets[i] = new List<SymbolTableEntry>();
            entry = new SymbolTableEntry { Name = name, Line = line };
            buckets[i].Add(entry);
            All.Add(entry);
            return entry;
        }
    }
}
