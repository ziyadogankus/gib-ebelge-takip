using System.Text.Encodings.Web;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

public sealed class AnnouncementMonitor(HttpClient client, SeenStore store, IConfiguration config,
    ILogger<AnnouncementMonitor> logger)
{
    public static Announcement[] FindNew(IEnumerable<Announcement> current, HashSet<string> seen) =>
        current.Where(item => !seen.Contains(item.Id)).DistinctBy(item => item.Id).ToArray();

    public async Task CheckAsync(CancellationToken token)
    {
        var demo = config.GetValue("Monitor:Demo", true);
        var source = new Uri(config["Monitor:Url"] ?? "https://ebelge.gib.gov.tr/duyurular.html");
        var html = demo
            ? await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "samples",
                config.GetValue("Monitor:DemoNew", false) ? "updated.html" : "initial.html"), token)
            : await client.GetStringAsync(source, token);
        var current = AnnouncementParser.Parse(html, source);
        var seen = await store.LoadAsync(token);
        if (seen is null)
        {
            await store.SaveAsync(current.Select(item => item.Id).ToHashSet(), token);
            logger.LogInformation("İlk kontrol tamamlandı. {Count} duyuru kaydedildi.", current.Count);
            return;
        }

        var updates = FindNew(current, seen);
        if (updates.Length == 0)
        {
            logger.LogInformation("Yeni duyuru yok.");
            return;
        }

        if (demo)
        {
            foreach (var item in updates)
                logger.LogInformation("Örnek duyuru: {Date} {Title} {Link}", item.Date, item.Title, item.Link);
        }
        else
        {
            await SendAsync(updates, token);
        }

        seen.UnionWith(updates.Select(item => item.Id));
        await store.SaveAsync(seen, token);
        logger.LogInformation("{Count} yeni duyuru kaydedildi.", updates.Length);
    }

    private async Task SendAsync(Announcement[] updates, CancellationToken token)
    {
        string Setting(string key) => !string.IsNullOrWhiteSpace(config[$"Smtp:{key}"])
            ? config[$"Smtp:{key}"]!
            : throw new InvalidOperationException($"SMTP ayarı eksik: Smtp:{key}");
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(Setting("From")));
        message.To.Add(MailboxAddress.Parse(Setting("To")));
        message.Subject = $"GİB e-Belge duyuruları ({updates.Length})";
        var encoder = HtmlEncoder.Default;
        var rows = updates.Select(item => $"<li>{item.Date:dd.MM.yyyy} – " +
            $"<a href=\"{encoder.Encode(item.Link.AbsoluteUri)}\">{encoder.Encode(item.Title)}</a></li>");
        message.Body = new BodyBuilder { HtmlBody = "<h1>Yeni e-Belge duyuruları</h1><ul>" +
            string.Concat(rows) + "</ul>" }.ToMessageBody();
        var port = config.GetValue("Smtp:Port", 587);
        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(Setting("Host"), port,
            port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, token);
        await smtp.AuthenticateAsync(Setting("Username"), Setting("Password"), token);
        await smtp.SendAsync(message, token);
        try
        {
            await smtp.DisconnectAsync(true, token);
        }
        catch (Exception ex) when (ex is IOException or SmtpProtocolException or SmtpCommandException)
        {
            logger.LogWarning(ex, "E-posta gönderildi ancak SMTP bağlantısı düzgün kapanmadı.");
        }
    }
}
