using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DesoloCompiler;
public class Tokenizer
{
    int ReadSpot { get; set; }
    string Code { get; }
    public Tokenizer(string c)
    {
        ReadSpot = 0; Code = c;
    }
    public static List<IToken> ConvertToTokens(string Code)
    {
        return new Tokenizer(Code).Tokenize();
    }
    public List<IToken> Tokenize()
    {
        List<IToken> Tokens = new List<IToken>();
        while (ReadSpot < Code.Length)
        {
            switch (Code[ReadSpot])
            {
                case '#':
                    Tokens.Add(ReadPointer()); break;
                case char c when char.IsWhiteSpace(c):
                    ReadSpot++; break;
                case '=':
                    ReadSpot++; Tokens.Add(new Splitter(SType.equals, ReadSpot)); break;
                case ',':
                    ReadSpot++; Tokens.Add(new Splitter(SType.comma, ReadSpot)); break;
                case ';':
                    ReadSpot++; Tokens.Add(new Splitter(SType.semicolon, ReadSpot)); break;
                case ')':
                    ReadSpot++; Tokens.Add(new Splitter(SType.smoothendbracket, ReadSpot)); break;
                case '}':
                    ReadSpot++; Tokens.Add(new Splitter(SType.weirdendbracket, ReadSpot)); break;
                case '{':
                    ReadSpot++; Tokens.Add(new Splitter(SType.weirdstartbracket, ReadSpot)); break;
                case '\"':  
                    ReadSpot++; Tokens.Add(new StringLiteral(ReadUntilStrong('\"'), ReadSpot)); break;
                case '\\':
                    ReadSpot++; ReadUntilStrong('\\'); break;
                default:
                    var Stuff = ReadUntilAN();
                    switch (Stuff.Till)
                    {
                        case ' ':
                        case '(':
                            switch (Stuff.Read)
                            {
                                case "defineconst": Tokens.Add(new Declaration(CType.Defineconst, ReadSpot)); break;
                                case "defineplace": Tokens.Add(new Declaration(CType.Defineplace, ReadSpot)); break;
                                case "defineuop": Tokens.Add(new Declaration(CType.Defineuop, ReadSpot)); break;
                                case "defineop": Tokens.Add(new Declaration(CType.Defineop, ReadSpot)); break;
                                case "define": Tokens.Add(new Declaration(CType.Define, ReadSpot)); break;
                                case "if": Tokens.Add(new Declaration(CType.If, ReadSpot)); break;
                                case "else": Tokens.Add(new Declaration(CType.Else, ReadSpot)); break;
                                case "while": Tokens.Add(new Declaration(CType.While, ReadSpot)); break;
                                case "until": Tokens.Add(new Declaration(CType.Until, ReadSpot)); break;
                                case string a: Tokens.Add(new Function(a, ReadSpot)); break; 
                            }
                            if (Stuff.Till == '(')
                            {
                                Tokens.Add(new Splitter(SType.smoothstartbracket, ReadSpot));
                            }
                            break;
                        case '#':
                            Tokens.Add(new Function(Stuff.Read, ReadSpot)); break;
                        default:
                            throw new Exception("Unexpected end of line");
                    }
                    break;
            }
        }
        return Tokens;
    }
    private Pointer ReadPointer()
    {
        ReadSpot++;
        if (ReadSpot + 1 < Code.Length && Code[ReadSpot + 1] == '\"')
        {
            ReadSpot += 2;
            return new Pointer(Code[ReadSpot - 2], 0, true, ReadSpot);
        }
        PointerType PointerValue = PointerType.Value;
        switch (Code[ReadSpot])
        {
            case 'f' when ReadSpot + 5 <= Code.Length && Code[ReadSpot..(ReadSpot + 5)] == "false":
                ReadSpot += 5;
                return new Pointer(0, PointerType.Value, false, ReadSpot);
            case 't' when ReadSpot + 4 <= Code.Length && Code[ReadSpot..(ReadSpot + 4)] == "true":
                ReadSpot += 4;
                return new Pointer(1, PointerType.Value, false, ReadSpot);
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
        if (!Char.IsDigit(Code[ReadSpot]) && Code[ReadSpot] != '-')
        {
            throw new Exception("Invalid pointer reference at line " + Code);
        }
        int Start = ReadSpot;
        while (ReadSpot < Code.Length && (Char.IsDigit(Code[ReadSpot]) || (Code[ReadSpot] == '-' && ReadSpot != Start)))
        {
            ReadSpot++;
        }
        var CreatedNum = Code[Start..ReadSpot];
        if (ReadSpot < Code.Length && Code[ReadSpot] == '\"')
        {
            ReadSpot++;
            return new Pointer(int.Parse(CreatedNum), PointerValue, true, ReadSpot);
        }
        return new Pointer(int.Parse(CreatedNum), PointerValue, false, ReadSpot);
    }
    private string ReadUntilStrong(char C)
    {
        var Start = ReadSpot;
        var Next = Code.IndexOf(C, ReadSpot);
        if (Next == -1)
        {
            throw new Exception("Unexpected end of line at line " + Code);
        }
        ReadSpot = Next + 1;
        return Code[Start..Next];
    }
    private (string Read, char Till) ReadUntilAN()
    {
        var Start = ReadSpot;
        while (ReadSpot < Code.Length && Continue(Code[ReadSpot])) ReadSpot++; ReadSpot++;
        string Temp = new string(Code[Start..(ReadSpot - 1)].Where(C => !char.IsWhiteSpace(C)).ToArray());
        if (Temp.IndexOf(';') != -1)
        {
            throw new Exception("Unexpected end of line.");
        }
        return (Temp, Code[ReadSpot - 1]);
    }
    private static bool Continue(char c)
    {
        return c == '#' || c == '(' || c == ')' || c == '{' || c == '}' || c == ',' || c == ';' || c == '=' || c == ' ';
    }
}