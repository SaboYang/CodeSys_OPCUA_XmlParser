using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Linq;

namespace CodeSys_OPCUA_XmlParser.Core;

/// <summary>
/// 配置符号配置文件的解析参数。
/// </summary>
public sealed class SymbolConfigurationParserOptions
{
    /// <summary>
    /// 默认 OPC UA 命名空间。
    /// </summary>
    public const string DefaultXmlNamespaceUri = "http://www.3s-software.com/schemas/Symbolconfiguration.xsd";

    /// <summary>
    /// 默认根节点路径前缀。
    /// </summary>
    public const string DefaultRootNodePrefix = "ns=4;s=|var|Inovance-ARM-Linux.";

    /// <summary>
    /// 获取默认解析参数。
    /// </summary>
    public static SymbolConfigurationParserOptions Default { get; } = new SymbolConfigurationParserOptions();

    /// <summary>
    /// 获取或设置 XML 命名空间 URI。
    /// </summary>
    public string XmlNamespaceUri { get; set; } = DefaultXmlNamespaceUri;

    /// <summary>
    /// 获取或设置根节点路径前缀。
    /// </summary>
    public string RootNodePrefix { get; set; } = DefaultRootNodePrefix;

    /// <summary>
    /// 鑾峰彇鎴栬缃被鍨嬬粨鏋勬爲鐨勮В鏋愬櫒銆?
    /// </summary>
    public IList<ITypeDefinitionElementParser> TypeDefinitionParsers { get; } =
        new List<ITypeDefinitionElementParser>(TypeDefinitionParserRegistry.Default.Parsers);
}

/// <summary>
/// 解析 CODESYS / OPC 符号配置 XML。
/// </summary>
public static class SymbolConfigurationParser
{
    /// <summary>
    /// 使用默认参数解析符号配置文件。
    /// </summary>
    /// <param name="xmlPath">XML 文件路径。</param>
    /// <returns>解析后的文档模型。</returns>
    /// <exception cref="ArgumentNullException">xmlPath 为空。</exception>
    /// <exception cref="FileNotFoundException">文件不存在。</exception>
    /// <exception cref="InvalidDataException">XML 结构不符合预期。</exception>
    public static SymbolConfigurationDocument Parse(string xmlPath)
    {
        return Parse(xmlPath, SymbolConfigurationParserOptions.Default);
    }

    /// <summary>
    /// 按指定参数解析符号配置文件。
    /// </summary>
    /// <param name="xmlPath">XML 文件路径。</param>
    /// <param name="options">解析参数。</param>
    /// <returns>解析后的文档模型。</returns>
    /// <exception cref="ArgumentNullException">xmlPath 为空。</exception>
    /// <exception cref="FileNotFoundException">文件不存在。</exception>
    /// <exception cref="InvalidDataException">XML 结构不符合预期。</exception>
    public static SymbolConfigurationDocument Parse(string xmlPath, SymbolConfigurationParserOptions? options)
    {
        if (xmlPath is null)
        {
            throw new ArgumentNullException(nameof(xmlPath));
        }

        if (!File.Exists(xmlPath))
        {
            throw new FileNotFoundException("符号配置文件不存在。", xmlPath);
        }

        options ??= SymbolConfigurationParserOptions.Default;

        XNamespace ns = string.IsNullOrWhiteSpace(options.XmlNamespaceUri)
            ? SymbolConfigurationParserOptions.DefaultXmlNamespaceUri
            : options.XmlNamespaceUri;

        XDocument xdoc = XDocument.Load(xmlPath, LoadOptions.None);
        XElement? root = xdoc.Root;
        if (root is null || root.Name != ns + "Symbolconfiguration")
        {
            throw new InvalidDataException("根节点不是 Symbolconfiguration。");
        }

        SymbolConfigurationDocument document = new SymbolConfigurationDocument();
        ParseHeader(root, document, ns);
        ParseTypeList(root, document, ns, options.TypeDefinitionParsers);
        ParseNodeList(root, document, ns, options.RootNodePrefix);
        return document;
    }

