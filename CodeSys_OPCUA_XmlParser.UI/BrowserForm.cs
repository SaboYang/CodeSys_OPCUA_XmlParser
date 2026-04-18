using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using CodeSys_OPCUA_XmlParser.Core;

namespace CodeSys_OPCUA_XmlParser.UI;

public partial class BrowserForm : Form
{
    private static readonly object TreePlaceholderTag = new object();
    private TextBox _fileTextBox = null!;
    private TextBox _searchTextBox = null!;
    private TreeView _treeView = null!;
    private TextBox _nameTextBox = null!;
    private TextBox _pathTextBox = null!;
    private TextBox _typeTextBox = null!;
    private TextBox _resolvedTypeTextBox = null!;
    private TextBox _kindTextBox = null!;
    private TextBox _accessTextBox = null!;
    private TextBox _addressTextBox = null!;
    private TextBox _childrenTextBox = null!;
    private RichTextBox _previewBox = null!;
    private Label _statusLabel = null!;
    private readonly OpenFileDialog _openFileDialog = new OpenFileDialog
    {
        Filter = "Device XML|*.xml;*.Device.xml|All Files|*.*",
        CheckFileExists = true,
        CheckPathExists = true
    };
    private readonly string _initialPath;
    private readonly IDocumentSessionLoader _sessionLoader;
    private Button _loadButton = null!;
    private Button _searchButton = null!;
    public string ConfirmedFullPath { get; private set; } = string.Empty;
    /// <summary>
    /// 在文档成功加载并刷新界面后触发。
    /// </summary>
    public event EventHandler<DocumentSessionLoadedEventArgs>? DocumentReloaded;
    private Control? _footerControl;
    private Action<SelectionContext>? _selectionChanged;
    private DocumentSession? _documentSession;
    private SplitContainer _mainSplit = null!;
    private SplitContainer _rightSplit = null!;
    private TabControl _rightTabs = null!;
    private TabControl _documentTabs = null!;
    private PropertyGrid _documentGrid = null!;
    private TextBox _documentSummaryBox = null!;
    private ListView _typesListView = null!;
    private TextBox _typesDetailBox = null!;
    private ListView _nodesListView = null!;
    private TextBox _nodesDetailBox = null!;
    private Button _nodesBackButton = null!;
    private Label _nodesPathLabel = null!;

    private SymbolConfigurationDocument? _document;
    private List<DeviceTreeNodeModel> _roots = new List<DeviceTreeNodeModel>();
    private readonly Stack<(List<DeviceTreeNodeModel> Nodes, string Breadcrumb)> _nodesNavigationHistory = new();
    private List<DeviceTreeNodeModel> _nodesCurrentLevel = new();
    private string _nodesCurrentBreadcrumb = string.Empty;

    public BrowserForm()
        : this(GetDefaultInitialPath(), CachedDocumentSessionLoader.Shared, null, null)
    {
    }

    public BrowserForm(DocumentSession session)
        : this(session, CachedDocumentSessionLoader.Shared, null, null)
    {
    }

    public BrowserForm(DocumentSession session, Control? footerControl, Action<SelectionContext>? selectionChanged)
        : this(session, CachedDocumentSessionLoader.Shared, footerControl, selectionChanged)
    {
    }

