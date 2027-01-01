using Afterlife.Burial;
using Afterlife.Ui;
using Meitou.Localisation;
using Meitou.Simulation;

namespace Afterlife.Tests;

/// <summary>
/// The book of the dead through a save, the grave marker's mark and shown name, and the RTW name bridge without RTW.
/// </summary>
public sealed class BookTests
{
    /// <summary>
    /// A book with two people.
    /// </summary>
    static BookOfTheDead Book()
    {
        var book = new BookOfTheDead();
        book.Add(77, "Hiro", "race-greenlander", true, 12.5, new Dictionary<int, float> { [2] = 61, [3] = 40 });
        book.Add(0, "Dust bandit", "race-scorchlander", false, 14, new Dictionary<int, float> { [7] = 88 });
        return book;
    }

    /// <summary>
    /// <paramref name="book"/>'s state hash.
    /// </summary>
    static ulong HashOf(BookOfTheDead book)
    {
        var hasher = new StateHasher();
        book.Hash(ref hasher);
        return hasher.Value;
    }

    [Fact]
    public void Each_burial_gets_the_next_number()
    {
        var book = Book();

        Assert.Equal([1, 2], book.People.Select(p => p.Number));
        Assert.Equal("Hiro", book.Find(1)!.Name);
        Assert.Equal(3, book.Add(1, "Kai", "", true, 20, new Dictionary<int, float>()).Number);
    }

    [Fact]
    public void The_book_comes_back_whole_from_a_save_and_numbers_go_on_from_there()
    {
        var book = Book();
        using var stream = new MemoryStream();
        book.Write(stream);
        stream.Position = 0;
        var loaded = new BookOfTheDead();
        loaded.Read(stream);

        Assert.Equal(HashOf(book), HashOf(loaded));
        var hiro = loaded.Find(1)!;
        Assert.Equal((77UL, "Hiro", "race-greenlander", true, 12.5), (hiro.Lasting, hiro.Name, hiro.Race, hiro.Player, hiro.Buried));
        Assert.Equal(61, hiro.Skills[2]);
        Assert.Equal(88, loaded.Find(2)!.Best([2, 7]));
        Assert.Equal(3, loaded.Add(0, "Next", "", false, 30, new Dictionary<int, float>()).Number);
    }

    [Fact]
    public void A_burial_changes_the_state_hash()
    {
        var book = Book();
        ulong before = HashOf(book);
        book.Add(5, "Ruka", "", true, 40, new Dictionary<int, float>());

        Assert.NotEqual(before, HashOf(book));
    }

    [Fact]
    public void A_newer_save_format_leaves_the_book_empty()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true)) w.Write(99);
        stream.Position = 0;
        var book = Book();
        book.Read(stream);

        Assert.Empty(book.People);
    }

    [Theory]
    [InlineData("Hiro")]
    [InlineData("Beep | the second")]
    [InlineData("")]
    public void A_marker_mark_keeps_the_number_and_the_name(string name) =>
        Assert.Equal((4, name), MarkerTag.Read(MarkerTag.Make(4, name)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Hiro")]
    [InlineData("|Hiro")]
    [InlineData("x|Hiro")]
    [InlineData("-1|Hiro")]
    public void Other_marks_are_no_marker(string? tag) => Assert.Null(MarkerTag.Read(tag));

    [Fact]
    public void A_marker_is_shown_with_the_name_of_the_dead()
    {
        string tags = Meitou.Content.ItemTags.With("", AfterlifeMod.Id, MarkerTag.Make(3, "Hiro"));
        var shown = new ShownTextContext(ShownTextKind.Record, Records.Ids.GraveMarker, "Grave marker", "", ShownText.RecordName) { Tags = tags };

        Assert.Equal("Grave marker of Hiro", MarkerNames.Name(shown));
        Assert.Null(MarkerNames.Name(shown with { Key = "other-record" }));
        Assert.Null(MarkerNames.Name(shown with { Tags = "" }));
        Assert.Null(MarkerNames.Name(shown with { Field = "description" }));
    }

    [Fact]
    public void RTW_gets_the_person_by_lasting_id_with_the_name()
    {
        using var json = System.Text.Json.JsonDocument.Parse(RtwLineage.Json(123, "Hiro \"the Quiet\""));
        var person = Assert.Single(json.RootElement.GetProperty("people").EnumerateArray());

        Assert.Equal("L:123", person.GetProperty("id").GetString());
        Assert.Equal("Hiro \"the Quiet\"", person.GetProperty("name").GetString());
    }

    [Fact]
    public void Without_RTW_or_a_lasting_id_nothing_is_registered()
    {
        Assert.Null(RtwLineage.Keep(null!, 0, "Hiro"));
        Assert.Null(RtwLineage.Keep(null!, 5, "Hiro"));
    }
}
