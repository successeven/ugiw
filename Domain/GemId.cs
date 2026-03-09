namespace Ugiw.Domain;

public readonly record struct GemId(int Value)
{
    public override string ToString() => Value.ToString();
}

