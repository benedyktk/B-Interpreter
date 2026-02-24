using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace DesoloCompiler;
public interface IToken
{
    int charspot { get; }
};
public enum PointerType
{
    Value = 0,
    Pointer = 1,
    Array = 2,
    Function = 3,
    FunctionArray = 4,
    Temporary = 5,
    Constant = 6
}
public readonly record struct Pointer(int PointerV, PointerType type, bool Char, int charspot) : IToken
{
    public override string ToString()
    {
        string ToModify = type switch
        {
            PointerType.Value => PointerV.ToString(),
            PointerType.Pointer => "p" + PointerV,
            PointerType.Array => "a" + PointerV,
            PointerType.Function => "f" + PointerV,
            PointerType.FunctionArray => "fa" + PointerV,
            PointerType.Temporary => "t" + PointerV,
            PointerType.Constant => "c" + PointerV,
            _ => throw new Exception("Invalid pointer type.")
        };
        return Char ? ToModify + "\"" : ToModify;
    }
}
public enum CType
{
    Defineconst,
    Defineplace,
    Define,
    Defineuop,
    Defineop,
    If,
    Else,
    While,
    Until
}
public readonly record struct Declaration(CType type, int charspot) : IToken
{
    public override string ToString() => type.ToString();
    public static implicit operator TType(Declaration a)
    {
        return a.type switch
        {
            CType.Defineconst => TType.Func,
            CType.Defineplace => TType.Func,
            CType.Define => TType.Define,
            CType.Defineuop => TType.Defineuop,
            CType.Defineop => TType.Defineop,
            CType.If => TType.If,
            CType.Else => TType.Else,
            CType.While => TType.While,
            CType.Until => TType.Until
        };
    }
}
public readonly record struct Function(string name, int charspot) : IToken
{
    public override string ToString() => name;
}
public readonly record struct Operator(string name, int charspot) : IToken
{
    public override string ToString() => name;
}
public readonly record struct StringLiteral(string literal, int charspot) : IToken
{
    public override string ToString() => literal;
}
public enum SType
{
    equals,
    comma,
    semicolon,
    smoothendbracket,
    weirdendbracket,
    smoothstartbracket,
    weirdstartbracket
}
public readonly record struct Splitter(SType type, int charspot) : IToken
{
    public override string ToString()
    {
        return type switch{
            SType.equals => "=",
            SType.comma => ",",
            SType.semicolon => ";",
            SType.smoothendbracket => ")",
            SType.weirdendbracket => "}",
            SType.smoothstartbracket => "(",
            SType.weirdstartbracket => "{"
        };
    }
}