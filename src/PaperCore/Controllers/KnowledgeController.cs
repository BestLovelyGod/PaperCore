// ============================================================================
// PaperCore — 知识库 API 控制器
// ============================================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace PaperCore;

[ApiController]
public class KnowledgeController : ControllerBase
{
    private readonly IKnowledgeProvider _provider;
    private readonly ILogger<KnowledgeController> _logger;

    public KnowledgeController(IKnowledgeProvider provider, ILogger<KnowledgeController> logger)
    {
        _provider = provider;
        _logger = logger;
    }

    /// <summary>搜索知识库</summary>
    [HttpGet("api/knowledge/search")]
    public async Task<IActionResult> Search([FromQuery] string q, [FromQuery] int max = 10)
    {
        var entries = await _provider.SearchAsync(q, max);
        return Ok(entries);
    }

    /// <summary>获取所有知识条目</summary>
    [HttpGet("api/knowledge")]
    public async Task<IActionResult> GetAll()
    {
        var entries = await _provider.GetAllAsync();
        return Ok(new { total = entries.Count, entries });
    }

    /// <summary>获取单条知识</summary>
    [HttpGet("api/knowledge/{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var entry = await _provider.GetAsync(id);
        return entry != null ? Ok(entry) : NotFound();
    }

    /// <summary>添加知识条目</summary>
    [HttpPost("api/knowledge")]
    public async Task<IActionResult> Add([FromBody] KnowledgeEntry entry)
    {
        var result = await _provider.AddAsync(entry);
        return Created($"/api/knowledge/{result.Id}", result);
    }

    /// <summary>更新知识条目</summary>
    [HttpPut("api/knowledge/{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] KnowledgeEntry entry)
    {
        var result = await _provider.UpdateAsync(id, entry);
        return result != null ? Ok(result) : NotFound();
    }

    /// <summary>删除知识条目</summary>
    [HttpDelete("api/knowledge/{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var success = await _provider.DeleteAsync(id);
        return success ? Ok() : NotFound();
    }

    /// <summary>获取所有分类</summary>
    [HttpGet("api/knowledge/categories")]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _provider.GetCategoriesAsync();
        return Ok(categories);
    }

    /// <summary>从文件导入</summary>
    [HttpPost("api/knowledge/import")]
    public async Task<IActionResult> Import([FromQuery] string path)
    {
        if (string.IsNullOrEmpty(path))
            return BadRequest(new { error = "path 参数不能为空" });

        if (_provider is not KnowledgeProvider provider)
            return BadRequest(new { error = "当前提供者不支持文件导入" });

        if (System.IO.File.Exists(path))
        {
            var entry = await provider.ImportFromFileAsync(path);
            return entry != null ? Ok(entry) : BadRequest(new { error = "导入失败" });
        }

        if (Directory.Exists(path))
        {
            var count = await provider.ImportDirectoryAsync(path);
            return Ok(new { imported = count });
        }

        return BadRequest(new { error = "路径不存在" });
    }
}
