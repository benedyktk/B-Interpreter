using System.Runtime.CompilerServices;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace DesoloCompiler;

public static class Compiler
{
    public static List<FileLine> StringToCode(string Code)
    {
        List<string> CodeLines = SplitIntoCodeLines(Code);
        (LineInfo[] LI, Dictionary<string, int> FTI, Dictionary<string, int> PTI, Dictionary<long, Pointer> CVTP) Stuff = BuildCollection(CodeLines);
        return BuildFCode(CodeLines, Stuff.LI, Stuff.FTI, Stuff.PTI, Stuff.CVTP);
    }
    public static List<FileLine> CodeLinesToCode(List<string> CodeLines)
    {
        (LineInfo[] LI, Dictionary<string, int> FTI, Dictionary<string, int> PTI, Dictionary<long, Pointer> CVTP) Stuff = BuildCollection(CodeLines);
        return BuildFCode(CodeLines, Stuff.LI, Stuff.FTI, Stuff.PTI, Stuff.CVTP);
    }
    public static List<string> SplitIntoCodeLines(string Code)
    {
        string[] RawCodeLines = Code.Split(";");
        List<string> CodeLines = new List<string>();
        foreach (var L in RawCodeLines)
        {
            var Operative = new string(L.Where(C => !char.IsWhiteSpace(C)).ToArray());
            if (Operative.Length != 0 && Operative[0] != '/')
            {
                CodeLines.Add(Operative);
            }
        }

        return CodeLines;
    }
    public static List<string> Dependencies(List<string> pieces)
    {
        List<string> all = new();
        foreach (string Operative in pieces)
        {
            if (Operative[0] != 'u') continue;
            try
            {
                int ReadSpot = 0;
                string TillP = ReadUntil(Operative, ref ReadSpot, '(');
                if (TillP == "using")
                {
                    string TillEP = ReadUntil(Operative, ref ReadSpot, ')');
                    all.Add(TillEP);
                }
                else
                {
                    throw new Exception("Invalid dependency at line " + Operative);
                }
            }
            catch { }
        }
        return (all.Distinct()).ToList();
    }
    private static (LineInfo[] LI, Dictionary<string, int> FTI, Dictionary<string, int> PTI, Dictionary<long, Pointer> CVTP) BuildCollection(List<string> CodeLines)
    {
        Dictionary<string, int> FuncToInt = new Dictionary<string, int>();
        Dictionary<string, int> PlaceToInt = new Dictionary<string, int>();
        Dictionary<long, Pointer> ConstValToPointer = new Dictionary<long, Pointer>();
        LineInfo[] Collection = new LineInfo[CodeLines.Count];
        int TotalId = 0;
        Stack<CType> ToUse = new Stack<CType>();
        for (int I = 0; I < CodeLines.Count; I++)
        {
            string Operative = CodeLines[I];
            switch (Operative[0])
            {
                case 'd' when Operative[6] != 'p' && Operative[6] != 'c':
                    ToUse.Push(CType.Define);
                    break;
                case 'c' when Operative[1] == 'i':
                    ToUse.Push(CType.If);
                    break;
                case 'c' when Operative[1] == 'e':
                    ToUse.Push(CType.Else);
                    break;
                case 'c' when Operative[1] == 'w':
                    ToUse.Push(CType.While);
                    break;
                case 'c' when Operative[1] == 'u':
                    ToUse.Push(CType.Until);
                    break;
            }
            Collection[I] = Operative[0] switch
            {
                'f' => new LineInfo(1, TotalId, CType.None, ToUse.Size),
                '#' => new LineInfo(1, TotalId, CType.None, ToUse.Size),
                'd' when Operative[6] == 'p' || Operative[6] == 'c' => new LineInfo(0, TotalId, CType.None, ToUse.Size),
                'd' => new LineInfo(0, TotalId, CType.Define, ToUse.Size),
                'c' when Operative[1] == 'i' => new LineInfo(1, TotalId, CType.If, ToUse.Size),
                'c' when Operative[1] == 'e' => new LineInfo(1, TotalId, CType.Else, ToUse.Size),
                'c' when Operative[1] == 'w' => new LineInfo(1, TotalId, CType.While, ToUse.Size),
                'c' when Operative[1] == 'u' => new LineInfo(1, TotalId, CType.Until, ToUse.Size),
                '{' => new LineInfo((int)Interpreter.BoolToLong(ToUse.ReadTop() == CType.Define), TotalId, ToUse.ReadTop(), ToUse.Size),
                '}' => new LineInfo((int)Interpreter.BoolToLong(ToUse.ReadTop() == CType.Define || ToUse.ReadTop() == CType.While || ToUse.ReadTop() == CType.Until), TotalId, ToUse.ReadTop(), ToUse.Size),
                'u' => new LineInfo(0, TotalId, CType.None, ToUse.Size),
                _ => throw new Exception("Invalid line start at line " + Operative)
            };
            if (Operative[0] == 'd')
            {
                int ReadSpot = 0;
                string TillP = ReadUntil(Operative, ref ReadSpot, '(');
                if (TillP == "defineconst")
                {
                    Pointer PointerA = ReadPointer(Operative, ref ReadSpot, ConstValToPointer, false);
                    ReadSpot--;
                    ReadUntil(Operative, ref ReadSpot, ',');
                    Pointer PointerB = ReadPointer(Operative, ref ReadSpot, ConstValToPointer, false);
                    ReadSpot--;
                    ReadUntil(Operative, ref ReadSpot, ')');
                    if (PointerA.type != PointerType.Constant)
                    {
                        throw new Exception("Invalid non-constant definition at line " + Operative);
                    }
                    if (ConstValToPointer.ContainsKey(PointerA.PointerV)) throw new Exception("Invalid redefinition of constant " + PointerA);
                    ConstValToPointer.Add(PointerA.PointerV, PointerB);
                }
                else
                {
                    var TillEp = ReadUntil(Operative, ref ReadSpot, ')');
                    switch (TillP)
                    {
                        case "define":
                            FuncToInt.Add(TillEp, TotalId + 1);
                            if (TillEp.Length != 0 && TillEp[0] == '#')
                            {
                                throw new Exception("Invalid function name starting with # called " + TillEp + " at line " + Operative);
                            }
                            break;
                        case "defineplace":
                            PlaceToInt.Add(TillEp, TotalId);
                            if (TillEp.Length != 0 && TillEp[0] == '#')
                            {
                                throw new Exception("Invalid place name starting with # called " + TillEp + " at line " + Operative);
                            }
                            break;
                        default:
                            throw new Exception("Invalid define line at line " + Operative);
                    }
                }
            }
            if (Operative[0] == '}')
            {
                ToUse.Pop();
            }
            TotalId += Collection[I].count;
        }
        return (Collection, FuncToInt, PlaceToInt, ConstValToPointer);
    }

