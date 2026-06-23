// ============================================================================
// PaperCore — 文件知识库存储
// 基于本地文件系统存储知识条目
// ============================================================================

using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace PaperCore;

/// <summary>
/// 文件知识库存储 — 基于本地文件系统
/// 每个知识条目存储为独立的 .md 文件
/// </summary>
public sealed class FileKnowledgeStore : IKnowledgeProvider
{
    private readonly string _knowledgeDir;
    private readonly ILogger<FileKnowledgeStore> _logger;

    public FileKnowledgeStore(string dataDirectory, ILogger<FileKnowledgeStore> logger)
    {
        _knowledgeDir = Path.Combine(dataDirectory, "knowledge");
        Directory.CreateDirectory(_knowledgeDir);
        _logger = logger;
    }

    public async Task<KnowledgeEntry> AddAsync(KnowledgeEntry entry, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(entry.Id))
            entry.Id = GenerateId(entry.Title);

        // 处理重名
        var originalId = entry.Id;
        var counter = 1;
        while (File.Exists(GetFilePath(entry.Id)))
        {
            entry.Id = $"{originalId}-{counter}";
            counter++;
        }

        entry.CreatedAt = DateTime.UtcNow;
        entry.UpdatedAt = DateTime.UtcNow;

        await WriteFileAsync(entry, ct);
        _logger.LogInformation("知识条目已添加: {Id} - {Title}", entry.Id, entry.Title);
        return entry;
    }

    public async Task<KnowledgeEntry?> UpdateAsync(string id, KnowledgeEntry entry, CancellationToken ct = default)
    {
        var existing = await GetAsync(id, ct);
        if (existing == null) return null;

        entry.Id = id;
        entry.CreatedAt = existing.CreatedAt;
        entry.UpdatedAt = DateTime.UtcNow;

        await WriteFileAsync(entry, ct);
        _logger.LogInformation("知识条目已更新: {Id}", id);
        return entry;
    }

    public Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var path = GetFilePath(id);
        if (!File.Exists(path)) return Task.FromResult(false);

        File.Delete(path);
        _logger.LogInformation("知识条目已删除: {Id}", id);
        return Task.FromResult(true);
    }

    public async Task<KnowledgeEntry?> GetAsync(string id, CancellationToken ct = default)
    {
        var path = GetFilePath(id);
        if (!File.Exists(path)) return null;

        return await ReadFileAsync(path, ct);
    }

    public async Task<List<KnowledgeEntry>> SearchAsync(string query, int maxResults = 10, CancellationToken ct = default)
    {
        var queryLower = query.ToLowerInvariant();
        var entries = new List<KnowledgeEntry>();

        foreach (var file in Directory.GetFiles(_knowledgeDir, "*.md"))
        {
            try
            {
                var entry = await ReadFileAsync(file, ct);
                if (entry == null) continue;

                if (entry.Title.Contains(queryLower, StringComparison.OrdinalIgnoreCase) ||
                    entry.Content.Contains(queryLower, StringComparison.OrdinalIgnoreCase) ||
                    entry.Tags.Any(t => t.Contains(queryLower, StringComparison.OrdinalIgnoreCase)))
                {
                    entries.Add(entry);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "跳过解析失败的文件: {File}", file);
            }
        }

        return entries
            .OrderByDescending(e => e.UpdatedAt)
            .Take(maxResults)
            .ToList();
    }

    public async Task<List<KnowledgeEntry>> GetAllAsync(CancellationToken ct = default)
    {
        var entries = new List<KnowledgeEntry>();

        foreach (var file in Directory.GetFiles(_knowledgeDir, "*.md"))
        {
            try
            {
                var entry = await ReadFileAsync(file, ct);
                if (entry != null) entries.Add(entry);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "跳过解析失败的文件: {File}", file);
            }
        }

        return entries.OrderByDescending(e => e.UpdatedAt).ToList();
    }

    public async Task<List<KnowledgeEntry>> GetByCategoryAsync(string category, CancellationToken ct = default)
    {
        var entries = new List<KnowledgeEntry>();

        foreach (var file in Directory.GetFiles(_knowledgeDir, "*.md"))
        {
            try
            {
                var entry = await ReadFileAsync(file, ct);
                if (entry?.Category == category) entries.Add(entry);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "跳过解析失败的文件: {File}", file);
            }
        }

        return entries.OrderByDescending(e => e.UpdatedAt).ToList();
    }

    public async Task<List<string>> GetCategoriesAsync(CancellationToken ct = default)
    {
        var categories = new HashSet<string>();

        foreach (var file in Directory.GetFiles(_knowledgeDir, "*.md"))
        {
            try
            {
                var entry = await ReadFileAsync(file, ct);
                if (entry?.Category != null) categories.Add(entry.Category);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "跳过解析失败的文件: {File}", file);
            }
        }

        return categories.OrderBy(c => c).ToList();
    }

    private string GetFilePath(string id) => Path.Combine(_knowledgeDir, $"{id}.md");

    private static string GenerateId(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return "entry";
        var slug = new string(title.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == ' ').ToArray())
            .Replace(" ", "-").ToLowerInvariant();
        return slug.Length > 60 ? slug[..60] : slug;
    }

    private async Task WriteFileAsync(KnowledgeEntry entry, CancellationToken ct)
    {
        var path = GetFilePath(entry.Id);
        var tags = entry.Tags.Count > 0 ? $"[{string.Join(", ", entry.Tags)}]" : "[]";

        var sb = new StringBuilder();
        sb.AppendLine("---");
        sb.AppendLine($"id: {entry.Id}");
        sb.AppendLine($"title: \"{entry.Title}\"");
        sb.AppendLine($"category: {entry.Category}");
        sb.AppendLine($"tags: {tags}");
        sb.AppendLine($"source_agent_id: {entry.SourceAgentId ?? ""}");
        sb.AppendLine($"source_type: {entry.SourceType ?? "local"}");
        sb.AppendLine($"created: {entry.CreatedAt:yyyy-MM-ddTHH:mm:ssZ}");
        sb.AppendLine($"updated: {entry.UpdatedAt:yyyy-MM-ddTHH:mm:ssZ}");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine(entry.Content);

        await File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8, ct);
    }

    private static async Task<KnowledgeEntry?> ReadFileAsync(string filePath, CancellationToken ct)
    {
        var text = await File.ReadAllTextAsync(filePath, ct);
        if (!text.StartsWith("---")) return null;

        var secondSep = text.IndexOf("---", 3, StringComparison.Ordinal);
        if (secondSep < 0) return null;

        var frontmatter = text[3..secondSep].Trim();
        var body = text[(secondSep + 3)..].Trim();

        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in frontmatter.Split('\n'))
        {
            var colon = line.IndexOf(':');
            if (colon < 0) continue;
            var key = line[..colon].Trim();
            var val = line[(colon + 1)..].Trim().Trim('"');
            dict[key] = val;
        }

        var entry = new KnowledgeEntry
        {
            Id = dict.TryGetValue("id", out var id) ? id : Path.GetFileNameWithoutExtension(filePath),
            Title = dict.TryGetValue("title", out var title) ? title : "",
            Category = dict.TryGetValue("category", out var cat) ? cat : "general",
            Content = body,
            SourceAgentId = dict.TryGetValue("source_agent_id", out var agent) ? agent : null,
            SourceType = dict.TryGetValue("source_type", out var source) ? source : "local"
        };

        if (dict.TryGetValue("tags", out var tagsRaw))
        {
            tagsRaw = tagsRaw.Trim('[', ']').Trim();
            if (tagsRaw.Length > 0)
                entry.Tags = tagsRaw.Split(',').Select(t => t.Trim()).ToList();
        }

        if (dict.TryGetValue("created", out var c) && DateTime.TryParse(c, out var created))
            entry.CreatedAt = created;
        if (dict.TryGetValue("updated", out var u) && DateTime.TryParse(u, out var updated))
            entry.UpdatedAt = updated;

        return entry;
    }
}
