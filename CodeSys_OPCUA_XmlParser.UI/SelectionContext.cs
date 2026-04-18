using System.Windows.Forms;
using CodeSys_OPCUA_XmlParser.Core;

namespace CodeSys_OPCUA_XmlParser.UI;

/// <summary>
/// UI 层节点选中上下文。
/// </summary>
public sealed class SelectionContext
{
    /// <summary>
    /// 获取当前窗体。
    /// </summary>
    public Form Form { get; }

    /// <summary>
    /// 获取当前选中的节点。
    /// </summary>
    public DeviceTreeNodeModel Node { get; }

    /// <summary>
    /// 获取当前节点是否为叶子节点。
    /// </summary>
    public bool IsLeaf { get; }

    /// <summary>
    /// 初始化上下文。
    /// </summary>
    /// <param name="form">当前窗体。</param>
    /// <param name="node">当前节点。</param>
    /// <param name="isLeaf">是否为叶子节点。</param>
    public SelectionContext(Form form, DeviceTreeNodeModel node, bool isLeaf)
    {
        Form = form;
        Node = node;
        IsLeaf = isLeaf;
    }
}
