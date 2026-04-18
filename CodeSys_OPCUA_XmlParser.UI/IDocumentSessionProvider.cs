namespace CodeSys_OPCUA_XmlParser.UI;

/// <summary>
/// 提供可复用文档会话的宿主契约。
/// </summary>
public interface IDocumentSessionProvider
{
    /// <summary>
    /// 获取当前宿主持有的文档会话。
    /// </summary>
    DocumentSession DocumentSession { get; }
}
