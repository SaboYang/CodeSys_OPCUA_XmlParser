using System;
using System.Windows.Forms;

namespace CodeSys_OPCUA_XmlParser.PropertyGridHost;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