    public BrowserForm(DocumentSession session, IDocumentSessionLoader? sessionLoader, Control? footerControl, Action<SelectionContext>? selectionChanged)
    {
        if (session is null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _initialPath = session.SourcePath;
        _sessionLoader = sessionLoader ?? CachedDocumentSessionLoader.Shared;
        _footerControl = footerControl;
        _selectionChanged = selectionChanged;
        InitializeComponent();
        ApplySession(session);
    }

    public BrowserForm(Control? footerControl)
        : this(GetDefaultInitialPath(), CachedDocumentSessionLoader.Shared, footerControl, null)
    {
    }

    public BrowserForm(string initialPath)
        : this(initialPath, CachedDocumentSessionLoader.Shared, null, null)
    {
    }

    public BrowserForm(Control? footerControl, Action<SelectionContext>? selectionChanged)
        : this(GetDefaultInitialPath(), CachedDocumentSessionLoader.Shared, footerControl, selectionChanged)
    {
    }

    public BrowserForm(string initialPath, Control? footerControl, Action<SelectionContext>? selectionChanged)
        : this(initialPath, CachedDocumentSessionLoader.Shared, footerControl, selectionChanged)
    {
    }

    public BrowserForm(string initialPath, IDocumentSessionLoader? sessionLoader, Control? footerControl, Action<SelectionContext>? selectionChanged)
    {
        if (initialPath is null)
        {
            throw new ArgumentNullException(nameof(initialPath));
        }

        _initialPath = initialPath;
        _sessionLoader = sessionLoader ?? CachedDocumentSessionLoader.Shared;
        _footerControl = footerControl;
        _selectionChanged = selectionChanged;
        InitializeComponent();
    }
    private static string GetDefaultInitialPath()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            "RTV to bot enclosure 点胶机V1.15(工件坐标系).Device.xml");
    }

    private Control BuildToolbar(string initialPath)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 7,
            RowCount = 1,
            AutoSize = true
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        panel.Controls.Add(new Label
        {
            Text = "文件",
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Anchor = AnchorStyles.Left,
            Padding = new Padding(0, 7, 6, 0)
        }, 0, 0);

        _fileTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Width = 850,
            Text = initialPath
        };
        _fileTextBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await LoadDocumentAsync();
            }
        };
        panel.Controls.Add(_fileTextBox, 1, 0);

        var browseButton = new Button
        {
            Text = "浏览",
            AutoSize = true,
            Margin = new Padding(6, 0, 0, 0)
        };
        browseButton.Click += (_, __) => BrowseFile();
        panel.Controls.Add(browseButton, 2, 0);

        _loadButton = new Button
        {
            Text = "加载",
            AutoSize = true,
            Margin = new Padding(6, 0, 0, 0)
        };
        _loadButton.Click += async (_, __) => await LoadDocumentAsync();
        panel.Controls.Add(_loadButton, 3, 0);

        panel.Controls.Add(new Label
        {
            Text = "搜索",
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Anchor = AnchorStyles.Left,
            Padding = new Padding(10, 7, 6, 0)
        }, 4, 0);

        _searchTextBox = new TextBox
        {
            Width = 220,
            Anchor = AnchorStyles.Left | AnchorStyles.Right
        };
        _searchTextBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SearchNode();
            }
        };
        panel.Controls.Add(_searchTextBox, 5, 0);

        _searchButton = new Button
        {
            Text = "查找",
            AutoSize = true,
            Margin = new Padding(6, 0, 0, 0)
        };
        _searchButton.Click += (_, __) => SearchNode();
        panel.Controls.Add(_searchButton, 6, 0);

        return panel;
    }

    private Control BuildMainArea()
    {
        _mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical
        };

        _treeView = new TreeView
        {
            Dock = DockStyle.Fill,
            HideSelection = false,
            FullRowSelect = true,
            ShowLines = true,
            ShowNodeToolTips = true
        };
        _treeView.AfterSelect += (_, e) => ShowNodeDetails(e.Node?.Tag as DeviceTreeNodeModel);
        _treeView.BeforeExpand += (_, e) => OnTreeViewBeforeExpand(e.Node);
        _mainSplit.Panel1.Controls.Add(_treeView);

        _rightTabs = new TabControl
        {
            Dock = DockStyle.Fill
        };

        TabPage nodeTab = new TabPage("节点视图");
        TabPage documentTab = new TabPage("文档视图");

        _rightSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal
        };
        nodeTab.Controls.Add(_rightSplit);

        _rightSplit.Panel1.Controls.Add(BuildDetailPanel());
        _rightSplit.Panel2.Controls.Add(BuildPreviewPanel());

        documentTab.Controls.Add(BuildDocumentPanel());

        _rightTabs.TabPages.Add(nodeTab);
        _rightTabs.TabPages.Add(documentTab);

        _mainSplit.Panel2.Controls.Add(_rightTabs);

        return _mainSplit;
    }

    private void ApplyInitialSplitterDistances()
    {
        if (_mainSplit is null || _rightSplit is null)
        {
            return;
        }

        _mainSplit.Panel1MinSize = 280;
        _mainSplit.Panel2MinSize = 520;
        int mainMax = Math.Max(_mainSplit.Panel1MinSize, _mainSplit.Width - _mainSplit.Panel2MinSize);
        int mainTarget = Math.Min(mainMax, Math.Max(_mainSplit.Panel1MinSize, _mainSplit.Width * 38 / 100));
        if (mainTarget > 0)
        {
            _mainSplit.SplitterDistance = mainTarget;
        }

        _rightSplit.Panel1MinSize = 220;
        _rightSplit.Panel2MinSize = 120;
        int rightMax = Math.Max(_rightSplit.Panel1MinSize, _rightSplit.Height - _rightSplit.Panel2MinSize);
        int rightTarget = Math.Min(rightMax, Math.Max(_rightSplit.Panel1MinSize, _rightSplit.Height * 62 / 100));
        if (rightTarget > 0)
        {
            _rightSplit.SplitterDistance = rightTarget;
        }
    }

    private Control BuildDocumentPanel()
    {
        _documentTabs = new TabControl
        {
            Dock = DockStyle.Fill
        };

        TabPage overviewTab = new TabPage("概览");
        TabPage typesTab = new TabPage("Types");
        TabPage nodesTab = new TabPage("RootNodes");

        overviewTab.Controls.Add(BuildOverviewPanel());
        typesTab.Controls.Add(BuildTypesPanel());
        nodesTab.Controls.Add(BuildNodesPanel());

        _documentTabs.TabPages.Add(overviewTab);
        _documentTabs.TabPages.Add(typesTab);
        _documentTabs.TabPages.Add(nodesTab);
        return _documentTabs;
    }

    private Control BuildOverviewPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _documentSummaryBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9f),
            Height = 180
        };
        panel.Controls.Add(_documentSummaryBox, 0, 0);

        _documentGrid = new PropertyGrid
        {
            Dock = DockStyle.Fill,
            ToolbarVisible = true,
            HelpVisible = true,
            PropertySort = PropertySort.Alphabetical
        };
        panel.Controls.Add(_documentGrid, 0, 1);

        return panel;
    }

    private Control BuildListBrowserPanel(
        string title,
        out ListView listView,
        out TextBox detailBox,
        ColumnHeader[] columns,
        EventHandler selectionChanged)
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal
        };

        var listPanel = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = title,
            Padding = new Padding(8)
        };

        listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            GridLines = true,
            HeaderStyle = ColumnHeaderStyle.Clickable
        };
        listView.Columns.AddRange(columns);
        listView.SelectedIndexChanged += selectionChanged;
        listPanel.Controls.Add(listView);
        split.Panel1.Controls.Add(listPanel);

        var detailPanel = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Details",
            Padding = new Padding(8)
        };

        detailBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Font = new Font("Consolas", 9f)
        };
        detailPanel.Controls.Add(detailBox);
        split.Panel2.Controls.Add(detailPanel);

        return split;
    }

    private static ColumnHeader[] CreateTypeColumns()
    {
        return new[]
        {
            new ColumnHeader { Text = "名称", Width = 220 },
            new ColumnHeader { Text = "IEC", Width = 220 },
            new ColumnHeader { Text = "类型", Width = 120 },
            new ColumnHeader { Text = "说明", Width = 420 }
        };
    }

    private static ColumnHeader[] CreateNodeColumns()
    {
        return new[]
        {
            new ColumnHeader { Text = "名称", Width = 220 },
            new ColumnHeader { Text = "IEC", Width = 220 },
            new ColumnHeader { Text = "类型", Width = 120 },
            new ColumnHeader { Text = "说明", Width = 420 },
            new ColumnHeader { Text = "访问", Width = 90 },
            new ColumnHeader { Text = "地址", Width = 140 },
            new ColumnHeader { Text = "子节点", Width = 80 }
        };
    }

    private Control BuildTypesPanel()
    {
        return BuildListBrowserPanel(
            "类型列表",
            out _typesListView,
            out _typesDetailBox,
            CreateTypeColumns(),
            OnTypesSelectionChanged);
    }

    private Control BuildNodesPanel()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var navBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 0, 0, 6),
            Margin = new Padding(0)
        };

        _nodesBackButton = new Button
        {
            Text = "返回上级",
            AutoSize = true,
            Enabled = false
        };
        _nodesBackButton.Click += (_, __) => NavigateNodesBack();
        navBar.Controls.Add(_nodesBackButton);

        _nodesPathLabel = new Label
        {
            AutoSize = true,
            Text = "当前位置: 根节点",
            Anchor = AnchorStyles.Left,
            Padding = new Padding(10, 6, 0, 0)
        };
        navBar.Controls.Add(_nodesPathLabel);

        root.Controls.Add(navBar, 0, 0);
        var browser = BuildListBrowserPanel(
            "根节点展开列表",
            out _nodesListView,
            out _nodesDetailBox,
            CreateNodeColumns(),
            OnNodesSelectionChanged);
        _nodesListView.ItemActivate += (_, __) => NavigateIntoSelectedNode();
        root.Controls.Add(browser, 0, 1);
        return root;
    }

    private Control BuildDetailPanel()
    {
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(8)
        };

        stack.Controls.Add(CreateFieldRow("名称", out _nameTextBox));
        stack.Controls.Add(CreateFieldRow("完整路径", out _pathTextBox));
        stack.Controls.Add(CreateFieldRow("原始类型", out _typeTextBox));
        stack.Controls.Add(CreateFieldRow("IEC 类型", out _resolvedTypeTextBox));
        stack.Controls.Add(CreateFieldRow("节点类别", out _kindTextBox));
        stack.Controls.Add(CreateFieldRow("访问权限", out _accessTextBox));
        stack.Controls.Add(CreateFieldRow("直接地址", out _addressTextBox));
        stack.Controls.Add(CreateFieldRow("子节点数", out _childrenTextBox));

        stack.SizeChanged += (_, __) => AdjustStackChildWidths(stack);
        AdjustStackChildWidths(stack);

        return new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "节点详情",
            Padding = new Padding(6),
            Controls = { stack }
        };
    }

    private Control BuildPreviewPanel()
    {
        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(8)
        };

        var previewGroup = new GroupBox
        {
            Text = "子树预览",
            Height = 150,
            Padding = new Padding(8)
        };
        previewGroup.Controls.Add(_previewBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Font = new Font("Consolas", 10f),
            DetectUrls = false,
            WordWrap = false
        });
        stack.Controls.Add(previewGroup);

        var footerPanel = new Panel
        {
            AutoSize = false,
            Height = 56,
            Margin = new Padding(0, 6, 0, 0)
        };
        if (_footerControl is not null)
        {
            _footerControl.Dock = DockStyle.Fill;
            footerPanel.Controls.Add(_footerControl);
        }
        stack.Controls.Add(footerPanel);

        stack.SizeChanged += (_, __) => AdjustStackChildWidths(stack);
        AdjustStackChildWidths(stack);

        return stack;
    }

    private Control BuildStatusBar()
    {
        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Height = 26,
            TextAlign = ContentAlignment.MiddleLeft
        };
        return _statusLabel;
    }

    private static Control CreateFieldRow(string labelText, out TextBox textBox)
    {
        var row = new TableLayoutPanel
        {
            AutoSize = false,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 6),
            Height = 32
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        row.Controls.Add(new Label
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Padding = new Padding(0, 6, 8, 0)
        }, 0, 0);

        textBox = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = SystemColors.Window,
            Margin = new Padding(0, 2, 0, 2)
        };
        row.Controls.Add(textBox, 1, 0);
        return row;
    }

    private static void AdjustStackChildWidths(FlowLayoutPanel stack)
    {
        int width = Math.Max(0, stack.ClientSize.Width - stack.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 6);
        foreach (Control child in stack.Controls)
        {
            child.Width = width;
        }
    }

    private void BrowseFile()
    {
        if (_openFileDialog.ShowDialog(this) == DialogResult.OK)
        {
            _fileTextBox.Text = _openFileDialog.FileName;
            _ = LoadDocumentAsync();
        }
    }

    private async System.Threading.Tasks.Task EnsureInitialDocumentLoadedAsync()
    {
        if (_documentSession is not null)
        {
            return;
        }

        await LoadDocumentAsync();
    }

    private async System.Threading.Tasks.Task LoadDocumentAsync()
    {
        await LoadDocumentFromPathAsync(_fileTextBox.Text.Trim());
    }

    private async System.Threading.Tasks.Task LoadDocumentFromPathAsync(string path)
    {
        if (!File.Exists(path))
        {
            SetStatus("文件不存在: " + path);
            return;
        }

        SetBusy(true);
        try
        {
            DocumentSession session = await System.Threading.Tasks.Task.Run(() => _sessionLoader.Load(path));
            ApplySession(session);
            RaiseDocumentReloaded(session);
        }
        catch (Exception ex)
        {
            ClearSessionState();
            SetStatus("加载失败: " + ex.Message);
            MessageBox.Show(this, ex.ToString(), "解析失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void RenderTree()
    {
        _treeView.BeginUpdate();
        try
        {
            _treeView.Nodes.Clear();
            foreach (DeviceTreeNodeModel root in _roots)
            {
                _treeView.Nodes.Add(CreateTreeNode(root));
            }
        }
        finally
        {
            _treeView.EndUpdate();
        }
    }

    private static TreeNode CreateTreeNode(DeviceTreeNodeModel model)
    {
        TreeNode treeNode = new TreeNode(model.DisplayText)
        {
            Tag = model,
            ToolTipText = model.FullPath
        };

        if (model.Children.Count > 0)
        {
            treeNode.Nodes.Add(CreatePlaceholderNode());
        }

        return treeNode;
    }

    private static TreeNode CreatePlaceholderNode()
    {
        return new TreeNode
        {
            Tag = TreePlaceholderTag,
            Text = string.Empty
        };
    }

    private static bool HasPlaceholder(TreeNode node)
    {
        return node.Nodes.Count == 1 && ReferenceEquals(node.Nodes[0].Tag, TreePlaceholderTag);
    }

    private void OnTreeViewBeforeExpand(TreeNode? node)
    {
        if (node?.Tag is not DeviceTreeNodeModel model)
        {
            return;
        }

        EnsureTreeNodeChildrenLoaded(node, model);
    }

    private static void EnsureTreeNodeChildrenLoaded(TreeNode treeNode, DeviceTreeNodeModel model)
    {
        if (model.Children.Count == 0 || !HasPlaceholder(treeNode))
        {
            return;
        }

        treeNode.Nodes.Clear();
        foreach (DeviceTreeNodeModel child in model.Children)
        {
            treeNode.Nodes.Add(CreateTreeNode(child));
        }
    }

    private void ShowNodeDetails(DeviceTreeNodeModel? model)
    {
        if (model is null)
        {
            ClearDetails();
            return;
        }

        this.BeginInvoke(() =>
        {
            _nameTextBox.Text = model.Name;
            _pathTextBox.Text = model.FullPath;
            _typeTextBox.Text = model.RawTypeName;
            _resolvedTypeTextBox.Text = model.ResolvedTypeText;
            _kindTextBox.Text = model.NodeKind;
            _accessTextBox.Text = model.Access;
            _addressTextBox.Text = model.DirectAddress;
            _childrenTextBox.Text = model.Children.Count.ToString();
            _previewBox.Text = DeviceTreePreviewFormatter.FormatShallow(model);
            RaiseSelectionChanged(model);
        });

    }

    private void ApplySession(DocumentSession session)
    {
        _documentSession = session;
        _document = session.Document;
        _roots = session.Roots;
        if (_fileTextBox is not null)
        {
            _fileTextBox.Text = session.SourcePath;
        }
        if (_documentGrid is not null)
        {
            _documentGrid.SelectedObject = _document;
        }
        if (_documentSummaryBox is not null)
        {
            _documentSummaryBox.Text = BuildDocumentSummary(_document);
        }

        RenderTree();
        PopulateDocumentLists(_document, _roots);
        if (IsHandleCreated && _treeView.Nodes.Count > 0)
        {
            _treeView.SelectedNode = _treeView.Nodes[0];
        }
        else
        {
            ClearDetails();
        }

        SetStatus($"已加载 {Path.GetFileName(session.SourcePath)} | 类型 {session.Document.Types.Count} | 根节点 {session.Document.RootNodes.Count} | 视图节点 {CountNodes(_roots)}");
    }

    private void ClearSessionState()
    {
        _documentSession = null;
        _document = null;
        _roots = new List<DeviceTreeNodeModel>();
        if (_documentGrid is not null)
        {
            _documentGrid.SelectedObject = null;
        }
        if (_documentSummaryBox is not null)
        {
            _documentSummaryBox.Clear();
        }
        ClearDocumentLists();
        _treeView.BeginUpdate();
        _treeView.Nodes.Clear();
        _treeView.EndUpdate();
        ClearDetails();
    }

    private void EnsureSelectionAfterShow()
    {
        if (_treeView is null || _treeView.SelectedNode is not null || _treeView.Nodes.Count == 0)
        {
            return;
        }

        _treeView.SelectedNode = _treeView.Nodes[0];
    }

    private void ClearDetails()
    {
        _nameTextBox.Text = string.Empty;
        _pathTextBox.Text = string.Empty;
        _typeTextBox.Text = string.Empty;
        _resolvedTypeTextBox.Text = string.Empty;
        _kindTextBox.Text = string.Empty;
        _accessTextBox.Text = string.Empty;
        _addressTextBox.Text = string.Empty;
        _childrenTextBox.Text = string.Empty;
        _previewBox.Clear();
    }

    private void RaiseSelectionChanged(DeviceTreeNodeModel model)
    {
        Action<SelectionContext>? selectionChanged = _selectionChanged;
        if (selectionChanged is null)
        {
            return;
        }

        selectionChanged(new SelectionContext(this, model, model.IsLeaf));
    }

    private static string BuildDocumentSummary(SymbolConfigurationDocument document)
    {
        var builder = new StringBuilder();
        builder.AppendLine("SymbolConfigurationDocument");
        builder.AppendLine("Version: " + document.Version);
        builder.AppendLine("ProjectName: " + document.ProjectName);
        builder.AppendLine("DeviceName: " + document.DeviceName);
        builder.AppendLine("ApplicationName: " + document.ApplicationName);
        builder.AppendLine("RuntimeId: " + document.RuntimeId);
        builder.AppendLine("LibVersion: " + document.LibVersion);
        builder.AppendLine("Compiler: " + document.Compiler);
        builder.AppendLine("Types.Count: " + document.Types.Count);
        builder.AppendLine("RootNodes.Count: " + document.RootNodes.Count);
        builder.AppendLine();
        builder.AppendLine("RootNodes:");
        foreach (NodeDefinition root in document.RootNodes)
        {
            builder.AppendLine("  - " + root.Name + (string.IsNullOrWhiteSpace(root.Type) ? string.Empty : " [" + root.Type + "]"));
        }

        return builder.ToString();
    }

    private void PopulateDocumentLists(SymbolConfigurationDocument document, List<DeviceTreeNodeModel> roots)
    {
        PopulateTypesList(document);
        ShowNodesLevel(roots, "根节点", resetHistory: true);
    }

    private void ClearDocumentLists()
    {
        _typesListView?.BeginUpdate();
        _typesListView?.Items.Clear();
        _typesListView?.EndUpdate();
        if (_typesDetailBox is not null)
        {
            _typesDetailBox.Clear();
        }

        _nodesListView?.BeginUpdate();
        _nodesListView?.Items.Clear();
        _nodesListView?.EndUpdate();
        if (_nodesDetailBox is not null)
        {
            _nodesDetailBox.Clear();
        }
        _nodesNavigationHistory.Clear();
        _nodesCurrentLevel = new List<DeviceTreeNodeModel>();
        _nodesCurrentBreadcrumb = string.Empty;
        if (_nodesBackButton is not null)
        {
            _nodesBackButton.Enabled = false;
        }
        if (_nodesPathLabel is not null)
        {
            _nodesPathLabel.Text = "当前位置: -";
        }
    }

    private void PopulateTypesList(SymbolConfigurationDocument document)
    {
        if (_typesListView is null)
        {
            return;
        }

        _typesListView.BeginUpdate();
        try
        {
            _typesListView.Items.Clear();
            foreach (ITypeDefinition type in document.Types.Values.OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                ListViewItem item = new ListViewItem(type.Name)
                {
                    Tag = type
                };
                item.SubItems.Add(type.IecName);
                item.SubItems.Add(GetTypeKind(type));
                item.SubItems.Add(GetTypeHint(type));
                _typesListView.Items.Add(item);
            }
        }
        finally
        {
            _typesListView.EndUpdate();
        }
    }

    private void ShowNodesLevel(
        IReadOnlyList<DeviceTreeNodeModel> nodes,
        string breadcrumb,
        bool pushCurrentToHistory = false,
        bool resetHistory = false)
    {
        if (_nodesListView is null)
        {
            return;
        }

        if (resetHistory)
        {
            _nodesNavigationHistory.Clear();
        }
        else if (pushCurrentToHistory && _nodesCurrentLevel.Count > 0)
        {
            _nodesNavigationHistory.Push((new List<DeviceTreeNodeModel>(_nodesCurrentLevel), _nodesCurrentBreadcrumb));
        }

        _nodesCurrentLevel = nodes.ToList();
        _nodesCurrentBreadcrumb = breadcrumb;

        _nodesListView.BeginUpdate();
        try
        {
            _nodesListView.Items.Clear();
            foreach (DeviceTreeNodeModel node in _nodesCurrentLevel)
            {
                ListViewItem item = new ListViewItem(node.Name)
                {
                    Tag = node
                };
                item.SubItems.Add(node.FullPath);
                item.SubItems.Add(node.ResolvedTypeText);
                item.SubItems.Add(node.Access);
                item.SubItems.Add(node.DirectAddress);
                item.SubItems.Add(node.Children.Count.ToString());
                _nodesListView.Items.Add(item);
            }
        }
        finally
        {
            _nodesListView.EndUpdate();
        }

        if (_nodesPathLabel is not null)
        {
            _nodesPathLabel.Text = "当前位置: " + _nodesCurrentBreadcrumb;
        }

        if (_nodesBackButton is not null)
        {
            _nodesBackButton.Enabled = _nodesNavigationHistory.Count > 0;
        }
    }

    private void OnTypesSelectionChanged(object? sender, EventArgs e)
    {
        if (_typesListView is null || _typesDetailBox is null || _typesListView.SelectedItems.Count == 0)
        {
            return;
        }

        if (_typesListView.SelectedItems[0].Tag is ITypeDefinition type)
        {
            _typesDetailBox.Text = BuildTypeDetail(type);
        }
    }

    private void OnNodesSelectionChanged(object? sender, EventArgs e)
    {
        if (_nodesListView is null || _nodesDetailBox is null || _nodesListView.SelectedItems.Count == 0)
        {
            return;
        }

        if (_nodesListView.SelectedItems[0].Tag is DeviceTreeNodeModel node)
        {
            _nodesDetailBox.Text = BuildNodeDetail(node);
            SelectTreeNode(node);
        }
    }

    private void NavigateIntoSelectedNode()
    {
        if (_nodesListView is null || _nodesListView.SelectedItems.Count == 0)
        {
            return;
        }

        if (_nodesListView.SelectedItems[0].Tag is not DeviceTreeNodeModel node)
        {
            return;
        }

        if (node.Children.Count == 0)
        {
            return;
        }

        ShowNodesLevel(node.Children, node.FullPath, pushCurrentToHistory: true);
        if (_nodesListView.Items.Count > 0)
        {
            _nodesListView.Items[0].Selected = true;
            _nodesListView.Items[0].Focused = true;
            _nodesListView.Items[0].EnsureVisible();
        }
    }

    private void NavigateNodesBack()
    {
        if (_nodesNavigationHistory.Count == 0)
        {
            return;
        }

        (List<DeviceTreeNodeModel> Nodes, string Breadcrumb) previous = _nodesNavigationHistory.Pop();
        ShowNodesLevel(previous.Nodes, previous.Breadcrumb);
    }

    private void SelectTreeNode(DeviceTreeNodeModel model)
    {
        TreeNode? treeNode = FindTreeNodeByModelPath(model);
        if (treeNode is null)
        {
            return;
        }

        if (!ReferenceEquals(_treeView.SelectedNode?.Tag, model))
        {
            _treeView.SelectedNode = treeNode;
        }

        treeNode.EnsureVisible();
    }

    private TreeNode? FindTreeNodeByModelPath(DeviceTreeNodeModel target)
    {
        if (_treeView is null || _roots.Count == 0)
        {
            return null;
        }

        List<DeviceTreeNodeModel> path = new List<DeviceTreeNodeModel>();
        if (!TryBuildModelPath(_roots, target, path))
        {
            return null;
        }

        TreeNodeCollection currentNodes = _treeView.Nodes;
        TreeNode? currentTreeNode = null;
        for (int index = 0; index < path.Count; index++)
        {
            DeviceTreeNodeModel currentModel = path[index];
            currentTreeNode = FindTreeNode(currentNodes, currentModel);
            if (currentTreeNode is null)
            {
                return null;
            }

            if (index < path.Count - 1)
            {
                EnsureTreeNodeChildrenLoaded(currentTreeNode, currentModel);
                currentTreeNode.Expand();
                currentNodes = currentTreeNode.Nodes;
            }
        }

        return currentTreeNode;
    }

    private static bool TryBuildModelPath(
        IEnumerable<DeviceTreeNodeModel> nodes,
        DeviceTreeNodeModel target,
        List<DeviceTreeNodeModel> path)
    {
        foreach (DeviceTreeNodeModel node in nodes)
        {
            path.Add(node);
            if (ReferenceEquals(node, target))
            {
                return true;
            }

            if (node.Children.Count > 0 && TryBuildModelPath(node.Children, target, path))
            {
                return true;
            }

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    private static TreeNode? FindTreeNode(TreeNodeCollection nodes, DeviceTreeNodeModel model)
    {
        foreach (TreeNode node in nodes)
        {
            if (ReferenceEquals(node.Tag, model))
            {
                return node;
            }
        }

        return null;
    }

    private static string BuildTypeDetail(ITypeDefinition type)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Name: " + type.Name);
        builder.AppendLine("IEC: " + type.IecName);
        builder.AppendLine("Class: " + type.TypeClass);

        switch (type)
        {
            case TypeSimpleDefinition simple:
                builder.AppendLine("AliasedType: " + simple.AliasedType);
                builder.AppendLine("AliasedIEC: " + simple.AliasedIecName);
                break;
            case TypeArrayDefinition array:
                builder.AppendLine("BaseType: " + array.BaseType);
                builder.AppendLine("Range: " + array.MinRange + ".." + array.MaxRange);
                break;
            case TypeUserDefDefinition userDef:
                builder.AppendLine("POU: " + userDef.PouClass);
                builder.AppendLine("Elements.Count: " + userDef.Elements.Count);
                builder.AppendLine();
                builder.AppendLine("Elements:");
                foreach (UserDefElement element in userDef.Elements)
                {
                    builder.AppendLine("  - " + element.IecName + " : " + element.Type);
                }
                break;
        }

        return builder.ToString();
    }

    private static string BuildNodeDetail(DeviceTreeNodeModel node)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Name: " + node.Name);
        builder.AppendLine("Path: " + node.FullPath);
        builder.AppendLine("RawType: " + node.RawTypeName);
        builder.AppendLine("ResolvedType: " + node.ResolvedTypeText);
        builder.AppendLine("Kind: " + node.NodeKind);
        builder.AppendLine("Access: " + node.Access);
        builder.AppendLine("DirectAddress: " + node.DirectAddress);
        builder.AppendLine("Children: " + node.Children.Count);
        return builder.ToString();
    }

    private static string GetTypeKind(ITypeDefinition type)
    {
        return type switch
        {
            TypeSimpleDefinition => "Simple",
            TypeArrayDefinition => "Array",
            TypeUserDefDefinition userDef => string.IsNullOrWhiteSpace(userDef.PouClass) ? "UserDef" : userDef.PouClass,
            _ => type.TypeClass
        };
    }

    private static string GetTypeHint(ITypeDefinition type)
    {
        return type switch
        {
            TypeSimpleDefinition simple => string.IsNullOrWhiteSpace(simple.AliasedIecName)
                ? string.IsNullOrWhiteSpace(simple.AliasedType) ? simple.IecName : simple.AliasedType
                : simple.AliasedIecName,
            TypeArrayDefinition array => $"{array.BaseType} [{array.MinRange}..{array.MaxRange}]",
            TypeUserDefDefinition userDef => $"{userDef.Elements.Count} fields",
            _ => string.Empty
        };
    }

    private void SearchNode()
    {
        string keyword = _searchTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return;
        }

        DeviceTreeNodeModel? found = FindModel(_roots, keyword);
        if (found is null)
        {
            SetStatus("未找到: " + keyword);
            return;
        }

        SelectTreeNode(found);
        SetStatus("已定位: " + found.FullPath);
    }

    private static DeviceTreeNodeModel? FindModel(IEnumerable<DeviceTreeNodeModel> nodes, string keyword)
    {
        foreach (DeviceTreeNodeModel node in nodes)
        {
            if (MatchesKeyword(node, keyword))
            {
                return node;
            }

            if (node.Children.Count > 0)
            {
                DeviceTreeNodeModel? child = FindModel(node.Children, keyword);
                if (child is not null)
                {
                    return child;
                }
            }
        }

        return null;
    }

    private static bool MatchesKeyword(DeviceTreeNodeModel node, string keyword)
    {
        return ContainsIgnoreCase(node.Name, keyword)
               || ContainsIgnoreCase(node.DisplayText, keyword)
               || ContainsIgnoreCase(node.FullPath, keyword)
               || ContainsIgnoreCase(node.RawTypeName, keyword)
               || ContainsIgnoreCase(node.ResolvedTypeText, keyword)
               || ContainsIgnoreCase(node.NodeKind, keyword)
               || ContainsIgnoreCase(node.Access, keyword)
               || ContainsIgnoreCase(node.DirectAddress, keyword);
    }

    private static bool ContainsIgnoreCase(string? text, string keyword)
    {
        return !string.IsNullOrEmpty(text)
               && text!.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        _loadButton.Enabled = !busy;
        _searchButton.Enabled = !busy;
    }

    private void SetStatus(string message)
    {
        if (_statusLabel is not null)
        {
            _statusLabel.Text = message;
        }
    }

    private void ReleaseInjectedObjects()
    {
        if (_footerControl is not null)
        {
            Control? parent = _footerControl.Parent;
            if (parent is not null)
            {
                parent.Controls.Remove(_footerControl);
            }
            _footerControl = null;
        }

        _selectionChanged = null;
        DocumentReloaded = null;
        _documentSession = null;
    }

    /// <summary>
    /// 触发文档会话加载完成事件。
    /// </summary>
    /// <param name="session">成功加载的文档会话。</param>
    private void RaiseDocumentReloaded(DocumentSession session)
    {
        DocumentReloaded?.Invoke(this, new DocumentSessionLoadedEventArgs(session));
    }


    private static int CountNodes(IEnumerable<DeviceTreeNodeModel> nodes)
    {
        int count = 0;
        Stack<IEnumerator<DeviceTreeNodeModel>> stack = new Stack<IEnumerator<DeviceTreeNodeModel>>();
        stack.Push(nodes.GetEnumerator());

        while (stack.Count > 0)
        {
            IEnumerator<DeviceTreeNodeModel> enumerator = stack.Peek();
            if (enumerator.MoveNext())
            {
                count++;
                if (enumerator.Current.Children.Count > 0)
                {
                    stack.Push(enumerator.Current.Children.GetEnumerator());
                }
            }
            else
            {
                enumerator.Dispose();
                stack.Pop();
            }
        }

        return count;
    }
}
