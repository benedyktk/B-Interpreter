namespace DesoloCompiler;
public class Parser(List<IToken> Tokens)
{
    int ReadSpot { get; set; }

    public TreePart Parse()
    {
        TreePart root = new TreePart(null, null, TType.Root);
        RecParse(root);
        return root;
    }

    private void ReadExpression(TreePart me)
    {
        TreePart e = new TreePart(null, null, TType.Expression);
        me.children.Add(e);
        ReadSpot++;
        RecParse(e);
        ReadSpot++;
    }

    private TreePart ReadExpressionAddless()
    {
        TreePart e = new TreePart(null, null, TType.Expression);
        ReadSpot++;
        RecParse(e);
        ReadSpot++;
        return e;
    }

    private TreePart ReadSomething(TreePart me, TreePart input)
    {
        me.children.Add(input);
        ReadSpot++;
        RecParse(input);
        ReadSpot++;
        return input;
    }

    private void RecParse(TreePart me)
    {
        switch (me.type)
        {
            case TType.Expression:
                switch (Tokens[ReadSpot])
                {
                    case Pointer pointer:
                        me.pnt = pointer;
                        return;
                    case StringLiteral sl:
                        me.name = sl.literal;
                        return;
                    case Function fc:
                        ReadSomething(me, new TreePart(fc.name, null, TType.Func));
                        return;
                    case Operator op:
                        ReadSomething(me, new TreePart(op.name, null, TType.UnaryOperator));
                        return;
                    case Splitter { type: SType.smoothstartbracket }:
                        TreePart arg1 = ReadExpressionAddless();
                        if (Tokens[ReadSpot] is Function fc1)
                        {
                            TreePart op = new TreePart(fc1.name, null, TType.Operator);
                            me.children.Add(op);
                            TreePart arg2 = ReadExpressionAddless();
                            op.children.Add(arg1);
                            op.children.Add(arg2);
                        }
                        else
                        {
                            throw new Exception("Invalid token after pointer.");
                        }
                        return;
                    default:
                        throw new Exception("Invalid expression start.");
                }
            case TType.Assignment:
                ReadExpression(me);
                if (Tokens[ReadSpot] is Splitter { type: SType.semicolon })
                {
                    return;
                }
                throw new Exception("Improperly closed assignment.");
            case TType.Func:
                if (Tokens[ReadSpot] is Splitter { type: SType.smoothstartbracket })
                {
                    while (((Splitter)Tokens[ReadSpot]).type != SType.smoothendbracket)
                    {
                        ReadExpression(me);
                    }
                    return;
                }
                throw new Exception("No opening bracket after function call.");
            case TType.Operator:
                return;
            default:
                while (ReadSpot < Tokens.Count)
                {
                    switch (Tokens[ReadSpot])
                    {
                        case Pointer pnt:
                            ReadSomething(me, new TreePart(null, pnt, TType.Assignment));
                            break;
                        case Declaration dcl:
                            ReadSpot++;
                            if (Tokens[ReadSpot] is not Splitter { type: SType.smoothstartbracket })
                            {
                                throw new Exception("Invalid symbol after declaration.");
                            }
                            TType ttype = dcl;
                            if (ttype == TType.Func)
                            {
                                ReadSomething(me, new TreePart(ttype.ToString(), null, ttype));
                            }
                            else
                            {
                                TreePart baby = ReadExpressionAddless();
                                if (Tokens[ReadSpot] is Splitter { type: SType.weirdstartbracket })
                                {
                                    TreePart newbie = ReadSomething(me, new TreePart(null, null, ttype));
                                    newbie.children.Add(baby);
                                }
                            }

                            break;
                        case Function fn:
                            ReadSomething(me, new TreePart(fn.name, null, TType.Func));
                            break;
                        case Splitter { type: SType.weirdendbracket }:
                            return;
                        default:
                            throw new Exception("Invalid start of line.");
                    }
                }
                return;
        }
    }
}