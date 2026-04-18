using System;
using System.Collections.Generic;
using System.Globalization;

namespace CodeSys_OPCUA_XmlParser.Core;

/// <summary>
/// 树构建扩展规则。
/// </summary>
public interface IDeviceTreeExpansionRule
{
    /// <summary>
    /// 判断是否由当前规则处理指定节点。
    /// </summary>
    /// <param name="node">源节点。</param>
    /// <param name="resolvedType">已解析的类型。</param>
    /// <returns>支持则返回 <c>true</c>。</returns>
    bool CanExpand(NodeDefinition node, ITypeDefinition? resolvedType);

    /// <summary>
    /// 展开当前节点的子节点。
    /// </summary>
    /// <param name="context">构建上下文。</param>
    /// <param name="parent">目标父节点。</param>
    /// <param name="node">源节点。</param>
    /// <param name="resolvedType">已解析的类型。</param>
    /// <param name="currentPath">当前完整路径。</param>
    /// <param name="activeTypes">循环检测集合。</param>
    void Expand(
        DeviceTreeBuildContext context,
        DeviceTreeNodeModel parent,
        NodeDefinition node,
        ITypeDefinition? resolvedType,
        string currentPath,
        HashSet<string> activeTypes);
}

/// <summary>
/// 树构建参数。
/// </summary>
public sealed class DeviceTreeBuildOptions
{
    /// <summary>
    /// 创建默认构建参数。
    /// </summary>
    public DeviceTreeBuildOptions()
        : this(new IDeviceTreeExpansionRule[]
        {
            new ArrayNodeExpansionRule(),
            new UserDefinedNodeExpansionRule(),
            new GroupNodeExpansionRule()
        })
    {
    }

    /// <summary>
    /// 创建构建参数。
    /// </summary>
    /// <param name="expansionRules">展开规则集合。</param>
    /// <exception cref="ArgumentNullException">expansionRules 为 <c>null</c>。</exception>
    public DeviceTreeBuildOptions(IEnumerable<IDeviceTreeExpansionRule> expansionRules)
    {
        if (expansionRules is null)
        {
            throw new ArgumentNullException(nameof(expansionRules));
        }

        ExpansionRules = new List<IDeviceTreeExpansionRule>(expansionRules);
    }

    /// <summary>
    /// 获取默认构建参数。
    /// </summary>
    public static DeviceTreeBuildOptions Default { get; } = new DeviceTreeBuildOptions();

    /// <summary>
    /// 获取可用展开规则。
    /// </summary>
    public IList<IDeviceTreeExpansionRule> ExpansionRules { get; }
}

/// <summary>
/// 树构建上下文。
/// </summary>
public sealed class DeviceTreeBuildContext
{
    /// <summary>
    /// 创建上下文。
    /// </summary>
    /// <param name="document">源文档。</param>
    /// <param name="options">构建参数。</param>
    /// <exception cref="ArgumentNullException">document 或 options 为 <c>null</c>。</exception>
    public DeviceTreeBuildContext(SymbolConfigurationDocument document, DeviceTreeBuildOptions options)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
        Options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// 获取源文档。
    /// </summary>
    public SymbolConfigurationDocument Document { get; }

    /// <summary>
    /// 获取构建参数。
    /// </summary>
    public DeviceTreeBuildOptions Options { get; }

    /// <summary>
    /// 解析类型名称。
    /// </summary>
    /// <param name="typeName">类型名称。</param>
    /// <returns>已解析类型；无法解析时返回 <c>null</c>。</returns>
    public ITypeDefinition? ResolveType(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
        {
            return null;
        }

        return Document.Types.TryGetValue(typeName, out ITypeDefinition? type) ? type : null;
    }

    /// <summary>
    /// 递归构建节点。
    /// </summary>
    /// <param name="node">源节点。</param>
    /// <param name="parentPath">父路径。</param>
    /// <param name="activeTypes">循环检测集合。</param>
    /// <returns>构建后的节点模型。</returns>
    public DeviceTreeNodeModel BuildNode(NodeDefinition node, string parentPath, HashSet<string> activeTypes)
    {
        return DeviceTreeBuildPipeline.BuildNode(node, parentPath, this, activeTypes);
    }
}

