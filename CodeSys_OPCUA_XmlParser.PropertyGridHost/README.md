# CodeSys_OPCUA_XmlParser.PropertyGridHost

这是一个给 `PropertyGrid` 使用的宿主示例。它演示了如何把 `CodeSys_OPCUA_XmlParser.UI` 里的浏览器窗体当作自定义编辑器打开，并在选中叶子节点后把完整路径回填到宿主对象。

## 目录结构

- `CodeSys_OPCUA_XmlParser.Core`
  - 负责解析 `.Device.xml`，构建文档模型和树模型
- `CodeSys_OPCUA_XmlParser.UI`
  - 负责可视化浏览、树延迟加载、搜索、预览和节点回调
- `CodeSys_OPCUA_XmlParser.PropertyGridHost`
  - 演示如何在 `PropertyGrid` 中打开浏览器窗体，并接收回填结果

## 运行方式

1. 打开解决方案 `CodeSys_OPCUA_XmlParser.sln`
2. 将启动项目设置为 `CodeSys_OPCUA_XmlParser.PropertyGridHost`
3. 运行程序
4. 在宿主窗体中找到 `SelectedNodePath` 属性
5. 点击属性右侧按钮，打开浏览器窗体
6. 在浏览器中选中一个叶子节点，关闭后路径会回填到属性值

## 宿主侧最小接入

```csharp
using System;
using System.Windows.Forms;
using CodeSys_OPCUA_XmlParser.UI;

public sealed class MainForm : Form
{
    private readonly PropertyGrid _propertyGrid;

    public MainForm()
    {
        DocumentSession session = DocumentCache.Shared.GetOrLoad(
            @"C:\path\to\your.Device.xml",
            sourcePath => DocumentSessionFactory.Create(sourcePath));

        var settings = new NodeSelectionSettings(session);

        _propertyGrid = new PropertyGrid
        {
            Dock = DockStyle.Fill,
            SelectedObject = settings,
            ToolbarVisible = true,
            HelpVisible = true
        };

        Controls.Add(_propertyGrid);
    }
}
```

## 关键类型

- `DocumentSession`
  - 宿主与编辑器共享的文档会话
  - 包含原始路径、文件信息、解析结果和树模型
- `DocumentCache`
  - 按 `路径 + 最后写入时间 + 文件长度` 复用会话
  - 避免重复解析同一个文件
- `NodeSelectionSettings`
  - 宿主示例对象
  - `SelectedNodePath` 属性绑定了自定义编辑器
- `DocumentNodePathEditor`
  - `PropertyGrid` 自定义编辑器
  - 打开 `CodeSys_OPCUA_XmlParser.UI.BrowserForm`
- `SelectionContext`
  - 浏览器窗体选中节点时回传的上下文
  - 包含 `Form`、`Node`、`IsLeaf`
- `DocumentSessionLoadedEventArgs`
  - 文档重新加载完成后的事件参数
  - 当点击浏览器里的“加载”按钮并成功刷新后触发
- `BrowserForm.DocumentReloaded`
  - 浏览器窗体的公开事件
  - 宿主可以订阅它，在重新加载后更新状态栏、缓存或其他联动 UI

## 宿主订阅示例

```csharp
using System.IO;
using CodeSys_OPCUA_XmlParser.UI;

BrowserForm browser = new BrowserForm(
    sessionProvider.DocumentSession,
    CachedDocumentSessionLoader.Shared,
    footerLabel,
    selection =>
    {
        if (!selection.IsLeaf)
        {
            return;
        }

        selectedPath = selection.Node.FullPath;
        selection.Form.DialogResult = DialogResult.OK;
        selection.Form.Close();
    });

browser.DocumentReloaded += (_, e) =>
{
    footerLabel.Text = "已重新加载: " + Path.GetFileName(e.Session.SourcePath) +
                       " | 根节点: " + e.Session.Roots.Count;
};
```

## 自定义接入建议

如果你要把这套编辑器接到自己的项目里，建议按这个顺序做：

1. 引用 `CodeSys_OPCUA_XmlParser.UI`
2. 宿主启动时先加载或缓存一个 `DocumentSession`
3. 定义实现了 `IDocumentSessionProvider` 的宿主类
4. 在要编辑的字符串属性上挂 `UITypeEditor`
5. 在编辑器回调里只接收叶子节点，并把 `SelectionContext.Node.FullPath` 写回宿主
6. 如果需要监听重新加载结果，订阅 `BrowserForm.DocumentReloaded`

## 注意事项

- 编辑器优先使用宿主传入的 `DocumentSession`
- 如果宿主没有传会话，UI 层会走缓存兜底
- 只有叶子节点才会作为最终选择结果回传
- 浏览器窗体当前类名是 `BrowserForm`
