using System;

namespace GameCore;

/// <summary>
/// The hero and the fight in progress. <see cref="Tick"/> is the only thing that moves the fight: each tick is pinned to
/// the wall clock (<see cref="ClockUnixMs"/> moves on by <see cref="TickMs"/>), online play runs every tick the shared
/// clock has passed (<see cref="CatchUp"/>) and offline catch-up runs many in a row. The long timers (the expedition
/// and the skill cooldowns) are absolute Unix-millisecond timestamps (<see cref="WallTimer"/>), so they end at the same
/// real-world moment whether the game is open, closed or capped offline. Nothing here reads a clock, touches files or
/// knows about Godot: the same start time and the same elapsed time always give the same result.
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
    /// <summary>The wall-clock time (Unix ms) the hero has been simulated up to. Each tick adds <see cref="TickMs"/>.</summary>
    public long ClockUnixMs { get; internal set; }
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

    /// <summary>The expedition out, as absolute real-world start and return times (<see cref="WallTimer.None"/> = none out).</summary>
    public WallTimer ExpeditionTrip { get; internal set; }
    /// <summary>Real time until the expedition comes back (0 = none out).</summary>
    public long ExpeditionLeftMs => ExpeditionTrip.LeftMs(ClockUnixMs);
    /// <summary>Ticks until the expedition comes back, rounded up (0 = none out).</summary>
    public int ExpeditionWait => (int)((ExpeditionLeftMs + TickMs - 1) / TickMs);
    /// <summary>Length of the expedition that is out in ticks (for a progress bar); 0 when none is out.</summary>
    public int ExpeditionLength => (int)(ExpeditionTrip.DurationMs / TickMs);
    public long Expeditions { get; internal set; }

    // ---- active layer (see ActiveSkills): inputs and timers, all advanced inside Tick

    /// <summary>The skill waiting to replace the next scripted action (<see cref="ActiveSkill.None"/> = follow the script).</summary>
    public ActiveSkill Queued { get; internal set; }
    /// <summary>Ticks of Guard left (0 = not guarding).</summary>
    public int GuardWait { get; internal set; }
    /// <summary>Skills used so far (a counter for summaries and saves).</summary>
    public long SkillsUsed { get; internal set; }
    /// <summary>When each skill is ready again (Unix ms; at or before <see cref="ClockUnixMs"/> = ready).</summary>
    private readonly long[] _readyAt = new long[ActiveSkills.All.Length];

    /// <summary>
    /// Whether offline catch-up may fight. On: the away time runs the same tick with the idle script (no skills, so
    /// knock-downs are likelier). Off: the hero rests for the away time (expeditions still travel). An input like
    /// <see cref="Style"/>; it never changes live play.
    /// </summary>
    public bool OfflineCombat { get; set; } = true;

    // ---- gear sets, sidegrades and the mastery pool (see Equipment.cs, Mastery.cs)

    /// <summary>The mastery pool, 0…<see cref="Mastery.Max"/>. Fills from combat, drains on knock-downs and Rally.</summary>
    public long MasteryPool { get; internal set; }
    /// <summary>Herbalist's Cloak: the hero stepped back to rest and will fight again at full HP.</summary>
    public bool SteppedBack { get; internal set; }

    /// <param name="seed">Rng seed (the same seed and start time give the same hero).</param>
    /// <param name="startUnixMs">The wall-clock time the hero starts at (the shared clock's now).</param>
    public Hero(ulong seed, long startUnixMs = 0)
    {
        Rng = new Rng(seed);
        ClockUnixMs = Math.Max(0, startUnixMs);
        Gear.Equip(Items.Find("hood")!);
        Gear.Equip(Items.Find("tunic")!);
        Hp = MaxHp;
        ResetFoe();
    }

    public FoeDef Foe => Foes.Find(FoeId) ?? Foes.All[0];
    public int MaxHp => BaseHp + HpPerVitality * Skills.Level(SkillId.Vitality) + Kingdom.MaxHpBonus;
    public bool ExpeditionOut => ExpeditionTrip.Active;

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
    /// Gate or Barracks. It comes back at a fixed real-world time: <see cref="ClockUnixMs"/> plus
    /// <see cref="Expedition.Ticks"/> × <see cref="TickMs"/>.
    /// </summary>
    public bool StartExpedition(Action<CombatEvent>? sink = null) => StartExpedition(ClockUnixMs, sink);

    /// <summary>Sends the expedition at the caller's sampled time after catching the hero up to that frame.</summary>
    public bool StartExpedition(long nowUnixMs, Action<CombatEvent>? sink = null)
    {
        if (ExpeditionOut || !Kingdom.ExpeditionsOpen) return false;
        int ticks = Expedition.Ticks(Kingdom);
        ExpeditionTrip = WallTimer.Start(Math.Clamp(nowUnixMs, ClockUnixMs, ClockUnixMs + TickMs - 1), (long)ticks * TickMs);
        sink?.Invoke(new CombatEvent(TickCount, CombatEventKind.ExpeditionOut, ticks));
        return true;
    }
    public bool Down => DownWait > 0;
    public bool Guarding => GuardWait > 0;

    /// <summary>Real time until <paramref name="skill"/> can be queued again (0 = ready).</summary>
    public long CooldownMs(ActiveSkill skill) => skill == ActiveSkill.None ? 0 : Math.Max(0, _readyAt[ActiveSkills.Slot(skill)] - ClockUnixMs);

    /// <summary>When <paramref name="skill"/> is ready again (Unix ms; 0 = never used).</summary>
    public long ReadyAtUnixMs(ActiveSkill skill) => skill == ActiveSkill.None ? 0 : _readyAt[ActiveSkills.Slot(skill)];

    /// <summary>Ticks until <paramref name="skill"/> can be queued again, rounded up (0 = ready).</summary>
    public int Cooldown(ActiveSkill skill) => (int)((CooldownMs(skill) + TickMs - 1) / TickMs);

    /// <summary>The name of what the hero does next: the queued skill, or the script's swing.</summary>
    public string NextAction => ActiveSkills.Find(Queued)?.Name ?? ActiveSkills.ScriptAction;

    /// <summary>A skill can be queued while fighting and standing, once its cooldown is over.</summary>
    public bool CanQueue(ActiveSkill skill) => skill != ActiveSkill.None && Fighting && !Down && !SteppedBack && Cooldown(skill) == 0;

    /// <summary>
    /// The cooldown a skill starts when used: its base, halved for Quick Strike with the Outrider set, the Pilgrim's
    /// shorter Second Wind, then the Drilled checkpoint's cut. Never below 1 tick.
    /// </summary>
    public int CooldownFor(ActiveSkill skill)
    {
        var def = ActiveSkills.Find(skill);
        if (def == null) return 0;
        int cd = def.Cooldown;
        if (skill == ActiveSkill.QuickStrike && Gear.Has(SetBonus.SwiftStrike)) cd /= 2;
        if (skill == ActiveSkill.SecondWind && Gear.Has(SetBonus.Pilgrimage)) cd = GearSets.PilgrimSecondWindCooldown;
        if (MasteryOn(MasteryCheckpoint.Drilled)) cd = cd * Mastery.DrilledCooldownPercent / 100;
        return Math.Max(1, cd);
    }

    /// <summary>Second Wind's heal for the current gear.</summary>
    public int SecondWindHeal => ActiveSkills.Heal(MaxHp, Gear.Has(SetBonus.Pilgrimage) ? GearSets.PilgrimHealPercent : ActiveSkills.SecondWindPercent);

    // ---- mastery

    /// <summary>True when the pool has reached the checkpoint (whatever the board says).</summary>
    public bool MasteryReached(MasteryCheckpoint c) => MasteryPool >= Mastery.Threshold(c);

    /// <summary>True when the checkpoint's bonus is on: the pool is at or above it and the board has its building.</summary>
    public bool MasteryOn(MasteryCheckpoint c) => MasteryReached(c) && Kingdom.Opens(Mastery.Def(c).Building);

    /// <summary>Rally is possible: enough pool, standing and fighting, and at least one skill cooling down.</summary>
    public bool CanRally => MasteryPool >= Mastery.RallyCost && Fighting && !Down && !SteppedBack && AnyCooldown;

    private bool AnyCooldown
    {
        get
        {
            foreach (long r in _readyAt) if (r > ClockUnixMs) return true;
            return false;
        }
    }

    /// <summary>
    /// Spends <see cref="Mastery.RallyCost"/> pool points to make every active skill ready now. A player input like
    /// <see cref="QueueSkill"/>; it may drop the pool below a checkpoint, which turns that bonus off. False (nothing
    /// changes) when <see cref="CanRally"/> is false.
    /// </summary>
    public bool Rally(Action<CombatEvent>? sink = null)
    {
        if (!CanRally) return false;
        for (int i = 0; i < _readyAt.Length; i++) _readyAt[i] = Math.Min(_readyAt[i], ClockUnixMs);
        sink?.Invoke(new CombatEvent(TickCount, CombatEventKind.Rally, Mastery.RallyCost));
        AddPool(-Mastery.RallyCost, TickCount, sink);
        return true;
    }

    /// <summary>Moves the pool (clamped to 0…Max) and reports every checkpoint it crosses, up or down.</summary>
    private void AddPool(long delta, long t, Action<CombatEvent>? sink)
    {
        long before = MasteryPool;
        MasteryPool = Math.Clamp(MasteryPool + delta, 0, Mastery.Max);
        if (sink == null || MasteryPool == before) return;
        foreach (var def in Mastery.All)
        {
            long at = Mastery.Threshold(def.Id);
            if (before < at && MasteryPool >= at) sink(new CombatEvent(t, CombatEventKind.CheckpointReached, def.Percent, Checkpoint: def.Id));
            else if (before >= at && MasteryPool < at) sink(new CombatEvent(t, CombatEventKind.CheckpointLost, def.Percent, Checkpoint: def.Id));
        }
    }

    // ---- gear choice

    /// <summary>
    /// Puts on an item from the stash (a player input, like the style). False when it is not owned or already worn.
    /// </summary>
    public bool Wear(string itemId)
    {
        if (Items.Find(itemId) is not { } item || !Gear.Owns(itemId) || Gear[item.Slot] == item) return false;
        Gear.Equip(item);
        return true;
    }

    /// <summary>The script's own choice when nothing is queued: Warden's guard when hurt, the Veteran's Quick Strike.</summary>
    private ActiveSkill ScriptChoice()
    {
        if (Gear.Has(SetBonus.ScriptGuard) && HeroWait <= 1 && !Guarding && Cooldown(ActiveSkill.Guard) == 0
            && Hp * 100 < MaxHp * GearSets.ScriptGuardBelowPercent)
            return ActiveSkill.Guard;
        if (MasteryOn(MasteryCheckpoint.Veteran) && Cooldown(ActiveSkill.QuickStrike) == 0) return ActiveSkill.QuickStrike;
        return ActiveSkill.None;
    }

    /// <summary>
    /// Queues <paramref name="skill"/> to replace the next scripted action (a newer press replaces an older one). It
    /// resolves on the next tick that has a foe present. False (nothing changes) when <see cref="CanQueue"/> is false.
    /// Pressing the queued skill again cancels it.
    /// </summary>
    public bool QueueSkill(ActiveSkill skill)
    {
        if (!CanQueue(skill)) return false;
        Queued = Queued == skill ? ActiveSkill.None : skill;
        return true;
    }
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
        ClockUnixMs += TickMs;
        long t = TickCount;

        // The expedition travels on the wall clock, whatever the hero is doing; cooldowns end at their ready time.
        if (ExpeditionTrip.Done(ClockUnixMs)) ReturnExpedition(t, sink);
        if (GuardWait > 0) GuardWait--;

        if (DownWait > 0)
        {
            Queued = ActiveSkill.None;
            if (--DownWait == 0)
            {
                Hp = MaxHp;
                sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroUp));
            }
            return;
        }

        int regenEvery = Fighting && !SteppedBack ? RegenFighting : RegenResting;
        if (t % regenEvery == 0 && Hp < MaxHp) Hp++;
        if (!Fighting)
        {
            Queued = ActiveSkill.None;
            SteppedBack = false;
            return;
        }
        if (SteppedBack)
        {
            Queued = ActiveSkill.None;
            if (Hp >= MaxHp || !Gear.Has(GearPerk.AutoRest))
            {
                SteppedBack = false;
                RespawnWait = RespawnTicks;
                sink?.Invoke(new CombatEvent(t, CombatEventKind.SteppedIn));
            }
            return;
        }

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

        // Hero acts first on a shared tick. A queued skill acts at once and replaces the script's next action; otherwise
        // the script swings when the weapon is ready. Either way the swing timer restarts.
        // With nothing queued the script may pick a skill itself (Warden set, Veteran checkpoint); without those it is the
        // plain swing, bit for bit.
        var action = Queued;
        bool auto = false;
        if (action == ActiveSkill.None)
        {
            action = ScriptChoice();
            auto = action != ActiveSkill.None;
        }
        if (action != ActiveSkill.None || --HeroWait <= 0)
        {
            HeroWait = Gear.Speed;
            Queued = ActiveSkill.None;
            if (action != ActiveSkill.None) UseSkill(action, auto, t, sink);
            bool swings = action is ActiveSkill.None or ActiveSkill.QuickStrike
                || (action == ActiveSkill.Guard && Gear.Has(GearPerk.GuardKeepsSwing));
            if (swings && Swing(foe, t, sink)) return;
        }

        if (--FoeWait <= 0)
        {
            FoeWait = foe.Speed;
            bool lands = Rng.Chance(FoeHitChance);
            if (lands && Guarding) sink?.Invoke(new CombatEvent(t, CombatEventKind.Blocked, FoeId: foe.Id));
            else if (lands)
            {
                int dmg = Math.Min(Rng.Range(1, foe.MaxHit), Hp);
                Hp -= dmg;
                sink?.Invoke(new CombatEvent(t, CombatEventKind.FoeHit, dmg, FoeId: foe.Id));
                if (Hp <= 0)
                {
                    Deaths++;
                    ResetFoe();
                    sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroDown, FoeId: foe.Id));
                    AddPool(-Mastery.DownLoss, t, sink);
                    DownWait = MasteryOn(MasteryCheckpoint.QuickRecovery) ? Mastery.QuickRecoverTicks : RecoverTicks;
                }
                else if (Gear.Has(GearPerk.AutoRest) && Hp * 100 < MaxHp * GearSets.AutoRestBelowPercent)
                {
                    SteppedBack = true;
                    Queued = ActiveSkill.None;
                    ResetFoe();
                    sink?.Invoke(new CombatEvent(t, CombatEventKind.SteppedBack, FoeId: foe.Id));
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

    /// <summary>
    /// Live play: runs every whole tick between <see cref="ClockUnixMs"/> and <paramref name="nowUnixMs"/> (the shared
    /// clock). A partial tick waits for the next call. Returns the ticks run (0 when the clock is behind the hero).
    /// </summary>
    public long CatchUp(long nowUnixMs, Action<CombatEvent>? sink)
    {
        long ticks = Math.Max(0, nowUnixMs - ClockUnixMs) / TickMs;
        Run(ticks, sink);
        // Settle an off-grid return before the next combat tick. Use that tick's event number in both paths.
        if (nowUnixMs >= ClockUnixMs && ExpeditionTrip.Done(nowUnixMs)) ReturnExpedition(TickCount + 1, sink);
        return ticks;
    }

    /// <summary>
    /// Moves the hero's clock forward by whole ticks without fighting (offline time past the cap). Absolute timers still
    /// count it: an expedition due in that time comes home, and cooldowns end. Nothing else changes.
    /// </summary>
    public void SkipTime(long ms, Action<CombatEvent>? sink)
    {
        long elapsed = Math.Max(0, ms);
        long until = ClockUnixMs + elapsed;
        long whole = elapsed / TickMs * TickMs;
        ClockUnixMs += whole;
        if (ExpeditionTrip.Done(until)) ReturnExpedition(TickCount + (whole == 0 ? 1 : 0), sink);
    }

    /// <summary>
    /// The wall clock went back (a save "from the future", the OS clock set back): moves the hero's clock and every
    /// absolute timer back together, so the time left on each is kept. No effect when the hero is not ahead of
    /// <paramref name="nowUnixMs"/>.
    /// </summary>
    public void Rebase(long nowUnixMs)
    {
        long shift = Math.Max(0, nowUnixMs) - ClockUnixMs;
        if (shift >= 0) return;
        ClockUnixMs += shift;
        ExpeditionTrip = ExpeditionTrip.Shift(shift);
        for (int i = 0; i < _readyAt.Length; i++)
            if (_readyAt[i] > 0) _readyAt[i] = Math.Max(0, _readyAt[i] + shift);
    }

    /// <summary>One swing at the foe. True when it slew the foe (the tick ends there).</summary>
    private bool Swing(FoeDef foe, long t, Action<CombatEvent>? sink)
    {
        if (Rng.Chance(HitChance))
        {
            int dmg = Math.Min(Rng.Range(1, MaxHit), FoeHp);
            FoeHp -= dmg;
            sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroHit, dmg, FoeId: foe.Id));
            GainStyleXp(dmg * CombatRules.StyleXpPerDamage, t, sink);
            GainXp(SkillId.Vitality, dmg * CombatRules.VitalityXpPerDamage, t, sink);
            AddPool(dmg * Mastery.PerDamage, t, sink);
        }
        else sink?.Invoke(new CombatEvent(t, CombatEventKind.HeroMiss, FoeId: foe.Id));

        if (FoeHp > 0) return false;
        Slay(foe, t, sink);
        return true;
    }

    /// <summary>A queued skill takes the action: it starts its cooldown and does its part (Quick Strike's swing follows).</summary>
    private void UseSkill(ActiveSkill skill, bool auto, long t, Action<CombatEvent>? sink)
    {
        _readyAt[ActiveSkills.Slot(skill)] = ClockUnixMs + (long)CooldownFor(skill) * TickMs;
        SkillsUsed++;
        int healed = 0;
        switch (skill)
        {
            case ActiveSkill.Guard: GuardWait = ActiveSkills.GuardTicks; break;
            case ActiveSkill.SecondWind:
                healed = Math.Min(SecondWindHeal, MaxHp - Hp);
                Hp += healed;
                break;
        }
        sink?.Invoke(new CombatEvent(t, CombatEventKind.SkillUsed, healed, FoeId: FoeId, Action: skill, Auto: auto));
        AddPool(Mastery.PerSkill, t, sink);
    }

    /// <summary>The style's xp, split evenly with Defence (Attack when training Defence) under the Quarterstaff.</summary>
    private void GainStyleXp(long xp, long t, Action<CombatEvent>? sink)
    {
        var skill = SkillFor(Style);
        if (!Gear.Has(GearPerk.SplitTraining))
        {
            GainXp(skill, xp, t, sink);
            return;
        }
        GainXp(skill, xp - xp / 2, t, sink);
        GainXp(skill == SkillId.Defence ? SkillId.Attack : SkillId.Defence, xp / 2, t, sink);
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
        AddPool(Mastery.PerKill, t, sink);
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
        Gear.Own(item);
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
        ExpeditionTrip = WallTimer.None;
        int total = Skills.TotalLevel();
        int gold = Rng.Range(Expedition.GoldMin, Expedition.GoldMax) + total;
        Gold += gold;
        sink?.Invoke(new CombatEvent(t, CombatEventKind.ExpeditionBack, gold));
        long xp = Expedition.XpBase + (long)Expedition.XpPerTotalLevel * total;
        GainStyleXp(xp, t, sink);
        GainXp(SkillId.Vitality, xp / 2, t, sink);
        var drops = Foe.Drops;
        if (drops.Length > 0 && Rng.Chance(Expedition.DropPermille))
            Loot(drops[Rng.Next(drops.Length)].ItemId, null, t, sink);
        if (Rng.Chance(Expedition.FindPermille))
        {
            // Finds favour pieces the hero does not own yet; with the whole list owned any piece can come back.
            var fresh = new System.Collections.Generic.List<string>();
            foreach (var id in Items.ExpeditionFinds) if (!Gear.Owns(id)) fresh.Add(id);
            var pool = fresh.Count > 0 ? fresh.ToArray() : Items.ExpeditionFinds;
            Loot(pool[Rng.Next(pool.Length)], null, t, sink);
        }
    }

    // ---------------------------------------------------------------- restore (used by HeroSave)

    internal void Restore(string foeId) => FoeId = Foes.Find(foeId)?.Id ?? Foes.All[0].Id;

    internal void RestoreKingdom(KingdomModifierSnapshot k) => Kingdom = k;

    internal void RestoreReadyAt(ActiveSkill skill, long readyAtUnixMs) => _readyAt[ActiveSkills.Slot(skill)] = Math.Max(0, readyAtUnixMs);
}
