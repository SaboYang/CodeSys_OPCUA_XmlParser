# CodeSys_OPCUA_XmlParser 总览

这个仓库拆成四个部分，职责分层如下：

- `CodeSys_OPCUA_XmlParser.Core`
  - 纯业务核心库
  - 负责解析 `.Device.xml`
  - 负责构建文档模型、树模型和导出能力
  - 不依赖 WinForms

- `CodeSys_OPCUA_XmlParser.UI`
  - WinForms 浏览器 UI
  - 负责树延迟加载、搜索、浅层预览、RootNodes 下钻
  - 负责 `DocumentSession` 复用、缓存兜底、节点选中回调
  - 提供 `BrowserForm.DocumentReloaded` 事件，供宿主监听重新加载完成

- `CodeSys_OPCUA_XmlParser.Demo`
  - UI 启动壳
  - 负责演示浏览器窗体如何启动
  - 负责演示如何订阅 `DocumentReloaded`
  - 适合直接打开看效果，不承担业务解析职责

- `CodeSys_OPCUA_XmlParser.PropertyGridHost`
  - `PropertyGrid` 宿主示例
  - 负责演示如何把浏览器窗体当作自定义编辑器使用
  - 负责演示 `SelectionContext` 和 `DocumentReloaded` 的宿主接法
  - 适合拿去直接照抄到自己的项目里

## 解决方案

根解决方案文件是：

- [CodeSys_OPCUA_XmlParser.sln](CodeSys_OPCUA_XmlParser.sln)

## 运行建议

### 1. 直接体验浏览器

把启动项目设为 `CodeSys_OPCUA_XmlParser.Demo`，然后运行。

### 2. 体验 PropertyGrid 编辑器

把启动项目设为 `CodeSys_OPCUA_XmlParser.PropertyGridHost`，然后运行。

### 3. 复用到自己的宿主项目

优先加载 `CodeSys_OPCUA_XmlParser.UI`，再按需要引入 `CodeSys_OPCUA_XmlParser.Core`。

## 关键对象

- `DocumentSession`
  - 宿主和 UI 共享的文档会话
  - 避免重复解析同一个 XML

- `DocumentCache`
  - 按 `路径 + 最后写入时间 + 文件长度` 复用会话
  - 降低重复打开同一文件的成本

- `SelectionContext`
  - 节点选中回调上下文
  - 包含 `Form`、`DeviceTreeNodeModel`、`IsLeaf`

- `DocumentSessionLoadedEventArgs`
  - 文档重新加载完成事件参数
  - `BrowserForm` 点击“加载”并成功刷新后触发

## 目录结构

```text
CodeSys_OPCUA_XmlParser/
  CodeSys_OPCUA_XmlParser.Core/
  CodeSys_OPCUA_XmlParser.UI/
  CodeSys_OPCUA_XmlParser.Demo/
  CodeSys_OPCUA_XmlParser.PropertyGridHost/
  CodeSys_OPCUA_XmlParser.sln
  README.md
```

## 现有文档

- [PropertyGrid 宿主说明](CodeSys_OPCUA_XmlParser.PropertyGridHost/README.md)