internal static class DeviceTreeBuildPipeline
{
    public static List<DeviceTreeNodeModel> Build(SymbolConfigurationDocument document, DeviceTreeBuildOptions options)
    {
        DeviceTreeBuildContext context = new DeviceTreeBuildContext(document, options);
        List<DeviceTreeNodeModel> roots = new List<DeviceTreeNodeModel>();
        foreach (NodeDefinition rootNode in document.RootNodes)
        {
            roots.Add(BuildNode(rootNode, string.Empty, context, new HashSet<string>(StringComparer.Ordinal)));
        }

        return roots;
    }

    internal static DeviceTreeNodeModel BuildNode(
        NodeDefinition node,
        string parentPath,
        DeviceTreeBuildContext context,
        HashSet<string> activeTypes)
    {
        string currentPath = string.IsNullOrEmpty(parentPath) ? node.Name : parentPath + "." + node.Name;
        ITypeDefinition? resolved = context.ResolveType(node.Type);

        DeviceTreeNodeModel model = DeviceTreeNodeFactory.Create(
            node.Name,
            currentPath,
            node.Type,
            resolved,
            node.Children.Count > 0 && string.IsNullOrWhiteSpace(node.Type));
        model.Access = node.Access;
        model.DirectAddress = node.DirectAddress;

        foreach (IDeviceTreeExpansionRule rule in context.Options.ExpansionRules)
        {
            if (!rule.CanExpand(node, resolved))
            {
                continue;
            }

            rule.Expand(context, model, node, resolved, currentPath, activeTypes);
            return model;
        }

        if (node.Children.Count > 0 && string.IsNullOrWhiteSpace(node.Type))
        {
            foreach (NodeDefinition child in node.Children)
            {
                model.Children.Add(BuildNode(child, currentPath, context, activeTypes));
            }
        }

        return model;
    }
}

/// <summary>
/// 数组节点展开规则。
/// </summary>
public sealed class ArrayNodeExpansionRule : IDeviceTreeExpansionRule
{
    /// <inheritdoc />
    public bool CanExpand(NodeDefinition node, ITypeDefinition? resolvedType)
    {
        return resolvedType is TypeArrayDefinition;
    }

    /// <inheritdoc />
    public void Expand(
        DeviceTreeBuildContext context,
        DeviceTreeNodeModel parent,
        NodeDefinition node,
        ITypeDefinition? resolvedType,
        string currentPath,
        HashSet<string> activeTypes)
    {
        if (resolvedType is not TypeArrayDefinition arrayType)
        {
            return;
        }

        for (int index = arrayType.MinRange; index <= arrayType.MaxRange; index++)
        {
            string elementName = parent.Name + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
            string elementPath = currentPath + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
            ITypeDefinition? elementType = context.ResolveType(arrayType.BaseType);

            DeviceTreeNodeModel elementNode = DeviceTreeNodeFactory.Create(
                elementName,
                elementPath,
                arrayType.BaseType,
                elementType);
            parent.Children.Add(elementNode);

            if (elementType is TypeArrayDefinition nestedArray)
            {
                if (!activeTypes.Add(arrayType.BaseType))
                {
                    continue;
                }

                try
                {
                    ExpandNestedArray(context, elementNode, elementPath, nestedArray, activeTypes);
                }
                finally
                {
                    activeTypes.Remove(arrayType.BaseType);
                }

                continue;
            }

            if (elementType is TypeUserDefDefinition nestedUserDef
                && !string.IsNullOrEmpty(nestedUserDef.PouClass)
                && nestedUserDef.TypeClass == "Userdef")
            {
                try
                {
                    ExpandNestedUserDef(context, elementNode, elementPath, nestedUserDef, activeTypes);
                }
                finally
                {
                    activeTypes.Remove(arrayType.BaseType);
                }
            }
        }
    }

    private static void ExpandNestedArray(
        DeviceTreeBuildContext context,
        DeviceTreeNodeModel parent,
        string currentPath,
        TypeArrayDefinition nestedArray,
        HashSet<string> activeTypes)
    {
        new ArrayNodeExpansionRule().Expand(context, parent, new NodeDefinition(), nestedArray, currentPath, activeTypes);
    }

    private static void ExpandNestedUserDef(
        DeviceTreeBuildContext context,
        DeviceTreeNodeModel parent,
        string currentPath,
        TypeUserDefDefinition nestedUserDef,
        HashSet<string> activeTypes)
    {
        new UserDefinedNodeExpansionRule().Expand(context, parent, new NodeDefinition(), nestedUserDef, currentPath, activeTypes);
    }
}

