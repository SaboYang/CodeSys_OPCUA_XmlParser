using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CodeSys_OPCUA_XmlParser.UI;

namespace CodeSys_OPCUA_XmlParser.Demo;

internal static class Program
{
    private static readonly string DefaultInputPath =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            "RTV to bot enclosure 点胶机V1.15(工件坐标系).Device.xml");

    [STAThread]
    public static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        string initialPath = args.Length > 0 && IsSupportedInputPath(args[0]) ? args[0] : DefaultInputPath;
        Label footerLabel = BuildFooterLabel();
        Action<SelectionContext> selectionChanged = context =>
        {
            footerLabel.Text = $"{context.Node.FullPath} | 叶子: {(context.IsLeaf ? "是" : "否")}";
        };

        Form form = CreateEditor(initialPath, footerLabel, selectionChanged);
        Application.Run(form);
    }

    /// <summary>
    /// 构建编辑器窗体，优先复用已缓存的文档会话。
    /// </summary>
    private static Form CreateEditor(
        string initialPath,
        Control footerControl,
        Action<SelectionContext> selectionChanged)
    {
        try
        {
            DocumentSession session = DocumentCache.Shared.GetOrLoad(initialPath, sourcePath => DocumentSessionFactory.Create(sourcePath));
            return new BrowserForm(session, CachedDocumentSessionLoader.Shared, footerControl, selectionChanged);
        }
        catch (FileNotFoundException)
        {
            return new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerControl, selectionChanged);
        }
        catch (InvalidDataException)
        {
            return new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerControl, selectionChanged);
        }
        catch (IOException)
        {
            return new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerControl, selectionChanged);
        }
        catch (UnauthorizedAccessException)
        {
            return new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerControl, selectionChanged);
        }
    }

    private static Label BuildFooterLabel()
    {
        return new Label
        {
            Text = "Demo 扩展区",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 0)
        };
    }

    private static bool IsSupportedInputPath(string path)
    {
        return File.Exists(path)
               && (path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                   || path.EndsWith(".Device.xml", StringComparison.OrdinalIgnoreCase));
    }
}
