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
        Label footerLabel,
        Action<SelectionContext> selectionChanged)
    {
        try
        {
            DocumentSession session = DocumentCache.Shared.GetOrLoad(initialPath, sourcePath => DocumentSessionFactory.Create(sourcePath));
            BrowserForm browser = new BrowserForm(session, CachedDocumentSessionLoader.Shared, footerLabel, selectionChanged);
            HookDocumentReloaded(browser, footerLabel);
            return browser;
        }
        catch (FileNotFoundException)
        {
            BrowserForm browser = new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerLabel, selectionChanged);
            HookDocumentReloaded(browser, footerLabel);
            return browser;
        }
        catch (InvalidDataException)
        {
            BrowserForm browser = new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerLabel, selectionChanged);
            HookDocumentReloaded(browser, footerLabel);
            return browser;
        }
        catch (IOException)
        {
            BrowserForm browser = new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerLabel, selectionChanged);
            HookDocumentReloaded(browser, footerLabel);
            return browser;
        }
        catch (UnauthorizedAccessException)
        {
            BrowserForm browser = new BrowserForm(initialPath, CachedDocumentSessionLoader.Shared, footerLabel, selectionChanged);
            HookDocumentReloaded(browser, footerLabel);
            return browser;
        }
    }

    /// <summary>
    /// 订阅浏览器窗体的重新加载事件，并把结果回写到宿主扩展区。
    /// </summary>
    /// <param name="browser">浏览器窗体。</param>
    /// <param name="footerLabel">宿主扩展区标签。</param>
    private static void HookDocumentReloaded(BrowserForm browser, Label footerLabel)
    {
        browser.DocumentReloaded += (_, e) =>
        {
            footerLabel.Text = $"{Path.GetFileName(e.Session.SourcePath)} 已重新加载 | 类型: {e.Session.Document.Types.Count} | 根节点: {e.Session.Document.RootNodes.Count}";
        };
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
