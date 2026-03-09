using Ugiw.Domain.Bonuses;

namespace Ugiw.Domain;

public class Gem
{
    public GemId Id { get; }
    public GemColor Color { get; }
    public IBonus? Bonus { get; private set; }

    public Gem(GemId id, GemColor color, IBonus? bonus = null)
    {
        Id = id;
        Color = color;
        Bonus = bonus;
    }

    public void SetBonus(IBonus? bonus) => Bonus = bonus;
}

