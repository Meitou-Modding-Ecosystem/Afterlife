using Afterlife.Burial;
using Afterlife.Records;
using Afterlife.Ui;
using GutenStructure.Localisation;
using GutenStructure.WhatsNew;
using Meitou.Modding;
using Meitou.Simulation;

namespace Afterlife;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json (docs/afterlife.md): makes the records in the data phase, then registers the Undertaker job,
/// the system that runs it and keeps the book of the dead, the grave markers' names and a debug row.
/// </summary>
public sealed class AfterlifeMod : IMod, IModDataPhase
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "afterlife";

    /// <summary>
    /// The system of the latest world, for the debug row.
    /// </summary>
    AfterlifeSystem? _latest;

    /// <summary>
    /// Adds the sarcophagus, the storages, the grave marker and the tombstones.
    /// </summary>
    public void EditData(ModDataContext context) => AfterlifeRecords.Apply(context);

    /// <summary>
    /// Fills the lockers' item lists once every mod has made its items.
    /// </summary>
    public void EditLateData(ModDataContext context) => AfterlifeRecords.ApplyLate(context);

    /// <summary>
    /// Registers everything the mod runs.
    /// </summary>
    public void Initialize(ModContext context)
    {
        ModText.Register(context);
        WhatsNewWindow.Add(context, context.AddSettings(new AfterlifeSettings()));
        context.AddJobType(UndertakerJob.Type, ModText.Get(UndertakerJob.Name));
        if (context.Data.Find(Ids.Sarcophagus) is not null) context.AddJobOffer(UndertakerJob.Offer());

        context.AddSystem("afterlife", build => _latest = new AfterlifeSystem(() => build.Data.Items), SystemAnchor.End);
        context.AddUi(new MarkerNames());
        context.AddDebugCommand("Afterlife: burials", _ => Summary(_latest));
    }

    /// <summary>
    /// The debug row's answer: the undertakers at work and the number of the buried.
    /// </summary>
    static string Summary(AfterlifeSystem? system)
    {
        if (system is null) return "no world yet";

        int working = system.Undertakers.Work.Count;
        return $"{system.Book.People.Count} buried, {working} undertakers with a body";
    }
}
