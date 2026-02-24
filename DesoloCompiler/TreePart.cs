using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DesoloCompiler;
public enum TType
{
    Defineuop,
    Defineop,
    Define,
    If,
    Else,
    While,
    Until,
    Func,
    Operator,
    UnaryOperator,
    Expression,
    Assignment,
    Root
}
public class TreePart
{
    public List<TreePart> children { get; }
    public string? name { get; set; }
    public Pointer? pnt { get; set; }
    public TType type { get; set; }
    public TreePart(string? nm, Pointer? p, TType t)
    {
        children = new List<TreePart>(); name = nm; pnt = p; type = t;
    }
    public override string ToString()
    {
        string c = "TType: " + type.ToString() + ((name != null) ? ", Name: " + name : "") + ((pnt != null) ? ", Pointer: " + pnt : "") + ((children.Count != 0) ? ", Children: " : "");
        foreach (TreePart child in children)
        {
            c += child.ToString() + ", ";
        }
        return c + " end";
    }
}