    private static void ParseHeader(XElement root, SymbolConfigurationDocument document, XNamespace ns)
    {
        XElement? header = root.Element(ns + "Header");
        if (header is null)
        {
            return;
        }

        document.Version = GetElementValue(header, ns, "Version");

        XElement? projectInfo = header.Element(ns + "ProjectInfo");
        if (projectInfo is not null)
        {
            document.ProjectName = GetAttr(projectInfo, "name");
            document.DeviceName = GetAttr(projectInfo, "devicename");
            document.ApplicationName = GetAttr(projectInfo, "appname");
        }

        XElement? symbolConfigObject = header.Element(ns + "SymbolConfigObject");
        if (symbolConfigObject is not null)
        {
            document.RuntimeId = GetAttr(symbolConfigObject, "runtimeid");
            document.LibVersion = GetAttr(symbolConfigObject, "libversion");
            document.Compiler = GetAttr(symbolConfigObject, "compiler");
        }
    }

    private static void ParseTypeList(
        XElement root,
        SymbolConfigurationDocument document,
        XNamespace ns,
        IList<ITypeDefinitionElementParser> parsers)
    {
        XElement? typeList = root.Element(ns + "TypeList");
        if (typeList is null)
        {
            return;
        }

        foreach (XElement element in typeList.Elements())
        {
            foreach (ITypeDefinitionElementParser parser in parsers)
            {
                if (!parser.CanParse(element))
                {
                    continue;
                }

                parser.Parse(element, ns, document);
                break;
            }
        }
    }

    private static void ParseTypeSimple(XElement element, SymbolConfigurationDocument document)
    {
        TypeSimpleDefinition type = new TypeSimpleDefinition
        {
            Name = GetAttr(element, "name"),
            IecName = GetAttr(element, "iecname"),
            TypeClass = GetAttr(element, "typeclass"),
            AliasedType = GetAttr(element, "aliasedtype"),
            AliasedIecName = GetAttr(element, "aliasediecname")
        };

        document.Types[type.Name] = type;
    }

    private static void ParseTypeArray(XElement element, SymbolConfigurationDocument document, XNamespace ns)
    {
        TypeArrayDefinition type = new TypeArrayDefinition
        {
            Name = GetAttr(element, "name"),
            IecName = GetAttr(element, "iecname"),
            TypeClass = GetAttr(element, "typeclass"),
            BaseType = GetAttr(element, "basetype")
        };

        XElement? dim = element.Element(ns + "ArrayDim");
        if (dim is not null)
        {
            type.MinRange = ParseInt(GetAttr(dim, "minrange"));
            type.MaxRange = ParseInt(GetAttr(dim, "maxrange"));
        }

        document.Types[type.Name] = type;
    }

    private static void ParseTypeUserDef(XElement element, SymbolConfigurationDocument document, XNamespace ns)
    {
        TypeUserDefDefinition type = new TypeUserDefDefinition
        {
            Name = GetAttr(element, "name"),
            IecName = GetAttr(element, "iecname"),
            TypeClass = GetAttr(element, "typeclass"),
            PouClass = GetAttr(element, "pouclass")
        };

        foreach (XElement child in element.Elements(ns + "UserDefElement"))
        {
            type.Elements.Add(new UserDefElement
            {
                IecName = GetAttr(child, "iecname"),
                Type = GetAttr(child, "type"),
                VarType = GetAttr(child, "vartype"),
                ByteOffset = ParseInt(GetAttr(child, "byteoffset"))
            });
        }

        document.Types[type.Name] = type;
    }

    private static void ParseNodeList(XElement root, SymbolConfigurationDocument document, XNamespace ns, string rootPrefix)
    {
        XElement? nodeList = root.Element(ns + "NodeList");
        if (nodeList is null)
        {
            return;
        }

        foreach (XElement node in nodeList.Elements(ns + "Node"))
        {
            document.RootNodes.Add(ParseNode(node, rootPrefix, true, ns));
        }
    }

    private static NodeDefinition ParseNode(XElement nodeElement, string rootPrefix, bool isRoot, XNamespace ns)
    {
        NodeDefinition node = new NodeDefinition
        {
            Name = isRoot ? ComposeRootName(rootPrefix, GetAttr(nodeElement, "name")) : GetAttr(nodeElement, "name"),
            Type = GetAttr(nodeElement, "type"),
            Access = GetAttr(nodeElement, "access"),
            DirectAddress = GetAttr(nodeElement, "directaddress")
        };

        foreach (XElement child in nodeElement.Elements(ns + "Node"))
        {
            node.Children.Add(ParseNode(child, rootPrefix, false, ns));
        }

        return node;
    }

