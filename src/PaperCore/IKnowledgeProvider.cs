// ============================================================================
// PaperCore — 知识库管理模块接口
// ============================================================================

namespace PaperCore;

/// <summary>
/// 知识库提供者接口 — 统一知识管理入口
/// </summary>
public interface IKnowledgeProvider
{
    /// <summary>添加知识条目</summary>
    Task<KnowledgeEntry> AddAsync(KnowledgeEntry entry, CancellationToken ct = default);

    /// <summary>更新知识条目</summary>
    Task<KnowledgeEntry?> UpdateAsync(string id, KnowledgeEntry entry, CancellationToken ct = default);

    /// <summary>删除知识条目</summary>
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);

    /// <summary>获取知识条目</summary>
    Task<KnowledgeEntry?> GetAsync(string id, CancellationToken ct = default);

    /// <summary>搜索知识条目</summary>
    Task<List<KnowledgeEntry>> SearchAsync(string query, int maxResults = 10, CancellationToken ct = default);

    /// <summary>获取所有知识条目</summary>
    Task<List<KnowledgeEntry>> GetAllAsync(CancellationToken ct = default);

    /// <summary>按分类获取</summary>
    Task<List<KnowledgeEntry>> GetByCategoryAsync(string category, CancellationToken ct = default);

    /// <summary>获取所有分类</summary>
    Task<List<string>> GetCategoriesAsync(CancellationToken ct = default);
}

/// <summary>
/// 知识条目
/// </summary>
public sealed class KnowledgeEntry
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string Category { get; set; } = "general";
    public List<string> Tags { get; set; } = new();
    public string? SourceAgentId { get; set; }
    public string? SourceType { get; set; } // "local", "file", "wiki", "api"
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// 文档解析器接口
/// </summary>
public interface IDocumentParser
{
    /// <summary>支持的文件扩展名</summary>
    IReadOnlyList<string> SupportedExtensions { get; }

    /// <summary>解析文档为知识条目</summary>
    Task<KnowledgeEntry?> ParseAsync(string filePath, CancellationToken ct = default);
}

/// <summary>
/// 站点对接器接口
/// </summary>
public interface ISiteConnector
{
    /// <summary>连接器名称</summary>
    string Name { get; }

    /// <summary>搜索站点内容</summary>
    Task<List<KnowledgeEntry>> SearchAsync(string query, int maxResults = 10, CancellationToken ct = default);

    /// <summary>获取站点内容</summary>
    Task<KnowledgeEntry?> GetAsync(string url, CancellationToken ct = default);
}
