using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CodeSys_OPCUA_XmlParser.UI;

namespace CodeSys_OPCUA_XmlParser.PropertyGridHost;

/// <summary>
/// PropertyGrid 宿主示例窗体。
/// </summary>
public sealed class MainForm : Form
{
    private static readonly string DefaultInputPath =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            "RTV to bot enclosure 点胶机V1.15(工件坐标系).Device.xml");

    private TextBox _pathTextBox = null!;
    private readonly PropertyGrid _propertyGrid;
    private TextBox _resultBox = null!;
    private Button _loadButton = null!;
    private readonly OpenFileDialog _openFileDialog = new OpenFileDialog
    {
        Filter = "Device XML|*.xml;*.Device.xml|All Files|*.*",
        CheckFileExists = true,
        CheckPathExists = true
    };

    private NodeSelectionSettings? _settings;

    /// <summary>
    /// 初始化宿主窗体。
    /// </summary>
    public MainForm()
    {
        Text = "PropertyGrid 宿主示例";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 1100;
        Height = 760;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70f));

        root.Controls.Add(BuildToolbar(), 0, 0);

        _propertyGrid = new PropertyGrid
        {
            Dock = DockStyle.Fill,
            PropertySort = PropertySort.Alphabetical,
            ToolbarVisible = true,
            HelpVisible = true
        };
        _propertyGrid.PropertyValueChanged += OnPropertyValueChanged;
        root.Controls.Add(_propertyGrid, 0, 1);

        var resultPanel = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "当前结果",
            Padding = new Padding(8)
        };

        _resultBox = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = SystemColors.Window,
            Font = new Font("Consolas", 10f),
            Text = "尚未加载文档"
        };
        resultPanel.Controls.Add(_resultBox);
        root.Controls.Add(resultPanel, 0, 2);

        Controls.Add(root);

        Load += (_, __) =>
        {
            string initialPath = _pathTextBox.Text.Trim();
            if (File.Exists(initialPath))
            {
                LoadDocumentFromPath(initialPath);
                return;
            }

            SetResult("请先选择一个存在的 XML 文件，然后点击“加载”。");
        };
    }

    private Control BuildToolbar()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 4,
            RowCount = 1,
            AutoSize = true
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        panel.Controls.Add(new Label
        {
            Text = "文件",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Padding = new Padding(0, 7, 6, 0)
        }, 0, 0);

        _pathTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = DefaultInputPath
        };
        _pathTextBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadDocumentFromPath(_pathTextBox.Text.Trim());
            }
        };
        panel.Controls.Add(_pathTextBox, 1, 0);

        var browseButton = new Button
        {
            Text = "浏览",
            AutoSize = true,
            Margin = new Padding(6, 0, 0, 0)
        };
        browseButton.Click += (_, __) =>
        {
            if (_openFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                _pathTextBox.Text = _openFileDialog.FileName;
            }
        };
        panel.Controls.Add(browseButton, 2, 0);

        _loadButton = new Button
        {
            Text = "加载",
            AutoSize = true,
            Margin = new Padding(6, 0, 0, 0)
        };
        _loadButton.Click += (_, __) => LoadDocumentFromPath(_pathTextBox.Text.Trim());
        panel.Controls.Add(_loadButton, 3, 0);

        return panel;
    }

    private void LoadDocumentFromPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            SetResult("请输入 XML 文件路径。");
            return;
        }

        try
        {
            DocumentSession session = DocumentCache.Shared.GetOrLoad(path, sourcePath => DocumentSessionFactory.Create(sourcePath));
            _settings = new NodeSelectionSettings(session);
            _propertyGrid.SelectedObject = _settings;
            _resultBox.Text = _settings.SelectedNodePath;
            SetResult($"已加载: {session.SourcePath}\r\n叶子节点编辑器已绑定到 PropertyGrid。");
        }
        catch (Exception ex)
        {
            _settings = null;
            _propertyGrid.SelectedObject = null;
            SetResult("加载失败: " + ex.Message);
            MessageBox.Show(this, ex.ToString(), "加载失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnPropertyValueChanged(object? sender, PropertyValueChangedEventArgs e)
    {
        if (_settings is null)
        {
            return;
        }

        if (e.ChangedItem.Label == nameof(NodeSelectionSettings.SelectedNodePath))
        {
            _resultBox.Text = _settings.SelectedNodePath;
            SetResult("已选择: " + _settings.SelectedNodePath);
        }
    }

    private void SetResult(string text)
    {
        _resultBox.Text = text;
    }
}
