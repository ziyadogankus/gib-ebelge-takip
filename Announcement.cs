using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

public record Announcement(string Id, string Title, DateOnly Date, Uri Link);

public static class AnnouncementParser
{
    public static IReadOnlyList<Announcement> Parse(string html, Uri source)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);
        var nodes = document.DocumentNode.Descendants().ToList();
        var dates = new List<(int Index, DateOnly Date)>();
        for (var index = 0; index < nodes.Count; index++)
        {
            if (nodes[index] is not HtmlTextNode text || Ignored(text))
                continue;
            if (DateOnly.TryParseExact(Clean(text.Text), "dd.MM.yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                dates.Add((index, date));
        }

        var announcements = new List<Announcement>();
        for (var i = 0; i < dates.Count; i++)
        {
            var (start, date) = dates[i];
            var end = i + 1 < dates.Count ? dates[i + 1].Index : nodes.Count;
            var content = nodes.Skip(start + 1).Take(end - start - 1)
                .TakeWhile(node => node.Name != "footer" && !node.Ancestors("footer").Any())
                .ToList();
            var title = string.Join(" ", content.OfType<HtmlTextNode>()
                .Where(text => !Ignored(text))
                .Select(text => Clean(text.Text))
                .Where(text => text.Length > 0));
            if (title.Length == 0)
                continue;
            var link = content.Where(node => node.Name == "a")
                .Select(node => node.GetAttributeValue("href", "").Trim())
                .Select(href => ResolveLink(source, href))
                .OfType<Uri>().FirstOrDefault() ?? source;
            var key = $"{date:yyyy-MM-dd}|{title}|{link.AbsoluteUri}";
            var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
            announcements.Add(new Announcement(id, title, date, link));
        }

        if (announcements.Count == 0)
            throw new InvalidDataException("Duyuru bulunamadı. Kaynak sayfanın HTML yapısını kontrol edin.");
        return announcements.DistinctBy(item => item.Id).ToArray();
    }

    private static bool Ignored(HtmlNode node) =>
        node.Ancestors().Any(parent => parent.Name is "nav" or "header" or "footer" or "script" or "style");

    private static string Clean(string text) =>
        Regex.Replace(HtmlEntity.DeEntitize(text), @"\s+", " ").Trim();

    private static Uri? ResolveLink(Uri source, string href) =>
        href.Length > 0 && !href.StartsWith('#') && Uri.TryCreate(source, href, out var link)
            && link.Scheme is ("http" or "https") ? link : null;
}
