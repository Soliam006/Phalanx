namespace SpartaDefense.Core
{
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
