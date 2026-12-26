using Avalonia.Media;
using GameGui.World;

namespace GameGui.Models;

public record Pickup(float X, float Y, ItemId ItemId, int Count);

public sealed class Firefly
{
    public float X, Y, Phase, Speed;
}

public sealed class Enemy
{
    public int Kind;
    public float X, Y, Hp, MaxHp, Speed, Radius, ContactDamage, HitFlash, KnockX, KnockY, ShootCd;
    public int XpReward;
    public Color DeathColor;
    public ChunkEnemySpawn? SourceSpawn;
}

public sealed class Projectile
{
    public float X, Y, Vx, Vy, Damage, Life, Radius;
    public bool FromPlayer, Crit;
    public int Kind;
}

public sealed class Particle
{
    public float X, Y, Vx, Vy, Life;
    public Color Color;
}

public sealed class FloatingText
{
    public float X, Y, Life;
    public string Text = "";
    public Color Color;
}
