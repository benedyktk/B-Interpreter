namespace DesoloCompiler;
public readonly record struct FuncInfo(string FuncName, int PointerMax)
{
    public override string ToString()
    {
        return "FuncName: " + FuncName + " CurMaxPointer: " + PointerMax;
    }
}
public readonly record struct LineInfo(int count, int ID, CType ctype, int stacksize)
{
    public override string ToString()
    {

        string conditional = ctype switch
        {
            CType.Define => "define",
            CType.If => "if",
            CType.Else => "else",
            CType.While => "while",
            CType.Until => "until",
            _ => throw new Exception("Invalid CType")
        };
        return "B#Lines " + count + ", B#ID " + ID + ", Ctype " + conditional + ", Layer " + stacksize;
    }
}