    private static string ComposeRootName(string rootPrefix, string name)
    {
        return string.IsNullOrWhiteSpace(rootPrefix) ? name : rootPrefix + name;
    }

    private static string GetAttr(XElement element, string name)
    {
        XAttribute? attr = element.Attribute(name);
        return attr is null ? string.Empty : attr.Value;
    }

    private static string GetElementValue(XElement element, XNamespace ns, string localName)
    {
        XElement? child = element.Element(ns + localName);
        return child is null ? string.Empty : child.Value;
    }

    private static int ParseInt(string value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : 0;
    }
}

/// <summary>
/// 导出符号配置树为文本或 Markdown。
/// </summary>
public static class SymbolTreeExporter
{
    /// <summary>
    /// 导出纯文本树。
    /// </summary>
    /// <param name="document">文档模型。</param>
    /// <returns>可枚举的文本行。</returns>
    public static IEnumerable<string> ExportText(SymbolConfigurationDocument document)
    {
        return Export(document, includeHeading: false);
    }

    /// <summary>
    /// 导出 Markdown 树。
    /// </summary>
    /// <param name="document">文档模型。</param>
    /// <returns>可枚举的 Markdown 行。</returns>
    public static IEnumerable<string> ExportMarkdown(SymbolConfigurationDocument document)
    {
        return Export(document, includeHeading: true);
    }

    private static IEnumerable<string> Export(SymbolConfigurationDocument document, bool includeHeading)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        if (includeHeading)
        {
            yield return "# " + document.ProjectName;
            yield return "Version: " + document.Version;
            yield return "Device: " + document.DeviceName;
            yield return "Application: " + document.ApplicationName;
            yield return "RuntimeId: " + document.RuntimeId;
            yield return "LibVersion: " + document.LibVersion;
            yield return string.Empty;
        }

        foreach (NodeDefinition root in document.RootNodes)
        {
            foreach (string line in ExpandNode(root, document, 0))
            {
                yield return line;
            }
        }
    }

    private static IEnumerable<string> ExpandNode(NodeDefinition node, SymbolConfigurationDocument document, int depth)
    {
        string indent = new string(' ', depth * 2);

        if (node.Children.Count > 0 && string.IsNullOrWhiteSpace(node.Type))
        {
            yield return indent + "- " + node.Name;

            foreach (NodeDefinition child in node.Children)
            {
                foreach (string line in ExpandNode(child, document, depth + 1))
                {
                    yield return line;
                }
            }

            yield break;
        }

        if (!string.IsNullOrWhiteSpace(node.Type))
        {
            foreach (string line in ExpandByType(node.Name, node.Type, document, depth, new HashSet<string>(StringComparer.Ordinal)))
            {
                yield return line;
            }

            yield break;
        }

        yield return indent + "- " + node.Name;
    }

    private static IEnumerable<string> ExpandByType(
        string path,
        string typeName,
        SymbolConfigurationDocument document,
        int depth,
        HashSet<string> activeTypes)
    {
        ITypeDefinition? type = ResolveType(document, typeName);
        string indent = new string(' ', depth * 2);

        if (type is null)
        {
            yield return indent + "- " + path;
            yield break;
        }

        if (!activeTypes.Add(typeName))
        {
            yield return indent + "- " + path;
            yield break;
        }

        try
        {
            if (type is TypeSimpleDefinition)
            {
                yield return indent + "- " + path;
                yield break;
            }

            if (type is TypeArrayDefinition arrayType)
            {
                yield return indent + "- " + path;

                for (int index = arrayType.MinRange; index <= arrayType.MaxRange; index++)
                {
                    string itemPath = path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                    foreach (string line in ExpandByType(itemPath, arrayType.BaseType, document, depth + 1, activeTypes))
                    {
                        yield return line;
                    }
                }

                yield break;
            }

            if (type is TypeUserDefDefinition userDef)
            {
                yield return indent + "- " + path;

                foreach (UserDefElement field in userDef.Elements)
                {
                    string fieldPath = path + "." + field.IecName;
                    foreach (string line in ExpandByType(fieldPath, field.Type, document, depth + 1, activeTypes))
                    {
                        yield return line;
                    }
                }

                yield break;
            }

            yield return indent + "- " + path;
        }
        finally
        {
            activeTypes.Remove(typeName);
        }
    }

    private static ITypeDefinition? ResolveType(SymbolConfigurationDocument document, string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return null;
        }

        return document.Types.TryGetValue(typeName, out ITypeDefinition? type) ? type : null;
    }
}

