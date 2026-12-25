namespace DesoloCompiler;

public enum PointerType
{
    Value = 0,
    Pointer = 1,
    Array = 2,
    Function = 3,
    FunctionArray = 4,
    Constant = 5
}

public readonly record struct Pointer(long PointerV, PointerType type, bool Char)
{
    public override string ToString()
    {
        string ToModify = type switch
        {
            PointerType.Value => "#" + PointerV,
            PointerType.Pointer => "#p" + PointerV,
            PointerType.Array => "#a" + PointerV,
            PointerType.Function => "#f" + PointerV,
            PointerType.FunctionArray => "#fa" + PointerV,
            PointerType.Constant => "#c" + PointerV,
            _ => throw new Exception("Invalid pointer type.")
        };
        return Char ? ToModify + "\"" : ToModify;
    }
    public string ToList()
    {
        return ";" + ((int)type).ToString() + ";" + PointerV + ";" + Interpreter.BoolToLong(Char);
    }
}