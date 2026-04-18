using System.ComponentModel;
using CodeSys_OPCUA_XmlParser.UI;

namespace CodeSys_OPCUA_XmlParser.PropertyGridHost;

/// <summary>
/// PropertyGrid 中的示例配置对象。
/// </summary>
public sealed class NodeSelectionSettings : IDocumentSessionProvider
{
    /// <summary>
    /// 初始化节点选择配置。
    /// </summary>
    /// <param name="session">共享文档会话。</param>
    public NodeSelectionSettings(DocumentSession session)
    {
        DocumentSession = session;
    }

    /// <inheritdoc />
    [Browsable(false)]
    public DocumentSession DocumentSession { get; }

    /// <summary>
    /// 当前选择的节点完整路径。
    /// </summary>
    [Category("选择")]
    [Description("点击右侧按钮打开文档浏览器，选择叶子节点后返回完整路径。")]
    [Editor(typeof(DocumentNodePathEditor), typeof(System.Drawing.Design.UITypeEditor))]
    public string SelectedNodePath { get; set; } = string.Empty;

    /// <summary>
    /// 载入的文件路径。
    /// </summary>
    [Category("文档")]
    [ReadOnly(true)]
    public string SourcePath => DocumentSession.SourcePath;

    /// <summary>
    /// 文档最后写入时间。
    /// </summary>
    [Category("文档")]
    [ReadOnly(true)]
    public string LastWriteTimeUtc => DocumentSession.LastWriteTimeUtc.ToString("u");

    /// <summary>
    /// 文档长度。
    /// </summary>
    [Category("文档")]
    [ReadOnly(true)]
    public long Length => DocumentSession.Length;
}
