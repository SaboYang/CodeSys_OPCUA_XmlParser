using System;
using System.IO;
using System.Windows.Forms;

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
        Application.Run(new MainForm(initialPath));
    }

    private static bool IsSupportedInputPath(string path)
    {
        return File.Exists(path)
            && (path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".Device.xml", StringComparison.OrdinalIgnoreCase));
    }
}
