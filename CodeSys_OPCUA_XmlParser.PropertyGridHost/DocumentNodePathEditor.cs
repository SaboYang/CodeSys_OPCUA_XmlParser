using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.IO;
using System.Windows.Forms;
using CodeSys_OPCUA_XmlParser.UI;
using BrowserForm = CodeSys_OPCUA_XmlParser.UI.BrowserForm;

namespace CodeSys_OPCUA_XmlParser.PropertyGridHost;

/// <summary>
/// 将 CodeSys_OPCUA_XmlParser 浏览器作为 PropertyGrid 的编辑器。
/// </summary>
public sealed class DocumentNodePathEditor : UITypeEditor
{
    /// <inheritdoc />
    public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext? context)
    {
        return UITypeEditorEditStyle.Modal;
    }

    /// <inheritdoc />
    public override object? EditValue(ITypeDescriptorContext? context, IServiceProvider provider, object? value)
    {
        if (context?.Instance is not IDocumentSessionProvider sessionProvider)
        {
            return value;
        }

        string selectedPath = value as string ?? string.Empty;
        Label footerLabel = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 0),
            Text = "在左侧选择叶子节点后自动返回"
        };

        using (BrowserForm browser = new BrowserForm(
            sessionProvider.DocumentSession,
            CachedDocumentSessionLoader.Shared,
            footerLabel,
            selection =>
            {
                footerLabel.Text = selection.IsLeaf
                    ? "已选择: " + selection.Node.FullPath
                    : "当前节点不是叶子，继续浏览";

                if (!selection.IsLeaf)
                {
                    return;
                }

                selectedPath = selection.Node.FullPath;
                selection.Form.DialogResult = DialogResult.OK;
                selection.Form.Close();
            }))
        {
            browser.DocumentReloaded += (_, e) =>
            {
                footerLabel.Text = "已重新加载: " + Path.GetFileName(e.Session.SourcePath) +
                                   " | 根节点: " + e.Session.Roots.Count;
            };

            if (browser.ShowDialog() == DialogResult.OK)
            {
                return selectedPath;
            }
        }

        return value;
    }
}
