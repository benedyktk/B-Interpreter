using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DesoloCompiler
{
    public class Code
    {
        public string AllOfIt;
        public string Name;
        public List<string> CodeLines;
        public List<string> Dependencies;
        public Code(string a, string b)
        {
            AllOfIt = a;
            Name = b;
            CodeLines = Compiler.SplitIntoCodeLines(a);
            Dependencies = Compiler.Dependencies(CodeLines);
        }
    }
    public class Codebase
    {
        public Dictionary<string, Code> Everyone = new();
        public Codebase() { }
        public void AddCode(Code k)
        {
            if (Everyone.ContainsKey(k.Name)) throw new Exception("Codebase has 2 instances of the same file name");
            Everyone[k.Name] = k;
        }
        public List<FileLine> Compile(string File, string Func, List<long> paramss)
        {
            //Note: If the function doesn't exist in the file or any dependencies, it just... Won't compile.
            //I'm also intentionally ignoring any global problems (for now).
            if (!Everyone.ContainsKey(File)) throw new Exception("File, attempted to compile, is outside of Codebase");
            HashSet<string> AllDependencies = new();
            List<string> Order = new();
            Order.Add(File); AllDependencies.Add(File);
            for (int i = 0; i < Order.Count; i++)
            {
                foreach (string dp in Everyone[Order[i]].Dependencies)
                {
                    if (Everyone.ContainsKey(dp))
                    {
                        if (!AllDependencies.Contains(dp))
                        {
                            Order.Add(dp);
                            AllDependencies.Add(dp);
                        }
                    }
                    else throw new Exception("File contains dependency outside of Codebase called " + dp);
                }
            }
            List<string> Res = new();
            string lineA = "f" + Func + "(";
            for (int i = 0; i < paramss.Count; i++)
            {
                lineA += "#" + paramss[i];
                if (i != paramss.Count - 1) lineA += ",";
            }
            lineA += ")";
            Res.Add(lineA); Res.Add("fterminate()"); //Yeah yeah func can also SQL injectt whatever but actually it can't cuz it's already split to code lines
            for(int i = Order.Count - 1; i >= 0; i--)
            {
                Res.AddRange(Everyone[Order[i]].CodeLines);
            }
            return Compiler.CodeLinesToCode(Res);
        }
    }
}
