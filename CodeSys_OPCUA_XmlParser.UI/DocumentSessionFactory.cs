using System;
using System.Collections.Generic;
using System.IO;
using CodeSys_OPCUA_XmlParser.Core;

namespace CodeSys_OPCUA_XmlParser.UI;

/// <summary>
/// 从文件构建可复用的文档会话。
/// </summary>
public static class DocumentSessionFactory
{
    /// <summary>
    /// 从 XML 文件创建文档会话。
    /// </summary>
    /// <param name="path">XML 文件路径。</param>
    /// <param name="options">解析参数。</param>
    /// <returns>文档会话对象。</returns>
    /// <exception cref="ArgumentNullException">path 为空。</exception>
    /// <exception cref="FileNotFoundException">文件不存在。</exception>
    public static DocumentSession Create(string path, SymbolConfigurationParserOptions? options = null)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("文档文件不存在。", fullPath);
        }

        FileInfo info = new FileInfo(fullPath);
        SymbolConfigurationDocument document = SymbolConfigurationParser.Parse(fullPath, options);
        List<DeviceTreeNodeModel> roots = DeviceTreeBuilder.Build(document);
        return new DocumentSession(fullPath, info.LastWriteTimeUtc, info.Length, document, roots);
    }
}