/// <summary>
/// 结构体节点展开规则。
/// </summary>
public sealed class UserDefinedNodeExpansionRule : IDeviceTreeExpansionRule
{
    /// <inheritdoc />
    public bool CanExpand(NodeDefinition node, ITypeDefinition? resolvedType)
    {
        return resolvedType is TypeUserDefDefinition;
    }

    /// <inheritdoc />
    public void Expand(
        DeviceTreeBuildContext context,
        DeviceTreeNodeModel parent,
        NodeDefinition node,
        ITypeDefinition? resolvedType,
        string currentPath,
        HashSet<string> activeTypes)
    {
        if (resolvedType is not TypeUserDefDefinition userDef || string.IsNullOrEmpty(userDef.PouClass))
        {
            return;
        }

        foreach (UserDefElement field in userDef.Elements)
        {
            string fieldPath = currentPath + "." + field.IecName;
            ITypeDefinition? fieldType = context.ResolveType(field.Type);

            DeviceTreeNodeModel fieldNode = DeviceTreeNodeFactory.Create(
                field.IecName,
                fieldPath,
                field.Type,
                fieldType);
            parent.Children.Add(fieldNode);

            if (fieldType is TypeArrayDefinition nestedArray)
            {
                new ArrayNodeExpansionRule().Expand(context, fieldNode, new NodeDefinition(), nestedArray, fieldPath, activeTypes);
                continue;
            }

            if (fieldType is TypeUserDefDefinition nestedUserDef)
            {
                Expand(context, fieldNode, node, nestedUserDef, fieldPath, activeTypes);
            }
        }
    }
}

/// <summary>
/// 普通分组节点展开规则。
/// </summary>
public sealed class GroupNodeExpansionRule : IDeviceTreeExpansionRule
{
    /// <inheritdoc />
    public bool CanExpand(NodeDefinition node, ITypeDefinition? resolvedType)
    {
        return node.Children.Count > 0 && string.IsNullOrWhiteSpace(node.Type) && resolvedType is null;
    }

    /// <inheritdoc />
    public void Expand(
        DeviceTreeBuildContext context,
        DeviceTreeNodeModel parent,
        NodeDefinition node,
        ITypeDefinition? resolvedType,
        string currentPath,
        HashSet<string> activeTypes)
    {
        foreach (NodeDefinition child in node.Children)
        {
            parent.Children.Add(context.BuildNode(child, currentPath, activeTypes));
        }
    }
}

internal static class DeviceTreeNodeFactory
{
    public static DeviceTreeNodeModel Create(
        string name,
        string fullPath,
        string rawTypeName,
        ITypeDefinition? resolvedType,
        bool isGroup = false)
    {
        return new DeviceTreeNodeModel
        {
            Name = name,
            DisplayText = name,
            FullPath = fullPath,
            RawTypeName = rawTypeName,
            ResolvedTypeText = DeviceTreeNodeTextFormatter.GetResolvedTypeText(resolvedType, rawTypeName),
            NodeKind = isGroup ? "Group" : DeviceTreeNodeTextFormatter.GetKindText(resolvedType, rawTypeName)
        };
    }
}

internal static class DeviceTreeNodeTextFormatter
{
    public static string GetResolvedTypeText(ITypeDefinition? type, string fallback)
    {
        if (type is TypeArrayDefinition arrayType)
        {
            return arrayType.IecName;
        }

        if (type is TypeUserDefDefinition userDef)
        {
            return userDef.IecName;
        }

        if (type is TypeSimpleDefinition simple)
        {
            return string.IsNullOrWhiteSpace(simple.AliasedIecName) ? simple.IecName : simple.AliasedIecName;
        }

        return fallback;
    }

    public static string GetKindText(ITypeDefinition? type, string fallback)
    {
        if (type is TypeArrayDefinition)
        {
            return "Array";
        }

        if (type is TypeUserDefDefinition)
        {
            return "Userdef";
        }

        if (type is TypeSimpleDefinition)
        {
            return "Simple";
        }

        return string.IsNullOrWhiteSpace(fallback) ? "Unknown" : fallback;
    }
}
