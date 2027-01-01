namespace Afterlife.Burial;

/// <summary>
/// The mark a grave marker carries (the item's own mark for the mod, <c>ItemInstance.SetTag</c>): the book's number and the name of the person it
/// stands for, as <c>number|name</c>. Two markers for different people never stack.
/// </summary>
public static class MarkerTag
{
    /// <summary>
    /// The mark for person <paramref name="number"/> called <paramref name="name"/>.
    /// </summary>
    public static string Make(int number, string name) => $"{number}|{name}";

    /// <summary>
    /// The number and name in <paramref name="tag"/>; null when it is no marker's mark.
    /// </summary>
    public static (int Number, string Name)? Read(string? tag)
    {
        if (string.IsNullOrEmpty(tag)) return null;

        int bar = tag.IndexOf('|');
        if (bar <= 0 || !int.TryParse(tag.AsSpan(0, bar), System.Globalization.NumberStyles.None, null, out int number)) return null;

        return (number, tag[(bar + 1)..]);
    }
}
