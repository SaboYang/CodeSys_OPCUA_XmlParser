using System;
using System.Collections.Generic;
using System.IO;

namespace CodeSys_OPCUA_XmlParser.UI;

/// <summary>
/// 基于文件签名缓存文档会话，减少重复解析。
/// </summary>
public sealed class DocumentCache
{
    private sealed class CacheEntry
    {
        public CacheEntry(DocumentSession session)
        {
            Session = session;
            LastWriteTimeUtc = session.LastWriteTimeUtc;
            Length = session.Length;
        }

        public DocumentSession Session { get; }

        public DateTime LastWriteTimeUtc { get; }

        public long Length { get; }

        public bool Matches(FileInfo info)
        {
            return info.LastWriteTimeUtc == LastWriteTimeUtc && info.Length == Length;
        }
    }

    private readonly object _syncRoot = new object();
    private readonly Dictionary<string, CacheEntry> _cache = new Dictionary<string, CacheEntry>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 获取共享缓存实例。
    /// </summary>
    public static DocumentCache Shared { get; } = new DocumentCache();

    /// <summary>
    /// 按路径获取会话，命中时直接复用，未命中时调用加载器。
    /// </summary>
    /// <param name="path">XML 文件路径。</param>
    /// <param name="loader">加载器。</param>
    /// <returns>文档会话。</returns>
    /// <exception cref="ArgumentNullException">path 或 loader 为空。</exception>
    /// <exception cref="FileNotFoundException">文件不存在。</exception>
    public DocumentSession GetOrLoad(string path, Func<string, DocumentSession> loader)
    {
        if (path is null)
        {
            throw new ArgumentNullException(nameof(path));
        }

        if (loader is null)
        {
            throw new ArgumentNullException(nameof(loader));
        }

        string fullPath = Path.GetFullPath(path);
        FileInfo info = new FileInfo(fullPath);
        if (!info.Exists)
        {
            throw new FileNotFoundException("文档文件不存在。", fullPath);
        }

        lock (_syncRoot)
        {
            if (_cache.TryGetValue(fullPath, out CacheEntry? entry) && entry.Matches(info))
            {
                return entry.Session;
            }
        }

        DocumentSession session = loader(fullPath) ?? throw new InvalidOperationException("加载器返回了空会话。");

        lock (_syncRoot)
        {
            _cache[fullPath] = new CacheEntry(session);
        }

        return session;
    }
}
