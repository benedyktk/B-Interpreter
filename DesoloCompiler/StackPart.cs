namespace DesoloCompiler;

public record StackPart(long?[] PassedOn, int ReturnLine)
{
    public override string ToString()
    {
        string Totality = "";
        for (long I = 0; I < PassedOn.Length; I++)
        {
            Totality += $"f{I}={PassedOn[I]}, ";
        }
        Totality += "rl=" + ReturnLine;
        return Totality;
    }
}