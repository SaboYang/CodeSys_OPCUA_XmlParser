using System;

namespace CodeSys_OPCUA_XmlParser.UI;

/// <summary>
/// 表示文档会话成功加载后的事件参数。
/// </summary>
public sealed class DocumentSessionLoadedEventArgs : EventArgs
{
    /// <summary>
    /// 获取当前成功加载的文档会话。
    /// </summary>
    public DocumentSession Session { get; }

    /// <summary>
    /// 初始化文档会话加载事件参数。
    /// </summary>
    /// <param name="session">成功加载的文档会话。</param>
    /// <exception cref="ArgumentNullException">session 为空时抛出。</exception>
    public DocumentSessionLoadedEventArgs(DocumentSession session)
    {
        Session = session ?? throw new ArgumentNullException(nameof(session));
    }
}
