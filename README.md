# PaperCore - 造纸术 ：知识库管理模块

**PaperCore（造纸术）** 是一个轻量级的 .NET 知识库管理库。它将每条知识存储为独立的 Markdown 文件（YAML frontmatter + 正文），提供 RESTful API 进行增删改查、全文搜索和批量导入，适合作为 AI Agent 产品的本地知识层。

---

## 📋 模块概述

| 特性           | 说明                                 |
| -------------- | ------------------------------------ |
| **类型** | 知识库管理模块                       |
| **职责** | 本地知识条目的存储、解析、查询、组织 |
| **存储** | 基于文件系统（.md 文件）             |
| **格式** | YAML frontmatter + Markdown 正文     |

---

## 🏗️ 架构

```
PaperCore/
├── IKnowledgeProvider.cs    # 接口定义
├── KnowledgeProvider.cs     # 知识库提供者
├── FileKnowledgeStore.cs    # 文件存储
├── Controllers/
│   └── KnowledgeController.cs  # HTTP API
└── Parsers/
    └── MarkdownParser.cs    # Markdown 解析器
```

---

## 📡 API 端点

| 方法       | 路径                               | 说明         |
| ---------- | ---------------------------------- | ------------ |
| `GET`    | `/api/knowledge/search?q=xxx`    | 搜索知识库   |
| `GET`    | `/api/knowledge`                 | 获取所有条目 |
| `GET`    | `/api/knowledge/{id}`            | 获取单条     |
| `POST`   | `/api/knowledge`                 | 添加条目     |
| `PUT`    | `/api/knowledge/{id}`            | 更新条目     |
| `DELETE` | `/api/knowledge/{id}`            | 删除条目     |
| `GET`    | `/api/knowledge/categories`      | 获取分类列表 |
| `POST`   | `/api/knowledge/import?path=xxx` | 从文件导入   |

---

## 💾 存储格式

每个知识条目存储为独立的 .md 文件：

```markdown
---
id: ssh-config
title: "SSH 配置指南"
category: 运维
tags: [ssh, 远程, 安全]
source_agent_id: beidou
source_type: local
created: 2026-06-11T00:00:00Z
updated: 2026-06-11T00:00:00Z
---

SSH 配置步骤：
1. 生成密钥 ssh-keygen
2. 复制公钥 ssh-copy-id
3. 测试连接
```

---

## 🔧 使用示例

### 添加知识

```csharp
var provider = new KnowledgeProvider(store, parsers, logger);
await provider.AddAsync(new KnowledgeEntry
{
    Title = "SSH 配置指南",
    Content = "SSH 配置步骤...",
    Category = "运维",
    Tags = new() { "ssh", "远程" }
});
```

### 搜索知识

```csharp
var results = await provider.SearchAsync("SSH");
```

### 从文件导入

```csharp
await provider.ImportFromFileAsync("path/to/document.md");
await provider.ImportDirectoryAsync("path/to/knowledge/");
```

---

## 📊 测试

```
已通过! - 失败: 0，通过: 13，总计: 13
```

---

## 📜 许可证

[GPL v3](LICENSE)

---

*最后更新：2026年6月23日*