    private static List<FileLine> BuildFCode(List<string> CodeLines, LineInfo[] Collection, Dictionary<string, int> FuncToInt, Dictionary<string, int> PlaceToInt, Dictionary<long, Pointer> ConstValToPointer)
    {
        List<ICodel> FCode = new List<ICodel>();
        List<int> Doofus = new List<int>();
        for (int i = 0; i < Collection[Collection.Length - 1].ID + 1; i++) Doofus.Add(0);
        Dictionary<int, long> RequiredAms = new Dictionary<int, long>();
        Stack<FuncInfo> Function = new Stack<FuncInfo>();
        for (int I = 0; I < CodeLines.Count; I++)
        {
            string Operative = CodeLines[I];
            int ReadSpot = 0;
            switch (Operative[0])
            {
                case 'f':
                    {
                        ReadSpot++;
                        var Str = ReadUntil(Operative, ref ReadSpot, '(');
                        List<Pointer> LInfo = new List<Pointer>();
                        string Jic = "";
                        if (Str == "except" || Str == "jump" || Str == "submit")
                        {
                            Jic = ReadUntil2(Operative, ref ReadSpot);
                            if (ReadSpot == Operative.Length)
                            {
                                ReadSpot -= 2;
                            }
                        }
                        while (PointerStart(Operative[ReadSpot]))
                        {
                            var Pnt = ReadPointer(Operative, ref ReadSpot, ConstValToPointer);
                            FuncLimitCheck(Function, Pnt);
                            LInfo.Add(Pnt);
                            if (Operative[ReadSpot] != ')')
                            {
                                ReadUntil(Operative, ref ReadSpot, ',');
                            }
                        }
                        Pointer[] Info = LInfo.ToArray();
                        ReadUntil(Operative, ref ReadSpot, ')');
                        ICodel Codel = Str switch
                        {
                            "submit" when Info.Length == 0 => new StringLine(Jic.Replace('_', ' '), true),
                            "submit" => throw new Exception("Invalid amount of parameters in Return function at line " + Operative),
                            "return" when Info.Length == 0 => new Return(null),
                            "return" when Info.Length == 1 => new Return(Info[0]),
                            "return" => throw new Exception("Invalid amount of parameters in Return function at line " + Operative),
                            "write" when Info.Length != 1 => throw new Exception("Invalid amount of parameters in Write function at line " + Operative),
                            "write" => new Operation(Info, new Pointer(0, 0, false), OperationCode.WriteS),
                            "newline" when Info.Length != 0 => throw new Exception("Invalid amount of parameters in Newline function at line " + Operative),
                            "newline" => new Operation(Info, new Pointer(0, 0, false), OperationCode.NewLine),
                            "jump" when Info.Length == 0 => new Jump(PlaceEval(Jic, PlaceToInt, ConstValToPointer), new Pointer(1, 0, false), false),
                            "jump" when Info.Length == 1 => new Jump(PlaceEval(Jic, PlaceToInt, ConstValToPointer), Info[0], false),
                            "jump" => throw new Exception("Invalid amount of parameters in Jump function at line " + Operative),
                            "except" when Info.Length == 0 => new StringLine(Jic.Replace('_', ' '), false),
                            "except" => throw new Exception("Invalid amount of parameters in Except function at line " + Operative),
                            "terminate" when Info.Length != 0 => throw new Exception("Invalid amount of parameters in Terminate function at line " + Operative),
                            "terminate" => new Jump(new Pointer(-1, PointerType.Value, false), new Pointer(1, 0, false), false),
                            "exceptadd" when Info.Length != 1 => throw new Exception("Invalid amount of parameters in ExceptAdd function at line " + Operative),
                            "exceptadd" => new Operation(Info, new Pointer(0, 0, false), OperationCode.ExceptAdd),
                            "exceptsend" when Info.Length != 0 => throw new Exception("Invalid amount of parameters in ExceptSend function at line " + Operative),
                            "exceptsend" => new Operation(Info, new Pointer(0, 0, false), OperationCode.ExceptSend),
                            "remove" when Info.Length != 1 => throw new Exception("Invalid amount of parameters in Remove function at line " + Operative),
                            "remove" => new Operation(Info, new Pointer(0, 0, false), OperationCode.Remove),
                            "readint" or "readstring" or "readdone" or "subread" or "subdone" or "hasval" or "readtime" => throw new Exception("No return line of system function at line " + Operative),
                            _ => new FunctionCall(Info, null, FuncEval(Str, FuncToInt, ConstValToPointer, Function))
                        };
                        FCode.Add(Codel);
                        break;
                    }
                case '#':
                    {
                        ReadSpot = 0;
                        Pointer Destination = ReadPointer(Operative, ref ReadSpot, ConstValToPointer);
                        FuncLimitCheck(Function, Destination);
                        if (Operative[ReadSpot] != '=')
                        {
                            throw new Exception("Invalid post-pointer symbol at line " + Operative);
                        }
                        ReadSpot++;
                        if (Operative[ReadSpot] == 'f')
                        {
                            ReadSpot++;
                            string Str = ReadUntil(Operative, ref ReadSpot, '(');
                            switch (Str)
                            {
                                case "readint":
                                    FCode.Add(new Operation(new Pointer[0], Destination, OperationCode.ReadInt));
                                    break;
                                case "readstring":
                                    FCode.Add(new Operation(new Pointer[0], Destination, OperationCode.ReadString));
                                    break;
                                case "subread":
                                    FCode.Add(new Operation(new Pointer[0], Destination, OperationCode.SubRead));
                                    break;
                                case "subdone":
                                    FCode.Add(new Operation(new Pointer[0], Destination, OperationCode.SubDone));
                                    break;
                                case "readdone":
                                    FCode.Add(new Operation(new Pointer[0], Destination, OperationCode.ReadDone));
                                    break;
                                case "readtime":
                                    FCode.Add(new Operation(new Pointer[0], Destination, OperationCode.ReadTime));
                                    break;
                                case "submit":
                                case "return":
                                case "write":
                                case "newline":
                                case "jump":
                                case "except":
                                case "exceptadd":
                                case "exceptsend":
                                case "remove":
                                    throw new Exception("Invalid existence of return line of system function at line " + Operative);
                                default:
                                    List<Pointer> Info = new List<Pointer>();
                                    while (PointerStart(Operative[ReadSpot]))
                                    {
                                        Pointer Pnt = ReadPointer(Operative, ref ReadSpot, ConstValToPointer);
                                        FuncLimitCheck(Function, Pnt);
                                        Info.Add(Pnt);
                                        if (Operative[ReadSpot] != ')')
                                        {
                                            ReadUntil(Operative, ref ReadSpot, ',');
                                        }
                                    }
                                    ReadUntil(Operative, ref ReadSpot, ')');
                                    if (Str == "hasval")
                                    {
                                        FCode.Add(new Operation(Info.ToArray(), Destination, OperationCode.HasVal));
                                    }
                                    else
                                    {
                                        FCode.Add(new FunctionCall(Info.ToArray(), Destination, FuncEval(Str, FuncToInt, ConstValToPointer, Function)));
                                    }
                                    break;
                            }
                        }
                        else if (Operative[ReadSpot] == 'F')
                        {
                            ReadSpot++;
                            string Str = ReadUntil(Operative, ref ReadSpot, '(');
                            switch (Str)
                            {
                                case "readint":
                                case "readstring":
                                case "subread":
                                case "subdone":
                                case "readdone":
                                case "submit":
                                case "return":
                                case "write":
                                case "newline":
                                case "jump":
                                case "except":
                                case "exceptadd":
                                case "exceptsend":
                                case "remove":
                                    throw new Exception("Invalid attempt at using system function as lambda function at line " + Operative);
                                default:
                                    FCode.Add(new Operation([FuncEval(Str, FuncToInt, ConstValToPointer, Function)], Destination, OperationCode.Assign)); break;
                            }
                        }
                        else if (Operative[ReadSpot] == 'P')
                        {
                            ReadSpot++;
                            string Str = ReadUntil(Operative, ref ReadSpot, '(');
                            FCode.Add(new Operation([PlaceEval(Str, PlaceToInt, ConstValToPointer)], Destination, OperationCode.Assign)); break;
                        }
                        else
                        {
                            string UOp = ReadUntil(Operative, ref ReadSpot, '#');
                            ReadSpot--;
                            Pointer Pnt = ReadPointer(Operative, ref ReadSpot, ConstValToPointer);
                            FuncLimitCheck(Function, Pnt);
                            List<Pointer> Arguments = new List<Pointer>(); Arguments.Add(Pnt);
                            if (ReadSpot == Operative.Length)
                            {
                                FCode.Add(new Operation(Arguments.ToArray(), Destination, IdentifyUOp(UOp, Operative)));
                            }
                            else
                            {
                                string BOp = ReadUntil(Operative, ref ReadSpot, '#');
                                ReadSpot--;
                                Pointer Pointer = ReadPointer(Operative, ref ReadSpot, ConstValToPointer);
                                FuncLimitCheck(Function, Pointer);
                                Arguments.Add(Pointer);
                                FCode.Add(new Operation(Arguments.ToArray(), Destination, IdentifyBOp(BOp, Operative)));
                            }
                        }
                        break;
                    }
                case 'd':
                    {
                        string TillP = ReadUntil(Operative, ref ReadSpot, '(');
                        if (TillP == "define")
                        {
                            string TillEp = ReadUntil(Operative, ref ReadSpot, ')');
                            Function.Push(new FuncInfo(FuncToInt[TillEp], 0));
                            Doofus[FCode.Count + 1] = 1;
                        }
                        break;
                    }
                case 'c':
                    {
                        ReadSpot++;
                        string ConditionalType = ReadUntil(Operative, ref ReadSpot, '(');
                        CType CType = ConditionalType switch
                        {
                            "if" => CType.If,
                            "else" => CType.Else,
                            "while" => CType.While,
                            "until" => CType.Until,
                            _ => throw new Exception("Invalid conditional after c at line " + Operative)
                        };
                        int ClosingLine = -1;
                        int StackSize = Collection[I].stacksize;
                        for (int J = I; J < CodeLines.Count && ClosingLine == -1; J++)
                        {
                            if (CodeLines[J][0] == '}' && Collection[J].stacksize == StackSize && CType == Collection[I].ctype)
                            {
                                ClosingLine = Collection[J].ID;
                            }
                        }
                        if (ClosingLine == -1)
                        {
                            throw new Exception("No ending parentheses of conditional at line " + Operative);
                        }
                        Pointer Pnt = ReadPointer(Operative, ref ReadSpot, ConstValToPointer);
                        FuncLimitCheck(Function, Pnt);
                        ReadUntil(Operative, ref ReadSpot, ')');
                        FCode.Add(new Jump(new Pointer(ClosingLine + Interpreter.BoolToLong(CType is CType.While or CType.Until), PointerType.Value, false), Pnt, CType != CType.Else && CType != CType.Until));
                        break;
                    }
                case '{' when Operative.Length == 1:
                    {
                        if (Collection[I].ctype == CType.Define)
                        {
                            FCode.Add(new StringLine("Entered function body without calling it.", false));
                        }

                        break;
                    }
                case '}' when Operative.Length == 1:
                    {
                        if (Collection[I].ctype == CType.Define)
                        {
                            FCode.Add(new Return(null));
                            Doofus[FCode.Count - 1] -= 1;
                            RequiredAms.Add(Function.ReadTop().FuncLine, Function.ReadTop().PointerMax);
                        }
                        if (Collection[I].ctype == CType.While || Collection[I].ctype == CType.Until)
                        {
                            CType Current = Collection[I].ctype;
                            int StackSize = Collection[I].stacksize;
                            int ClosingLine = -1;
                            for (int J = I; J >= 0 && ClosingLine == -1; J--)
                            {
                                if (CodeLines[J][0] == 'c' && Collection[J].stacksize == StackSize && Current == Collection[J].ctype)
                                {
                                    ClosingLine = Collection[J].ID;
                                }
                            }
                            if (ClosingLine == -1)
                            {
                                throw new Exception("No ending parentheses of conditional at line " + Operative);
                            }
                            FCode.Add(new Jump(new Pointer(ClosingLine, PointerType.Value, false), new Pointer(1, 0, false), false));
                        }
                        break;
                    }
                case 'u':
                    break;
                default:
                    throw new Exception("Invalid line start at line " + Operative);
            }
            if ((Operative[0] == 'f' || Operative[0] == '#' || Operative[0] == 'c') && (ReadSpot < Operative.Length && !(ReadSpot + 1 == Operative.Length && Operative[ReadSpot] == ')')))
            {
                throw new Exception("Unexpected text after end of line " + Operative);
            }
        }
        Stack<long> Maxes = new Stack<long>();
        List<FileLine> FinalVer = new List<FileLine>();
        for (int I = 0; I < FCode.Count; I++)
        {
            if (Doofus[I] == 1) Maxes.Push(RequiredAms[I]);
            else if (Doofus[I] == -1) Maxes.Pop();
            if (Maxes.Size == 0) FinalVer.Add(new FileLine(FCode[I], 0));
            else FinalVer.Add(new FileLine(FCode[I], Maxes.ReadTop()));
        }
        return FinalVer;
    }
    public static Pointer FuncEval(string FunctionName, Dictionary<string, int> FuncToInt, Dictionary<long, Pointer> ConstValToPointer, Stack<FuncInfo> Function)
    {
        int creation = 0;
        if (FunctionName[0] == '#')
        {
            Pointer k = ReadPointer(FunctionName, ref creation, ConstValToPointer);
            FuncLimitCheck(Function, k);
            return k;
        }
        if (FuncToInt.TryGetValue(FunctionName, out int Val))
        {
            return new Pointer(Val, PointerType.Value, false);
        }
        else
        {
            throw new Exception("Called function named " + FunctionName + " has not been defined.");
        }
    }
    public static Pointer PlaceEval(string PlaceName, Dictionary<string, int> PlaceToInt, Dictionary<long, Pointer> ConstValToPointer)
    {
        int creation = 0;
        if (PlaceName[0] == '#') return ReadPointer(PlaceName, ref creation, ConstValToPointer);
        if (PlaceToInt.TryGetValue(PlaceName, out int Val))
        {
            return new Pointer(Val, PointerType.Value, false);
        }
        else
        {
            throw new Exception("Jumped-to place named " + PlaceName + " has not been defined.");
        }
    }
    public static void FuncLimitCheck(Stack<FuncInfo> ToTry, Pointer Importance)
    {
        if ((Importance.type == PointerType.Function || Importance.type == PointerType.FunctionArray) && Importance.PointerV + 1 > ToTry.ReadTop().PointerMax)
        {
            ToTry.Main[ToTry.Main.Count - 1] = new FuncInfo(ToTry.ReadTop().FuncLine, Importance.PointerV + 1);
        }
    }
    private static Pointer ReadPointer(string Code, ref int ReadSpot, Dictionary<long, Pointer> ConstValToPointer, bool need = true)
    {
        ReadSpot++;
        if (ReadSpot + 1 < Code.Length && Code[ReadSpot + 1] == '\"')
        {
            ReadSpot += 2;
            return new Pointer(Code[ReadSpot - 2], 0, true);
        }
        PointerType PointerValue = PointerType.Value;
        switch (Code[ReadSpot])
        {
            case 'f' when ReadSpot + 5 <= Code.Length && Code[ReadSpot..(ReadSpot + 5)] == "false":
                ReadSpot += 5;
                return new Pointer(0, PointerType.Value, false);
            case 't' when ReadSpot + 4 <= Code.Length && Code[ReadSpot..(ReadSpot + 4)] == "true":
                ReadSpot += 4;
                return new Pointer(1, PointerType.Value, false);
            case 'f' when Code[ReadSpot + 1] == 'a':
                PointerValue = PointerType.FunctionArray;
                ReadSpot += 2;
                break;
            case 'p':
                PointerValue = PointerType.Pointer;
                ReadSpot++;
                break;
            case 'a':
                PointerValue = PointerType.Array;
                ReadSpot++;
                break;
            case 'f':
                PointerValue = PointerType.Function;
                ReadSpot++;
                break;
            case 'c':
                PointerValue = PointerType.Constant;
                ReadSpot++;
                break;
        }
        if (!Number(Code[ReadSpot]))
        {
            throw new Exception("Invalid pointer reference at line " + Code);
        }
        int Start = ReadSpot;
        while (ReadSpot < Code.Length && Number(Code[ReadSpot]) && !(Code[ReadSpot] == '-' && ReadSpot != Start))
        {
            ReadSpot++;
        }
        string CreatedNum = Code[Start..ReadSpot]; Pointer res;
        if (ReadSpot < Code.Length && Code[ReadSpot] == '\"')
        {
            ReadSpot++;
            res = new Pointer(long.Parse(CreatedNum), PointerValue, true);
        }
        else res = new Pointer(long.Parse(CreatedNum), PointerValue, false);
        long initPointer = res.PointerV;
        long loop = 100000;
        while (res.type == PointerType.Constant && need)
        {
            if (ConstValToPointer.TryGetValue(res.PointerV, out Pointer Val))
            {
                res = Val;
            }
            else
            {
               throw new Exception("Constant pointer index " + res.PointerV + " has not been defined.");
            }
            loop--;
            if (loop < 0) throw new Exception("Infinite pointer loop starting at #c" + initPointer + " detected; exceeded 100000 rounds");
        }
        return res;
    }
    private static string ReadUntil(string Code, ref int ReadSpot, char C)
    {
        int Start = ReadSpot;
        int Next = Code.IndexOf(C, ReadSpot);
        if (Next == -1)
        {
            throw new Exception("Unexpected end of line at line " + Code);
        }

        ReadSpot = Next + 1;
        return Code[Start..Next];
    }

