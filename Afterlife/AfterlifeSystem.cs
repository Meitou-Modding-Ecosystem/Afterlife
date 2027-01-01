using Afterlife.Burial;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Items;

namespace Afterlife;

/// <summary>
/// The mod's system (docs/afterlife.md): runs the Undertaker job and keeps the book of the dead, which it saves and hashes.
/// </summary>
public sealed class AfterlifeSystem : ITickSystem, IChooserOwner, IModSaveData, IStateHashed
{
    /// <summary>
    /// Everyone buried.
    /// </summary>
    public BookOfTheDead Book { get; } = new();

    /// <summary>
    /// The Undertaker job.
    /// </summary>
    public UndertakerJob Undertakers { get; }

    /// <summary>
    /// A system whose burials make grave markers with <paramref name="items"/> (null: the running world's data is not there yet).
    /// </summary>
    public AfterlifeSystem(Func<ItemFactory?> items) => Undertakers = new UndertakerJob(items, Book);

    public void Register(ChooserRegistry chooser) => chooser.Jobs(UndertakerJob.Type, new JobSource(Undertakers));

    public void SlowWorld(World world) => Undertakers.Step(world);

    public void Hash(ref StateHasher hasher) => Book.Hash(ref hasher);

    public void Write(Stream stream) => Book.Write(stream);

    public void Read(Stream stream) => Book.Read(stream);

    /// <summary>
    /// The job as the chooser asks it.
    /// </summary>
    sealed class JobSource(UndertakerJob job) : IJobSource
    {
        public DecisionCheck CanRun(World world, int slot, int k) => job.CanRun(world, slot, k);

        public void Start(World world, int slot, int k) => job.Start(world, slot, k);

        public void Stop(World world, int slot, int k) => job.Stop(world, slot, k);
    }
}
