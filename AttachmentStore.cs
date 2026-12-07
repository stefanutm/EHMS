using System.Text.Json;

namespace Ehms;

internal sealed record SavedAttachment(string Module, string RecordKey, string FileName, string RelativePath, DateTime AddedAt);

internal sealed class AttachmentStore
{
    private readonly string _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EHMS", "attachments");
    private readonly string _indexPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EHMS", "attachments.json");
    private readonly List<SavedAttachment> _items;

    public AttachmentStore()
    {
        try { _items = File.Exists(_indexPath) ? JsonSerializer.Deserialize<List<SavedAttachment>>(File.ReadAllText(_indexPath)) ?? [] : []; }
        catch { _items = []; }
    }

    public IReadOnlyList<SavedAttachment> For(string module, string key) => _items.Where(x => x.Module == module && x.RecordKey == key).ToArray();
    public IReadOnlyList<SavedAttachment> ForModule(string module) => _items.Where(x => x.Module == module).ToArray();

    public async Task<SavedAttachment> SaveAsync(string module, string key, string fileName, Stream source)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not ".csv" and not ".pdf") throw new InvalidOperationException("Only CSV and PDF files can be attached.");
        var folder = Path.Combine(_root, Safe(module));
        Directory.CreateDirectory(folder);
        var storedName = $"{DateTime.Now:yyyyMMdd-HHmmssfff}_{Guid.NewGuid():N}{extension}";
        var destination = Path.Combine(folder, storedName);
        await using (var output = File.Create(destination)) await source.CopyToAsync(output);
        var item = new SavedAttachment(module, key, Path.GetFileName(fileName), Path.GetRelativePath(_root, destination), DateTime.Now);
        _items.Add(item);
        Directory.CreateDirectory(Path.GetDirectoryName(_indexPath)!);
        await File.WriteAllTextAsync(_indexPath, JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true }));
        return item;
    }

    public string Resolve(SavedAttachment item) => Path.GetFullPath(Path.Combine(_root, item.RelativePath));
    private static string Safe(string value) => string.Concat(value.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
}
