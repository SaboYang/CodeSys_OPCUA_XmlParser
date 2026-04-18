# CodeSys_OPCUA_XmlParser.PropertyGridHost

这是一个给 `PropertyGrid` 使用的宿主示例，用来把 `CodeSys_OPCUA_XmlParser.UI` 里的树浏览器作为自定义编辑器打开，并在选中叶子节点后把完整路径回传给宿主对象。

## 功能

- 宿主先加载并缓存一次 `DocumentSession`
- `PropertyGrid` 绑定一个带 `UITypeEditor` 的属性
- 点击属性右侧按钮后，打开 `CodeSys_OPCUA_XmlParser.UI.MainForm`
- 在浏览器里选中叶子节点后，自动关闭并回填完整路径

## 运行方式

1. 打开解决方案 `CodeSys_OPCUA_XmlParser.sln`
2. 将启动项目设为 `CodeSys_OPCUA_XmlParser.PropertyGridHost`
3. 运行程序
4. 在宿主窗体里找到 `SelectedNodePath` 属性，点击右侧按钮打开浏览器
5. 选中一个叶子节点，关闭后路径会自动回填到 `PropertyGrid`

## 最小接法

下面是宿主侧的最小代码结构。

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
  - 包含原始路径、文件信息、解析后的文档模型和树模型
- `DocumentCache`
  - 按 `路径 + 最后写入时间 + 文件长度` 缓存会话
  - 避免重复解析同一个文件
- `NodeSelectionSettings`
  - 宿主侧示例配置对象
  - `SelectedNodePath` 属性上挂了自定义编辑器
- `DocumentNodePathEditor`
  - `PropertyGrid` 编辑器实现
  - 打开 `CodeSys_OPCUA_XmlParser.UI.MainForm`
  - 在叶子节点回传时把路径写回属性

## 自定义接入

如果你要把它接进自己的项目，可以照这个顺序做：

1. 引用 `CodeSys_OPCUA_XmlParser.UI`
2. 在宿主启动时创建或获取一个 `DocumentSession`
3. 定义一个实现了 `IDocumentSessionProvider` 的配置类
4. 在要编辑的字符串属性上挂 `UITypeEditor`
5. 在编辑器回调里只接受叶子节点，并把 `SelectionContext.Node.FullPath` 写回属性

## 注意

- 编辑器界面本身不会主动重复加载 XML；优先传 `DocumentSession`
- 如果宿主没有传会话，UI 层会走缓存兜底
- 只有叶子节点会回传结果，非叶子节点只用于继续浏览