/// <summary>
/// 解析后的符号配置文档。
/// </summary>
public sealed class SymbolConfigurationDocument
{
    /// <summary>版本号。</summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>工程名称。</summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>设备名称。</summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>应用名称。</summary>
    public string ApplicationName { get; set; } = string.Empty;

    /// <summary>运行时 ID。</summary>
    public string RuntimeId { get; set; } = string.Empty;

    /// <summary>库版本。</summary>
    public string LibVersion { get; set; } = string.Empty;

    /// <summary>编译器信息。</summary>
    public string Compiler { get; set; } = string.Empty;

    /// <summary>类型定义表。</summary>
    public Dictionary<string, ITypeDefinition> Types { get; } = new Dictionary<string, ITypeDefinition>(StringComparer.Ordinal);

    /// <summary>根节点列表。</summary>
    public List<NodeDefinition> RootNodes { get; } = new List<NodeDefinition>();
}

/// <summary>
/// 类型定义公共接口。
/// </summary>
public interface ITypeDefinition
{
    /// <summary>类型名称。</summary>
    string Name { get; set; }

    /// <summary>IEC 名称。</summary>
    string IecName { get; set; }

    /// <summary>类型类别。</summary>
    string TypeClass { get; set; }
}

/// <summary>
/// 简单类型定义。
/// </summary>
public sealed class TypeSimpleDefinition : ITypeDefinition
{
    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public string IecName { get; set; } = string.Empty;

    /// <inheritdoc />
    public string TypeClass { get; set; } = string.Empty;

    /// <summary>别名类型名称。</summary>
    public string AliasedType { get; set; } = string.Empty;

    /// <summary>别名 IEC 名称。</summary>
    public string AliasedIecName { get; set; } = string.Empty;
}

/// <summary>
/// 数组类型定义。
/// </summary>
public sealed class TypeArrayDefinition : ITypeDefinition
{
    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public string IecName { get; set; } = string.Empty;

    /// <inheritdoc />
    public string TypeClass { get; set; } = string.Empty;

    /// <summary>数组元素基础类型。</summary>
    public string BaseType { get; set; } = string.Empty;

    /// <summary>数组下界。</summary>
    public int MinRange { get; set; }

    /// <summary>数组上界。</summary>
    public int MaxRange { get; set; }
}

/// <summary>
/// 用户自定义结构体类型定义。
/// </summary>
public sealed class TypeUserDefDefinition : ITypeDefinition
{
    /// <inheritdoc />
    public string Name { get; set; } = string.Empty;

    /// <inheritdoc />
    public string IecName { get; set; } = string.Empty;

    /// <inheritdoc />
    public string TypeClass { get; set; } = string.Empty;

    /// <summary>POU 分类。</summary>
    public string PouClass { get; set; } = string.Empty;

    /// <summary>结构体字段列表。</summary>
    public List<UserDefElement> Elements { get; } = new List<UserDefElement>();
}

/// <summary>
/// 结构体字段定义。
/// </summary>
public sealed class UserDefElement
{
    /// <summary>字段 IEC 名称。</summary>
    public string IecName { get; set; } = string.Empty;

    /// <summary>字段类型。</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>变量类别。</summary>
    public string VarType { get; set; } = string.Empty;

    /// <summary>字节偏移。</summary>
    public int ByteOffset { get; set; }
}

/// <summary>
/// 树节点定义。
/// </summary>
public sealed class NodeDefinition
{
    /// <summary>节点名称。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>节点类型名称。</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>访问权限。</summary>
    public string Access { get; set; } = string.Empty;

    /// <summary>直接地址。</summary>
    public string DirectAddress { get; set; } = string.Empty;

    /// <summary>子节点列表。</summary>
    public List<NodeDefinition> Children { get; } = new List<NodeDefinition>();
}
