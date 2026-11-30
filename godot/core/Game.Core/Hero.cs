using System;

namespace GameCore;

/// <summary>
/// The hero and the fight in progress. <see cref="Tick"/> is the only thing that moves time: online play calls it once
/// per <see cref="TickMs"/> of real time, offline catch-up calls it many times in a row. Nothing here reads a clock,
/// touches files or knows about Godot, so the same state and the same number of ticks always give the same result.
/// </summary>
public sealed class Hero
{
    /// <summary>Real time per tick in milliseconds.</summary>
    public const int TickMs = 600;
    public const int BaseHp = 20;
    public const int HpPerVitality = 2;
    /// <summary>Ticks between natural regen of 1 hp while fighting / while resting.</summary>
    public const int RegenFighting = 10, RegenResting = 3;
    /// <summary>Ticks before the next foe appears / before a knocked-down hero is back up.</summary>
    public const int RespawnTicks = 3, RecoverTicks = 8;

    public SkillSet Skills { get; } = new();
    public Equipment Gear { get; } = new();
    public Rng Rng { get; }

    public long TickCount { get; internal set; }
    public Style Style { get; set; } = Style.Attack;
    public bool Fighting { get; set; } = true;

    public int Hp { get; internal set; }
    public string FoeId { get; private set; } = Foes.All[0].Id;
    public int FoeHp { get; internal set; }
    /// <summary>Ticks until the hero / foe swings again (0 = this tick).</summary>
    public int HeroWait { get; internal set; }
    public int FoeWait { get; internal set; }
    /// <summary>Ticks until the next foe appears (0 = a foe is present).</summary>
    public int RespawnWait { get; internal set; }
    /// <summary>Ticks until the hero is back up (0 = standing).</summary>
    public int DownWait { get; internal set; }

    public long Kills { get; internal set; }
    public long Deaths { get; internal set; }
    public long Gold { get; internal set; }

    /// <summary>
    /// What the kingdom gives (an input, like the style): the board publishes a new snapshot with
    /// <see cref="SetKingdom"/> and the tick reads it. It is saved with the hero so offline catch-up uses the kingdom
    /// as it was when the player left.
    /// </summary>
    public KingdomModifierSnapshot Kingdom { get; private set; } = KingdomModifierSnapshot.None;

    /// <summary>Ticks until the expedition comes back (0 = none out).</summary>
    public int ExpeditionWait { get; internal set; }
    /// <summary>Length of the expedition that is out (for a progress bar); 0 when none is out.</summary>
    public int ExpeditionLength { get; internal set; }
    public long Expeditions { get; internal set; }

    public Hero(ulong seed)
    {
        Rng = new Rng(seed);
        Gear.Equip(Items.Find("hood")!);
        Gear.Equip(Items.Find("tunic")!);
        Hp = MaxHp;
        ResetFoe();
    }

    public FoeDef Foe => Foes.Find(FoeId) ?? Foes.All[0];
    public int MaxHp => BaseHp + HpPerVitality * Skills.Level(SkillId.Vitality) + Kingdom.MaxHpBonus;
    public bool ExpeditionOut => ExpeditionWait > 0;

    /// <summary>Combat bonuses = gear + kingdom.</summary>
    public int AttackBonus => Gear.Attack + Kingdom.AttackBonus;
    public int StrengthBonus => Gear.Strength + Kingdom.StrengthBonus;
    public int DefenceBonus => Gear.Defence + Kingdom.DefenceBonus;

    /// <summary>How much time away offline catch-up counts: the prototype hour plus the kingdom's bonus.</summary>
    public long OfflineCapMs => Offline.DefaultCapMs + Kingdom.OfflineCapBonusMs;

    /// <summary>
    /// Takes a new kingdom snapshot. Only the inputs change; hit points are trimmed if the maximum fell. Null means
    /// <see cref="KingdomModifierSnapshot.None"/>.
    /// </summary>
    public void SetKingdom(KingdomModifierSnapshot? kingdom)
    {
        Kingdom = kingdom ?? KingdomModifierSnapshot.None;
        if (Hp > MaxHp) Hp = MaxHp;
    }

