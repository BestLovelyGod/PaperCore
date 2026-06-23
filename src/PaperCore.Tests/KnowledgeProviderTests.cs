// ============================================================================
// PaperCore — 知识库单元测试
// ============================================================================

using Microsoft.Extensions.Logging;
using PaperCore;
using PaperCore.Parsers;
using Xunit;

namespace PaperCore.Tests;

public class KnowledgeProviderTests : IDisposable
{
    private readonly string _testDir;
    private readonly KnowledgeProvider _provider;

    public KnowledgeProviderTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"papercore-test-{Guid.NewGuid():N}");
        var store = new FileKnowledgeStore(_testDir, new LoggerFactory().CreateLogger<FileKnowledgeStore>());
        var parsers = new List<IDocumentParser> { new MarkdownParser() };
        _provider = new KnowledgeProvider(store, parsers, new LoggerFactory().CreateLogger<KnowledgeProvider>());
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, true);
    }

    [Fact]
    public async Task AddAsync_ShouldCreateEntry()
    {
        var entry = new KnowledgeEntry
        {
            Title = "测试知识",
            Content = "这是测试内容",
            Category = "test",
            Tags = new() { "测试", "示例" }
        };

        var result = await _provider.AddAsync(entry);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Id);
        Assert.Equal("测试知识", result.Title);
    }

    [Fact]
    public async Task SearchAsync_ShouldFindEntries()
    {
        await _provider.AddAsync(new KnowledgeEntry
        {
            Title = "SSH 配置指南",
            Content = "SSH 配置步骤...",
            Category = "运维"
        });

        var results = await _provider.SearchAsync("SSH");

        Assert.NotEmpty(results);
        Assert.Contains(results, e => e.Title.Contains("SSH"));
    }

    [Fact]
    public async Task GetCategoriesAsync_ShouldReturnCategories()
    {
        await _provider.AddAsync(new KnowledgeEntry { Title = "A", Content = "a", Category = "运维" });
        await _provider.AddAsync(new KnowledgeEntry { Title = "B", Content = "b", Category = "网络" });

        var categories = await _provider.GetCategoriesAsync();

        Assert.Contains("运维", categories);
        Assert.Contains("网络", categories);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveEntry()
    {
        var entry = await _provider.AddAsync(new KnowledgeEntry
        {
            Title = "待删除",
            Content = "内容",
            Category = "test"
        });

        var deleted = await _provider.DeleteAsync(entry.Id);
        Assert.True(deleted);

        var result = await _provider.GetAsync(entry.Id);
        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_NonExistent_ShouldReturnFalse()
    {
        var deleted = await _provider.DeleteAsync("不存在的ID");
        Assert.False(deleted);
    }

    [Fact]
    public async Task UpdateAsync_ShouldModifyEntry()
    {
        var entry = await _provider.AddAsync(new KnowledgeEntry
        {
            Title = "原始标题",
            Content = "原始内容",
            Category = "test"
        });

        var updated = await _provider.UpdateAsync(entry.Id, new KnowledgeEntry
        {
            Title = "更新标题",
            Content = "更新内容",
            Category = "updated"
        });

        Assert.NotNull(updated);
        Assert.Equal("更新标题", updated!.Title);
        Assert.Equal(entry.Id, updated.Id);
        Assert.Equal("更新内容", updated.Content);
        Assert.Equal("updated", updated.Category);
    }

    [Fact]
    public async Task UpdateAsync_NonExistent_ShouldReturnNull()
    {
        var result = await _provider.UpdateAsync("不存在的ID", new KnowledgeEntry
        {
            Title = "test",
            Content = "test"
        });
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByCategoryAsync_ShouldFilterCorrectly()
    {
        await _provider.AddAsync(new KnowledgeEntry { Title = "A1", Content = "a1", Category = "运维" });
        await _provider.AddAsync(new KnowledgeEntry { Title = "A2", Content = "a2", Category = "运维" });
        await _provider.AddAsync(new KnowledgeEntry { Title = "B1", Content = "b1", Category = "网络" });

        var entries = await _provider.GetByCategoryAsync("运维");
        Assert.Equal(2, entries.Count);
        Assert.All(entries, e => Assert.Equal("运维", e.Category));
    }

    [Fact]
    public async Task AddAsync_DuplicateTitle_ShouldGenerateDifferentIds()
    {
        var entry1 = await _provider.AddAsync(new KnowledgeEntry
        {
            Title = "同名文档",
            Content = "内容1",
            Category = "test"
        });

        var entry2 = await _provider.AddAsync(new KnowledgeEntry
        {
            Title = "同名文档",
            Content = "内容2",
            Category = "test"
        });

        Assert.NotEqual(entry1.Id, entry2.Id);
    }

    [Fact]
    public async Task SearchAsync_ShouldMatchTags()
    {
        await _provider.AddAsync(new KnowledgeEntry
        {
            Title = "某配置",
            Content = "内容无关",
            Category = "test",
            Tags = new() { "redis", "缓存" }
        });

        var results = await _provider.SearchAsync("redis");
        Assert.Single(results);
    }

    [Fact]
    public async Task SearchAsync_ShouldRespectMaxResults()
    {
        for (var i = 0; i < 10; i++)
        {
            await _provider.AddAsync(new KnowledgeEntry
            {
                Title = $"搜索条目{i}",
                Content = "SSH 通用内容",
                Category = "test"
            });
        }

        var results = await _provider.SearchAsync("SSH", maxResults: 3);
        Assert.True(results.Count <= 3);
    }

    [Fact]
    public async Task GetAllAsync_Empty_ShouldReturnEmptyList()
    {
        var entries = await _provider.GetAllAsync();
        Assert.Empty(entries);
    }

    [Fact]
    public async Task ImportFromFileAsync_ShouldImportMarkdown()
    {
        // 创建临时 markdown 文件（MarkdownParser 从 # 标题提取 title）
        var tempFile = Path.Combine(_testDir, "test-import.md");
        var content = @"---
title: 导入测试文档
category: 测试
tags: [import, test]
---

# 导入测试文档

这是导入的内容。";
        await File.WriteAllTextAsync(tempFile, content);

        var entry = await _provider.ImportFromFileAsync(tempFile);

        Assert.NotNull(entry);
        Assert.Equal("导入测试文档", entry!.Title);
        Assert.Equal("documentation", entry.Category);
        // MarkdownParser 从内容关键词提取标签（测试、文档）
        Assert.Contains("测试", entry.Tags);
        Assert.Contains("文档", entry.Tags);
    }
}
