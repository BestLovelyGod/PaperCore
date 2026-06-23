// ============================================================================
// PaperCore — 知识库提供者实现
// ============================================================================

using Microsoft.Extensions.Logging;

namespace PaperCore;

/// <summary>
/// 知识库提供者 — 统一知识管理入口
/// </summary>
public sealed class KnowledgeProvider : IKnowledgeProvider
{
    private readonly FileKnowledgeStore _store;
    private readonly List<IDocumentParser> _parsers;
    private readonly ILogger<KnowledgeProvider> _logger;

    public KnowledgeProvider(
        FileKnowledgeStore store,
        IEnumerable<IDocumentParser> parsers,
        ILogger<KnowledgeProvider> logger)
    {
        _store = store;
        _parsers = parsers.ToList();
        _logger = logger;
    }

    public Task<KnowledgeEntry> AddAsync(KnowledgeEntry entry, CancellationToken ct = default)
        => _store.AddAsync(entry, ct);

    public Task<KnowledgeEntry?> UpdateAsync(string id, KnowledgeEntry entry, CancellationToken ct = default)
        => _store.UpdateAsync(id, entry, ct);

    public Task<bool> DeleteAsync(string id, CancellationToken ct = default)
        => _store.DeleteAsync(id, ct);

    public Task<KnowledgeEntry?> GetAsync(string id, CancellationToken ct = default)
        => _store.GetAsync(id, ct);

    public Task<List<KnowledgeEntry>> SearchAsync(string query, int maxResults = 10, CancellationToken ct = default)
        => _store.SearchAsync(query, maxResults, ct);

    public Task<List<KnowledgeEntry>> GetAllAsync(CancellationToken ct = default)
        => _store.GetAllAsync(ct);

    public Task<List<KnowledgeEntry>> GetByCategoryAsync(string category, CancellationToken ct = default)
        => _store.GetByCategoryAsync(category, ct);

    public Task<List<string>> GetCategoriesAsync(CancellationToken ct = default)
        => _store.GetCategoriesAsync(ct);

    /// <summary>从文件导入知识</summary>
    public async Task<KnowledgeEntry?> ImportFromFileAsync(string filePath, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        var parser = _parsers.FirstOrDefault(p => p.SupportedExtensions.Contains(ext));

        if (parser == null)
        {
            _logger.LogWarning("不支持的文件类型: {Ext}", ext);
            return null;
        }

        var entry = await parser.ParseAsync(filePath, ct);
        if (entry == null) return null;

        entry.SourceType = "file";
        return await _store.AddAsync(entry, ct);
    }

    /// <summary>批量导入目录</summary>
    public async Task<int> ImportDirectoryAsync(string directory, CancellationToken ct = default)
    {
        if (!Directory.Exists(directory)) return 0;

        var count = 0;
        var files = Directory.GetFiles(directory, "*.*", SearchOption.AllDirectories)
            .Where(f => _parsers.Any(p => p.SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant())));

        foreach (var file in files)
        {
            try
            {
                var entry = await ImportFromFileAsync(file, ct);
                if (entry != null) count++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "导入文件失败: {File}", file);
            }
        }

        _logger.LogInformation("批量导入完成: {Count} 个文件", count);
        return count;
    }
}
