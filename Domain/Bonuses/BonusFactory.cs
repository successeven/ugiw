namespace Ugiw.Domain.Bonuses;

public sealed class BonusFactory
{
    public IBonus CreateLine(MatchOrientation orientation) => new LineBonus(orientation);

    public IBonus CreateBomb() => new BombBonus();
}