    private static string ReadUntil2(string Code, ref int ReadSpot)
    {
        int Start = ReadSpot;
        while (ReadSpot < Code.Length && Code[ReadSpot] != ')' && Code[ReadSpot] != ',')
        {
            ReadSpot++;
        }
        if (ReadSpot == Code.Length)
        {
            throw new Exception("Unexpected end of line at line " + Code);
        }

        ReadSpot++;
        return Code[Start..(ReadSpot - 1)];
    }

    private static bool Number(char C)
    {
        return C is '0' or '1' or '2' or '3' or '4' or '5' or '6' or '7' or '8' or '9' or '-';
    }

    private static bool PointerStart(char C)
    {
        return C == '#';
    }

    private static OperationCode IdentifyUOp(string UOp, string Line)
    {
        return UOp switch
        {
            "-" => OperationCode.UnaryMinus,
            "i!" => OperationCode.BitwiseNot,
            "!" => OperationCode.LogicalNot,
            "r" => OperationCode.Random,
            "" => OperationCode.Assign,
            _ => throw new Exception("Invalid unary operation name called " + UOp + " at line " + Line)
        };
    }

    private static OperationCode IdentifyBOp(string BOp, string Line)
    {
        return BOp switch
        {
            "+" => OperationCode.Plus,
            "-" => OperationCode.Minus,
            "*" => OperationCode.Multiply,
            "/" => OperationCode.Divide,
            "%" => OperationCode.Modulo,
            "&" => OperationCode.And,
            "|" => OperationCode.Or,
            "^" => OperationCode.Xor,
            "<<" => OperationCode.LeftShift,
            ">>" => OperationCode.RightShift,
            "==" => OperationCode.Equal,
            "!=" => OperationCode.NotEqual,
            ">" => OperationCode.Greater,
            ">=" => OperationCode.GreaterOrEqual,
            "<" => OperationCode.Lesser,
            "<=" => OperationCode.LesserOrEqual,
            _ => throw new Exception("Invalid binary operation name called " + BOp + " at line " + Line)
        };
    }
}