// ============================================================================
// PaperCore — Markdown 文档解析器
// ============================================================================

namespace PaperCore.Parsers;

/// <summary>
/// Markdown 文档解析器
/// </summary>
public sealed class MarkdownParser : IDocumentParser
{
    public IReadOnlyList<string> SupportedExtensions { get; } = new[] { ".md", ".markdown" };

    public Task<KnowledgeEntry?> ParseAsync(string filePath, CancellationToken ct = default)
    {
        if (!File.Exists(filePath)) return Task.FromResult<KnowledgeEntry?>(null);

        var text = File.ReadAllText(filePath);
        var lines = text.Split('\n');

        var entry = new KnowledgeEntry
        {
            Id = Path.GetFileNameWithoutExtension(filePath),
            Title = ExtractTitle(lines),
            Content = text,
            Category = "documentation",
            SourceType = "file",
            CreatedAt = File.GetCreationTimeUtc(filePath),
            UpdatedAt = File.GetLastWriteTimeUtc(filePath)
        };

        // 提取标签（从文件名或内容）
        entry.Tags = ExtractTags(filePath, text);

        return Task.FromResult<KnowledgeEntry?>(entry);
    }

    private static string ExtractTitle(string[] lines)
    {
        // 查找第一个 # 标题
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("# "))
                return trimmed[2..].Trim();
        }

        return "Untitled";
    }

    private static List<string> ExtractTags(string filePath, string content)
    {
        var tags = new List<string>();

        // 从文件路径提取
        var dirName = Path.GetFileName(Path.GetDirectoryName(filePath));
        if (!string.IsNullOrEmpty(dirName) && dirName != "knowledge")
            tags.Add(dirName);

        // 从内容提取关键词
        var keywords = new[] { "API", "配置", "部署", "测试", "文档", "指南", "教程" };
        foreach (var keyword in keywords)
        {
            if (content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                tags.Add(keyword);
        }

        return tags.Distinct().ToList();
    }
}
