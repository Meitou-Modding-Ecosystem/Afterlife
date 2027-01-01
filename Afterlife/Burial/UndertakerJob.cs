using System.Numerics;
using Afterlife.Records;
using GutenStructure.Localisation;
using Meitou.Data.Gameplay.Ai;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Carrying;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Items;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Production;

namespace Afterlife.Burial;

/// <summary>
/// Where an undertaker is with a body: lifting it, carrying it to the sarcophagus, or preparing it there.
/// </summary>
public enum UndertakerPhase
{
    /// <summary>
    /// Walking to the body and lifting it.
    /// </summary>
    Lift,

    /// <summary>
    /// Carrying it to the sarcophagus.
    /// </summary>
    Carry,

    /// <summary>
    /// Preparing it at the sarcophagus.
    /// </summary>
    Prepare,
}

/// <summary>
/// One undertaker's work: the body, the sarcophagus, the job's place in its list, the phase, the game hour the phase began and, while it prepares,
/// the game hour it is done.
/// </summary>
public sealed record UndertakerWork(CharacterId Body, string Site, int Job, UndertakerPhase Phase, double Since, double Until = double.NaN);

/// <summary>
/// The Undertaker job (docs/afterlife.md "Undertaker"): given at a sarcophagus, the worker lifts the nearest dead body in the sarcophagus's outpost,
/// carries it to the sarcophagus, lays it down and prepares it for as long as its Labouring says (<see cref="Processing"/>), then buries it
/// (<see cref="Burying"/>). The work is not saved: after a load the body lies where it was and is taken up again.
/// </summary>
public sealed class UndertakerJob(Func<ItemFactory?> items, BookOfTheDead book)
{
    #region State

    /// <summary>
    /// The job's task type.
    /// </summary>
    public static readonly TaskType Type = (TaskType)Ids.UndertakerJob;

    /// <summary>
    /// The job's name in the jobs panel.
    /// </summary>
    public static readonly string Name = ModText.Mark("Undertaker");

    /// <summary>
    /// How near the sarcophagus a body is laid down and prepared, in world units.
    /// </summary>
    public const float AtSarcophagus = 30;

    /// <summary>
    /// How far the search for bodies reaches from a sarcophagus in no outpost, in world units (125 m, the smallest outpost's radius).
    /// </summary>
    public const float NoTownReach = 1250;

    /// <summary>
    /// Game hours a lift may take before the body is left alone.
    /// </summary>
    const double LiftHours = 2;

    /// <summary>
    /// Game hours a carry may take before the work is dropped.
    /// </summary>
    const double CarryHours = 6;

    /// <summary>
    /// Game hours a body that could not be lifted is left alone.
    /// </summary>
    const double SkipHours = 1;

    /// <summary>
    /// Each undertaker's work.
    /// </summary>
    readonly Dictionary<CharacterId, UndertakerWork> _work = [];

    /// <summary>
    /// Bodies left alone until the game hour given.
    /// </summary>
    readonly Dictionary<CharacterId, double> _skip = [];

    /// <summary>
    /// Each undertaker's work, for the debug row.
    /// </summary>
    public IReadOnlyDictionary<CharacterId, UndertakerWork> Work => _work;

    /// <summary>
    /// The job's offer on the sarcophagus's right-click menu.
    /// </summary>
    public static ModJobOffer Offer() => new(Type, [Ids.Sarcophagus], ModText.Format("Work as: {1}", ModText.Get(Name)), ModJobTakers.People);

    #endregion

    #region Chooser

    /// <summary>
    /// Runs while the undertaker has a body under way or one to fetch; <see cref="DecisionCheck.Runs"/> while its task is already the job's.
    /// </summary>
    public DecisionCheck CanRun(World world, int slot, int k)
    {
        if (Site(world, slot, k) is not { } site || !Free(world, slot)) return DecisionCheck.No("no sarcophagus");

        var id = world.Characters.IdOf(slot);
        if (_work.TryGetValue(id, out var work) && work.Job == k)
            return world.Characters.Cold(slot)!.Running is { Source: TaskSource.Job } run && run.Job == k ? DecisionCheck.Runs : DecisionCheck.Run;

        return FindBody(world, slot, site).IsNone ? DecisionCheck.No("no bodies to bury") : DecisionCheck.Run;
    }

