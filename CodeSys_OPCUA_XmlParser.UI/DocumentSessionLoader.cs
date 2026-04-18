using System;

namespace CodeSys_OPCUA_XmlParser.UI;

/// <summary>
/// 文档会话加载器。
/// </summary>
public interface IDocumentSessionLoader
{
    /// <summary>
    /// 根据文件路径加载文档会话。
    /// </summary>
    /// <param name="path">XML 文件路径。</param>
    /// <returns>文档会话。</returns>
    DocumentSession Load(string path);
}

/// <summary>
/// 基于缓存的默认文档会话加载器。
/// </summary>
public sealed class CachedDocumentSessionLoader : IDocumentSessionLoader
{
    /// <summary>
    /// 获取共享实例。
    /// </summary>
    public static CachedDocumentSessionLoader Shared { get; } = new CachedDocumentSessionLoader();

    /// <summary>
    /// 根据文件路径加载文档会话。
    /// </summary>
    /// <param name="path">XML 文件路径。</param>
    /// <returns>文档会话。</returns>
    public DocumentSession Load(string path)
    {
        return DocumentCache.Shared.GetOrLoad(path, sourcePath => DocumentSessionFactory.Create(sourcePath));
    }
}
