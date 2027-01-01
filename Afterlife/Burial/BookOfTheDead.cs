using System.Text;
using Meitou.Simulation;

namespace Afterlife.Burial;

/// <summary>
/// One of the buried: the book's own <paramref name="Number"/> (the grave marker names it), the character's lasting id (0 none), name, race
/// record, whether it was the player's, the game hour of its burial, and its skills by stat number (<c>StatsEnumerated</c>), kept for the ghosts
/// that may come back to help.
/// </summary>
public sealed record BuriedPerson(int Number, ulong Lasting, string Name, string Race, bool Player, double Buried, IReadOnlyDictionary<int, float> Skills)
{
    /// <summary>
    /// The highest of the skills numbered <paramref name="stats"/>; 0 for none.
    /// </summary>
    public float Best(IEnumerable<int> stats) => stats.Select(s => Skills.GetValueOrDefault(s)).DefaultIfEmpty(0).Max();
}

/// <summary>
/// Everyone the undertakers have buried (docs/afterlife.md "Book of the dead"): saved with the world and hashed, so a grave marker keeps who it was
/// for and a later feature can call on the skilled among them.
/// </summary>
public sealed class BookOfTheDead
{
    /// <summary>
    /// The save format's version.
    /// </summary>
    const int Version = 1;

    /// <summary>
    /// The buried, by number.
    /// </summary>
    readonly SortedDictionary<int, BuriedPerson> _people = [];

    /// <summary>
    /// The number the next burial gets.
    /// </summary>
    int _next = 1;

    /// <summary>
    /// The buried, by number.
    /// </summary>
    public IReadOnlyCollection<BuriedPerson> People => _people.Values;

    /// <summary>
    /// The buried person numbered <paramref name="number"/>; null for none.
    /// </summary>
    public BuriedPerson? Find(int number) => _people.GetValueOrDefault(number);

    /// <summary>
    /// Writes a new person into the book under the next number and returns it.
    /// </summary>
    public BuriedPerson Add(ulong lasting, string name, string race, bool player, double buried, IReadOnlyDictionary<int, float> skills)
    {
        var person = new BuriedPerson(_next++, lasting, name, race, player, buried, new SortedDictionary<int, float>(skills.ToDictionary()));
        _people[person.Number] = person;
        return person;
    }

    /// <summary>
    /// Adds the book to the world's state hash.
    /// </summary>
    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_next);
        hasher.Add(_people.Count);
        foreach (var p in _people.Values)
        {
            hasher.Add(p.Number);
            hasher.Add(p.Lasting);
            hasher.Add(Rng.StableHash(p.Name));
            hasher.Add(Rng.StableHash(p.Race));
            hasher.Add(p.Player);
            hasher.Add(p.Buried);
            foreach (var (stat, value) in p.Skills)
            {
                hasher.Add(stat);
                hasher.Add(value);
            }
        }
    }

    /// <summary>
    /// Writes the book.
    /// </summary>
    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        w.Write(Version);
        w.Write(_next);
        w.Write(_people.Count);
        foreach (var p in _people.Values) Write(w, p);
    }

    /// <summary>
    /// Reads a book written by <see cref="Write"/>; a newer format than this one leaves the book empty.
    /// </summary>
    public void Read(Stream stream)
    {
        _people.Clear();
        _next = 1;
        using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        if (r.ReadInt32() > Version) return;

        _next = r.ReadInt32();
        int count = r.ReadInt32();
        for (int k = 0; k < count; k++)
        {
            var person = Read(r);
            _people[person.Number] = person;
        }
    }

    /// <summary>
    /// Writes one person.
    /// </summary>
    static void Write(BinaryWriter w, BuriedPerson p)
    {
        w.Write(p.Number);
        w.Write(p.Lasting);
        w.Write(p.Name);
        w.Write(p.Race);
        w.Write(p.Player);
        w.Write(p.Buried);
        w.Write(p.Skills.Count);
        foreach (var (stat, value) in p.Skills)
        {
            w.Write(stat);
            w.Write(value);
        }
    }

    /// <summary>
    /// Reads one person.
    /// </summary>
    static BuriedPerson Read(BinaryReader r)
    {
        int number = r.ReadInt32();
        ulong lasting = r.ReadUInt64();
        string name = r.ReadString(), race = r.ReadString();
        bool player = r.ReadBoolean();
        double buried = r.ReadDouble();
        var skills = new SortedDictionary<int, float>();
        int count = r.ReadInt32();
        for (int k = 0; k < count; k++) skills[r.ReadInt32()] = r.ReadSingle();
        return new BuriedPerson(number, lasting, name, race, player, buried, skills);
    }
}
