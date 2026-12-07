using Xunit;

public sealed class AnnouncementTests
{
    private static readonly Uri Source = new("https://ebelge.gib.gov.tr/duyurular.html");

    [Fact]
    public void ReadsDatedAnnouncementsAndResolvesRelativeLinks()
    {
        var result = AnnouncementParser.Parse("""
            <main>
            <h3><a href="#">21.08.2026</a></h3><p>Yeni &amp; güncel <a href="/dosya.pdf">belge</a></p>
            <h3>20.08.2026</h3><p>Önceki duyuru</p>
            </main><footer>Alt bilgi</footer>
            """, Source);

        Assert.Equal(2, result.Count);
        Assert.Equal(new DateOnly(2026, 8, 21), result[0].Date);
        Assert.Equal("Yeni & güncel belge", result[0].Title);
        Assert.Equal(new Uri(Source, "/dosya.pdf"), result[0].Link);
        Assert.Equal("Önceki duyuru", result[1].Title);
    }

    [Fact]
    public void SelectsOnlyNewAnnouncementsAndRemovesDuplicates()
    {
        var earlier = new Announcement("old", "Önceki", new DateOnly(2026, 8, 20), Source);
        var recent = new Announcement("new", "Yeni", new DateOnly(2026, 8, 21), Source);
        var result = AnnouncementMonitor.FindNew([earlier, recent, recent], ["old"]);

        Assert.Equal(recent, Assert.Single(result));
    }

    [Fact]
    public void ReportsUnrecognizedHtml()
    {
        Assert.Throws<InvalidDataException>(() => AnnouncementParser.Parse("<p>Bakım</p>", Source));
    }
}
