using System.Net.Http.Headers;

namespace DesoloCompiler;
public class Parser
{
    List<IToken> Tokens { get; }
    int ReadSpot { get; set; }
    public Parser(List<IToken> a)
    {
        Tokens = a;
        ReadSpot = 0;
    }
    public TreePart Parse()
    {
        TreePart root = new TreePart(null, null, TType.Root);
        RecParse(root);        
        return root;
    }
    public void ReadExpression(TreePart me)
    {
        TreePart e = new TreePart(null, null, TType.Expression);
        me.children.Add(e); ReadSpot++; RecParse(e);
    }
    public TreePart ReadExpressionAddless()
    {
        TreePart e = new TreePart(null, null, TType.Expression);
        ReadSpot++; RecParse(e); return e;
    }
    public TreePart ReadSomething(TreePart me, TreePart input)
    {
        me.children.Add(input); ReadSpot++; RecParse(input); return input;
    }
    public void RecParse(TreePart me)
    {
        switch (me.type)
        {
            case TType.Expression:
                switch (Tokens[ReadSpot])
                {
                    case Pointer pointer:
                        me.pnt = pointer; return;
                    case StringLiteral sl:
                        me.name = sl.literal; return;
                    case Function fc:
                        ReadSomething(me, new TreePart(fc.name, null, TType.Func)); return;
                    case Splitter sl when sl.type == SType.smoothstartbracket:
                        TreePart arg1 = ReadExpressionAddless();
                        switch (Tokens[ReadSpot])
                        {
                            case Function fc:
                                TreePart op = new TreePart(fc.name, null, TType.Operator);
                                TreePart arg2 = ReadExpressionAddless();
                                op.children.Add(arg1); op.children.Add(arg2); break;
                            default:
                                throw new Exception("Invalid token after pointer.");
                        }
                        ReadSpot++;
                        return;
                    default:
                        throw new Exception("Invalid expression start.");
                }
            case TType.Assignment:
                ReadExpression(me);
                switch (Tokens[ReadSpot])
                {
                    case Splitter sl when sl.type == SType.semicolon:
                        return;
                    default:
                        throw new Exception("Improperly closed assignment.");
                }
            case TType.Func:
                switch (Tokens[ReadSpot])
                {
                    case Splitter sl when sl.type == SType.smoothstartbracket:
                        while (((Splitter)Tokens[ReadSpot]).type != SType.smoothendbracket)
                        {
                            ReadExpression(me);
                        }
                        return;
                    default:
                        throw new Exception("No opening bracket after function call.");
                }
            case TType.Operator: return;
            default:
                while (ReadSpot < Tokens.Count)
                {
                    switch (Tokens[ReadSpot])
                    {
                        case Pointer pnt:
                            ReadSomething(me, new TreePart(null, pnt, TType.Assignment)); break;
                        case Declaration dcl:
                            ReadSpot++;
                            switch (Tokens[ReadSpot])
                            {
                                case Splitter sl when sl.type == SType.smoothstartbracket:
                                    TType ttype = (TType)dcl;
                                    switch (ttype)
                                    {
                                        case TType.Func:
                                            ReadSomething(me, new TreePart(null, null, ttype)); break;
                                        default:
                                            TreePart baby = ReadExpressionAddless();
                                            switch (Tokens[ReadSpot])
                                            {
                                                case Splitter sl2 when sl2.type == SType.weirdstartbracket:
                                                    TreePart newbie = ReadSomething(me, new TreePart(null, null, ttype));
                                                    newbie.children.Add(baby); break;
                                            }
                                            break;
                                    }
                                    break;
                                default:
                                    throw new Exception("Invalid symbol after declaration.");
                            }
                            break;
                        case Function fc:
                            ReadSomething(me, new TreePart(null, null, TType.Func)); break;
                        case Splitter sl when sl.type == SType.weirdendbracket:
                                ReadSpot++;
                            return;
                        default:
                            throw new Exception("Invalid start of line.");
                    }
                }
                return;
        }
    }
}