    /// <summary>
    /// Starts or resumes the work: the lift, the walk to the sarcophagus or the preparation.
    /// </summary>
    public void Start(World world, int slot, int k)
    {
        if (Site(world, slot, k) is not { } site) return;

        var id = world.Characters.IdOf(slot);
        if (!_work.TryGetValue(id, out var work) || work.Job != k)
        {
            var body = FindBody(world, slot, site);
            if (body.IsNone) return;

            work = new UndertakerWork(body, site.Id, k, UndertakerPhase.Lift, world.GameHours);
            _work[id] = work;
        }

        if (Resume(world, slot, work, site) || work.Phase != UndertakerPhase.Lift) return;

        _skip[work.Body] = world.GameHours + SkipHours;
        _work.Remove(id);
    }

    /// <summary>
    /// Nothing left to do: the undertaker stands. A body it carries stays on its shoulder.
    /// </summary>
    public void Stop(World world, int slot, int k)
    {
        var id = world.Characters.IdOf(slot);
        if (!_work.TryGetValue(id, out var work) || work.Job != k) return;

        if (work.Phase == UndertakerPhase.Lift) _work.Remove(id);
        TaskStart.Stand(world.Characters, slot);
    }

    /// <summary>
    /// Whether the character may work: not down and under no order of the player's.
    /// </summary>
    static bool Free(World world, int slot) =>
        world.Characters.Cold(slot) is { Medical.Incapacitated: false } c && c.Running is not { Source: TaskSource.Order };

    /// <summary>
    /// The sarcophagus job <paramref name="k"/> of the character's list names, when it is an Undertaker job and the sarcophagus stands finished.
    /// </summary>
    static BuildSite? Site(World world, int slot, int k)
    {
        if (world.Characters.Cold(slot)?.Jobs is not { } jobs || (uint)k >= (uint)jobs.Count || jobs[k].Type != Type) return null;

        return jobs[k].Site is { } id && world.Buildings.Find(id) is { Complete: true, Destroyed: false } site ? site : null;
    }

    #endregion

    #region Finding

    /// <summary>
    /// The dead body nearest the undertaker within the sarcophagus's reach (<see cref="Reach"/>) that it may lift and nobody else is working on;
    /// <see cref="CharacterId.None"/> for none. Animals are left to the butchers.
    /// </summary>
    CharacterId FindBody(World world, int slot, BuildSite site)
    {
        var table = world.Characters;
        var carrier = table.Cold(slot)!;
        var at = table.Next[slot].Position;
        var centre = Flat(site.Position);
        float reach = Reach(world, site);
        var taken = _work.Values.Select(w => w.Body).ToHashSet();
        var best = CharacterId.None;
        float bestD = float.MaxValue;
        foreach (int s in CorpseCandidates.Gather(world).Bodies)
        {
            var id = table.IdOf(s);
            if (taken.Contains(id) || _skip.TryGetValue(id, out double until) && world.GameHours < until) continue;
            if (table.Cold(s) is not { Animal: null } body || !CarrySystem.CanBeLifted(world, body, carrier)) continue;
            if (Vector2.Distance(Flat(table.Next[s].Position), centre) > reach) continue;

            float d = Vector3.DistanceSquared(at, table.Next[s].Position);
            if (d < bestD) (best, bestD) = (id, d);
        }

        return best;
    }

    /// <summary>
    /// How far from the sarcophagus bodies are fetched: its outpost's radius, else <see cref="NoTownReach"/>.
    /// </summary>
    public static float Reach(World world, BuildSite site) => world.Buildings.FindTown(site.Town) is { } town ? town.Radius : NoTownReach;

    #endregion

    #region Steps

    /// <summary>
    /// The slow step: each undertaker's work moves on.
    /// </summary>
    public void Step(World world)
    {
        foreach (var (id, work) in _work.ToList())
            if (!Advance(world, id, work)) _work.Remove(id);

        foreach (var gone in _skip.Where(s => world.GameHours >= s.Value).Select(s => s.Key).ToList()) _skip.Remove(gone);
    }

