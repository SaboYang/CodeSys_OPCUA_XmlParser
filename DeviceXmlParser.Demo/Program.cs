using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DeviceXmlParser.UI;

namespace DeviceXmlParser.Demo;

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
        Application.Run(new MainForm(initialPath, BuildFooterControl()));
    }

    private static Control BuildFooterControl()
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
