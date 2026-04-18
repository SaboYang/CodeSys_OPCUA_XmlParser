using System;
using System.Collections.Generic;
using CodeSys_OPCUA_XmlParser.Core;

namespace CodeSys_OPCUA_XmlParser.UI;

/// <summary>
/// 表示一个可复用的文档会话，宿主和编辑器可以共享它以避免重复解析。
/// </summary>
public sealed class DocumentSession
{
    /// <summary>
    /// 获取原始文件路径。
    /// </summary>
    public string SourcePath { get; }

    /// <summary>
    /// 获取文件最后写入时间。
    /// </summary>
    public DateTime LastWriteTimeUtc { get; }

    /// <summary>
    /// 获取文件长度。
    /// </summary>
    public long Length { get; }

    /// <summary>
    /// 获取解析后的符号配置文档。
    /// </summary>
    public SymbolConfigurationDocument Document { get; }

    /// <summary>
    /// 获取已构建的根节点列表。
    /// </summary>
    public List<DeviceTreeNodeModel> Roots { get; }

    /// <summary>
    /// 创建文档会话。
    /// </summary>
    /// <param name="sourcePath">原始文件路径。</param>
    /// <param name="lastWriteTimeUtc">文件最后写入时间。</param>
    /// <param name="length">文件长度。</param>
    /// <param name="document">解析后的符号配置文档。</param>
    /// <param name="roots">已构建的根节点列表。</param>
    /// <exception cref="ArgumentNullException">sourcePath、document 或 roots 为空。</exception>
    public DocumentSession(
        string sourcePath,
        DateTime lastWriteTimeUtc,
        long length,
        SymbolConfigurationDocument document,
        List<DeviceTreeNodeModel> roots)
    {
        if (sourcePath is null)
        {
            throw new ArgumentNullException(nameof(sourcePath));
        }

        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        if (roots is null)
        {
            throw new ArgumentNullException(nameof(roots));
        }

        SourcePath = sourcePath;
        LastWriteTimeUtc = lastWriteTimeUtc;
        Length = length;
        Document = document;
        Roots = roots;
    }
}