    /// <summary>
    /// Moves one undertaker's work on; false when it is over.
    /// </summary>
    bool Advance(World world, CharacterId id, UndertakerWork work)
    {
        var table = world.Characters;
        if (!table.TryResolveNext(id, out int slot) || table.Cold(slot) is not { } c || !c.Jobs.Any(j => j.Type == Type && j.Site == work.Site)) return false;
        if (!table.TryResolveNext(work.Body, out int body) || table.Cold(body) is not { Medical.Dead: true }) return false;
        if (world.Buildings.Find(work.Site) is not { Complete: true, Destroyed: false } site) return false;

        return work.Phase switch
        {
            UndertakerPhase.Lift => Lifting(world, id, slot, c, work, site),
            UndertakerPhase.Carry => Carrying(world, id, slot, c, work, site),
            _ => Preparing(world, slot, body, work, site),
        };
    }

    /// <summary>
    /// Lifting: once the body is on its shoulder the undertaker walks to the sarcophagus; a lift that takes too long leaves the body alone.
    /// </summary>
    bool Lifting(World world, CharacterId id, int slot, CharacterCold c, UndertakerWork work, BuildSite site)
    {
        if (c.Carrying == work.Body)
        {
            var carry = work with { Phase = UndertakerPhase.Carry, Since = world.GameHours };
            _work[id] = carry;
            Resume(world, slot, carry, site);
            return true;
        }

        if (world.GameHours - work.Since <= LiftHours) return true;

        _skip[work.Body] = world.GameHours + SkipHours;
        return false;
    }

    /// <summary>
    /// Carrying: at the sarcophagus the body is laid down and the preparation begins; a body put down elsewhere is lifted again.
    /// </summary>
    bool Carrying(World world, CharacterId id, int slot, CharacterCold c, UndertakerWork work, BuildSite site)
    {
        if (c.Carrying != work.Body)
        {
            var lift = work with { Phase = UndertakerPhase.Lift, Since = world.GameHours };
            _work[id] = lift;
            return Resume(world, slot, lift, site);
        }

        if (Vector2.Distance(Flat(world.Characters.Next[slot].Position), Flat(site.Position)) > AtSarcophagus)
            return world.GameHours - work.Since <= CarryHours;

        world.SystemOf<CarrySystem>()?.LetGo(world, slot);
        float labouring = c.Stats?[StatsEnumerated.Labouring] ?? 0;
        var prepare = work with { Phase = UndertakerPhase.Prepare, Since = world.GameHours, Until = world.GameHours + Processing.GameHours(labouring) };
        _work[id] = prepare;
        Resume(world, slot, prepare, site);
        return true;
    }

    /// <summary>
    /// Preparing: done when its time is up and the undertaker is at the body; a body taken from the sarcophagus ends the work.
    /// </summary>
    bool Preparing(World world, int slot, int body, UndertakerWork work, BuildSite site)
    {
        var table = world.Characters;
        if (Vector2.Distance(Flat(table.Next[body].Position), Flat(site.Position)) > AtSarcophagus * 2) return false;
        if (world.GameHours < work.Until) return true;
        if (Vector2.Distance(Flat(table.Next[slot].Position), Flat(site.Position)) > AtSarcophagus * 2) return true;
        if (items() is not { } factory) return true;

        Burying.Bury(world, factory, book, body, site);
        TaskStart.Stand(table, slot);
        return false;
    }

    /// <summary>
    /// Gives the undertaker the task of its phase: the lift, the walk to the sarcophagus, or standing at it. False when the lift could not start.
    /// </summary>
    static bool Resume(World world, int slot, UndertakerWork work, BuildSite site)
    {
        switch (work.Phase)
        {
            case UndertakerPhase.Lift:
                return world.SystemOf<CarrySystem>()?.BeginPickUp(world, slot, work.Body, source: TaskSource.Job, job: work.Job, row: Type) == true;
            case UndertakerPhase.Carry:
                TaskStart.Start(world, slot, new TaskRequest(CharacterTask.GoTo, Type, TaskSource.Job) { Point = site.Position, Job = work.Job });
                return true;
            default:
                TaskStart.Start(world, slot, new TaskRequest(CharacterTask.Idle, Type, TaskSource.Job) { Job = work.Job });
                return true;
        }
    }

    /// <summary>
    /// A point on the ground plane.
    /// </summary>
    static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    #endregion
}
