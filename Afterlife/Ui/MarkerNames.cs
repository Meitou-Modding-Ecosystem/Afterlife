using Afterlife.Burial;
using Afterlife.Records;
using GutenStructure.Localisation;
using Meitou.Game.Ui;
using Meitou.Localisation;

namespace Afterlife.Ui;

/// <summary>
/// Names each grave marker for the person it stands for ("Grave marker of Hiro"), from the marker's own mark (<see cref="MarkerTag"/>). Display
/// only.
/// </summary>
public sealed class MarkerNames : IUiExtension
{
    /// <summary>
    /// The shown name of a marker.
    /// </summary>
    public static readonly string Format = ModText.Mark("Grave marker of {1}");

    public string Id => AfterlifeMod.Id + ".marker-names";

    public void Register(UiRegistration registration) => registration.AddText(Name);

    /// <summary>
    /// A marker's name with the person's; null (keep the text) for any other text.
    /// </summary>
    public static string? Name(ShownTextContext text)
    {
        if (text.Kind != ShownTextKind.Record || text.Key != Ids.GraveMarker || text.Field != ShownText.RecordName) return null;

        return MarkerTag.Read(text.TagOf(AfterlifeMod.Id)) is { } marker ? ModText.Format(Format, marker.Name) : null;
    }
}