    /// <summary>
    /// Sends an expedition out. False (and nothing changes) when one is already out or the kingdom has no working
    /// Gate or Barracks. It comes back after <see cref="Expedition.Ticks"/> ticks.
    /// </summary>
    public bool StartExpedition(Action<CombatEvent>? sink = null)
    {
        if (ExpeditionOut || !Kingdom.ExpeditionsOpen) return false;
        ExpeditionLength = ExpeditionWait = Expedition.Ticks(Kingdom);
        sink?.Invoke(new CombatEvent(TickCount, CombatEventKind.ExpeditionOut, ExpeditionWait));
        return true;
    }
    public bool Down => DownWait > 0;
    public bool FoePresent => RespawnWait == 0;

    public static SkillId SkillFor(Style s) => s switch
    {
        Style.Strength => SkillId.Strength,
        Style.Defence => SkillId.Defence,
        _ => SkillId.Attack,
    };

    public int EffectiveAttack => Skills.Level(SkillId.Attack) + 8 + (Style == Style.Attack ? CombatRules.StyleBoost : 0);
    public int EffectiveStrength => Skills.Level(SkillId.Strength) + 8 + (Style == Style.Strength ? CombatRules.StyleBoost : 0);
    public int EffectiveDefence => Skills.Level(SkillId.Defence) + 8 + (Style == Style.Defence ? CombatRules.StyleBoost : 0);
    public int MaxHit => CombatRules.MaxHit(EffectiveStrength, StrengthBonus);

    /// <summary>Chance (per-mille) that the hero's swing lands on the current foe.</summary>
    public int HitChance => CombatRules.HitChancePermille(
        CombatRules.Roll(EffectiveAttack, AttackBonus), CombatRules.Roll(Foe.Defence + 8, 0));

    /// <summary>Chance (per-mille) that the current foe's swing lands on the hero.</summary>
    public int FoeHitChance => CombatRules.HitChancePermille(
        CombatRules.Roll(Foe.Attack + 8, 0), CombatRules.Roll(EffectiveDefence, DefenceBonus));

    /// <summary>Picks a different foe; the current fight is dropped and the new foe arrives after a short wait.</summary>
    public void SetFoe(string id)
    {
        if (Foes.Find(id) == null || id == FoeId) return;
        FoeId = id;
        ResetFoe();
        RespawnWait = RespawnTicks;
    }

    private void ResetFoe()
    {
        FoeHp = Foe.Hp;
        HeroWait = 1;
        FoeWait = Foe.Speed;
    }

