using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace CodeSys_OPCUA_XmlParser.UI;

public partial class CodeSys_OPCUA_XmlParserBrowserForm
{
    private IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ReleaseInjectedObjects();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new Container();
        SuspendLayout();

        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1024, 768);
        MinimumSize = new Size(1024, 768);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "OPC XML 可视化 Demo";

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(10)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(BuildToolbar(_initialPath), 0, 0);
        root.Controls.Add(BuildMainArea(), 0, 1);
        root.Controls.Add(BuildStatusBar(), 0, 2);

        Controls.Add(root);

        Load += async (_, __) => await EnsureInitialDocumentLoadedAsync();
        Shown += (_, __) =>
        {
            ApplyInitialSplitterDistances();
            EnsureSelectionAfterShow();
        };

        ResumeLayout(false);
        PerformLayout();
    }
}
