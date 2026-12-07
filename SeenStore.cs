using System.Text.Json;

public sealed class SeenStore(string path)
{
    public async Task<HashSet<string>?> LoadAsync(CancellationToken token)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<HashSet<string>>(stream, cancellationToken: token)
                ?? throw new InvalidDataException("Duyuru geçmişi geçersiz.");
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public async Task SaveAsync(HashSet<string> ids, CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(ids), token);
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
