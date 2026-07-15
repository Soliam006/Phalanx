namespace SpartaDefense.Core
{
    /// <summary>
    /// Logical classification of a defending unit. The numeric order is preserved
    /// so existing serialized data (0 = Archer, 1 = Swordsman, 2 = Squire) stays valid.
    /// </summary>
    public enum UnitType
    {
        Archer,
        Swordsman,
        Squire,
        Lancer,
        General,
        Merchant
    }

    public enum UnitStateType
    {
        Idle,
        Searching,
        Attack,
        Dead
    }

    public enum EnemyStateType
    {
        Walking,
        Attack,
        Dead
    }

    public enum UnitAttackMode
    {
        Melee,
        Projectile,
        LinePiercing,
        Aura
    }

    public enum ProjectileType
    {
        Arrow,
        Javelin
    }

    public enum CoinType
    {
        Bronze,
        Silver,
        Gold
    }
}