    /// <summary>Advances one tick. Every event that happens is passed to <paramref name="sink"/> (may be null).</summary>
    public void Tick(Action<CombatEvent>? sink)
    {
        TickCount++;
        long t = TickCount;

        // The expedition travels on its own clock, whatever the hero is doing.
        if (ExpeditionWait > 0 && --ExpeditionWait == 0) ReturnExpedition(t, sink);

        if (DownWait > 0)
        {
            if (--DownWait == 0)
            {
                Hp = MaxHp;
                sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroUp));
            }
            return;
        }

        int regenEvery = Fighting ? RegenFighting : RegenResting;
        if (t % regenEvery == 0 && Hp < MaxHp) Hp++;
        if (!Fighting) return;

        if (RespawnWait > 0)
        {
            if (--RespawnWait == 0)
            {
                ResetFoe();
                sink?.Invoke(new CombatEvent(t, CombatEventKind.FoeAppears, FoeId: FoeId));
            }
            return;
        }

        var foe = Foe;

        // Hero swings first on a shared tick.
        if (--HeroWait <= 0)
        {
            HeroWait = Gear.Speed;
            if (Rng.Chance(HitChance))
            {
                int dmg = Math.Min(Rng.Range(1, MaxHit), FoeHp);
                FoeHp -= dmg;
                sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroHit, dmg, FoeId: foe.Id));
                GainXp(SkillFor(Style), dmg * CombatRules.StyleXpPerDamage, t, sink);
                GainXp(SkillId.Vitality, dmg * CombatRules.VitalityXpPerDamage, t, sink);
            }
            else sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroMiss, FoeId: foe.Id));

            if (FoeHp <= 0)
            {
                Slay(foe, t, sink);
                return;
            }
        }

        if (--FoeWait <= 0)
        {
            FoeWait = foe.Speed;
            if (Rng.Chance(FoeHitChance))
            {
                int dmg = Math.Min(Rng.Range(1, foe.MaxHit), Hp);
                Hp -= dmg;
                sink?.Invoke(new CombatEvent(t, CombatEventKind.FoeHit, dmg, FoeId: foe.Id));
                if (Hp <= 0)
                {
                    Deaths++;
                    DownWait = RecoverTicks;
                    ResetFoe();
                    sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroDown, FoeId: foe.Id));
                }
            }
            else sink?.Invoke(new CombatEvent(t, CombatEventKind.FoeMiss, FoeId: foe.Id));
        }
    }

    /// <summary>Runs <paramref name="ticks"/> ticks in a row (the same as calling <see cref="Tick"/> that many times).</summary>
    public void Run(long ticks, Action<CombatEvent>? sink)
    {
        for (long i = 0; i < ticks; i++) Tick(sink);
    }

    private void GainXp(SkillId skill, long xp, long t, Action<CombatEvent>? sink)
    {
        int newLevel = Skills.Add(skill, Kingdom.ScaleXp(xp));
        if (newLevel > 0) sink?.Invoke(new CombatEvent(t, CombatEventKind.LevelUp, newLevel, skill));
    }

    private void Slay(FoeDef foe, long t, Action<CombatEvent>? sink)
    {
        Kills++;
        sink?.Invoke(new CombatEvent(t, CombatEventKind.FoeSlain, FoeId: foe.Id));
        int gold = Rng.Range(foe.GoldMin, foe.GoldMax);
        if (gold > 0)
        {
            Gold += gold;
            sink?.Invoke(new CombatEvent(t, CombatEventKind.Gold, gold, FoeId: foe.Id));
        }
        foreach (var drop in foe.Drops)
        {
            if (Rng.Chance(drop.Permille)) Loot(drop.ItemId, foe.Id, t, sink);
        }
        RespawnWait = RespawnTicks;
    }

    private void Loot(string itemId, string? foeId, long t, Action<CombatEvent>? sink)
    {
        var item = Items.Find(itemId);
        if (item == null) return;
        sink?.Invoke(new CombatEvent(t, CombatEventKind.Loot, ItemId: item.Id, FoeId: foeId));
        if (Gear.IsUpgrade(item))
        {
            Gear.Equip(item);
            sink?.Invoke(new CombatEvent(t, CombatEventKind.Equipped, ItemId: item.Id));
        }
    }

    /// <summary>The expedition is back: xp (with the kingdom's bonus), gold and maybe one drop from the current foe.</summary>
    private void ReturnExpedition(long t, Action<CombatEvent>? sink)
    {
        Expeditions++;
        ExpeditionLength = 0;
        int total = Skills.TotalLevel();
        int gold = Rng.Range(Expedition.GoldMin, Expedition.GoldMax) + total;
        Gold += gold;
        sink?.Invoke(new CombatEvent(t, CombatEventKind.ExpeditionBack, gold));
        long xp = Expedition.XpBase + (long)Expedition.XpPerTotalLevel * total;
        GainXp(SkillFor(Style), xp, t, sink);
        GainXp(SkillId.Vitality, xp / 2, t, sink);
        var drops = Foe.Drops;
        if (drops.Length > 0 && Rng.Chance(Expedition.DropPermille))
            Loot(drops[Rng.Next(drops.Length)].ItemId, null, t, sink);
    }

    // ---------------------------------------------------------------- restore (used by HeroSave)

    internal void Restore(string foeId) => FoeId = Foes.Find(foeId)?.Id ?? Foes.All[0].Id;

    internal void RestoreKingdom(KingdomModifierSnapshot k) => Kingdom = k;
}
