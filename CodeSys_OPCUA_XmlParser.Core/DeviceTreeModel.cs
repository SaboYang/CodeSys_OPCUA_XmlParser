using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CodeSys_OPCUA_XmlParser.Core;

/// <summary>
/// 解析后用于 UI 展示的树节点模型。
/// </summary>
public sealed class DeviceTreeNodeModel
{
    /// <summary>节点名称。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>显示文本。</summary>
    public string DisplayText { get; set; } = string.Empty;

    /// <summary>完整路径。</summary>
    public string FullPath { get; set; } = string.Empty;

    /// <summary>原始类型名。</summary>
    public string RawTypeName { get; set; } = string.Empty;

    /// <summary>解析后的 IEC 类型文本。</summary>
    public string ResolvedTypeText { get; set; } = string.Empty;

    /// <summary>节点类别。</summary>
    public string NodeKind { get; set; } = string.Empty;

    /// <summary>访问权限。</summary>
    public string Access { get; set; } = string.Empty;

    /// <summary>直接地址。</summary>
    public string DirectAddress { get; set; } = string.Empty;

    /// <summary>子节点集合。</summary>
    public List<DeviceTreeNodeModel> Children { get; } = new List<DeviceTreeNodeModel>();

    /// <summary>获取节点是否为叶子节点。</summary>
    public bool IsLeaf => Children.Count == 0;
}

/// <summary>
/// 将符号配置文档展开为可浏览的树模型。
/// </summary>
public static class DeviceTreeBuilder
{
    /// <summary>
    /// 从文档生成树形模型。
    /// </summary>
    /// <param name="document">符号配置文档。</param>
    /// <returns>根节点列表。</returns>
    /// <exception cref="ArgumentNullException">document 为空。</exception>
    public static List<DeviceTreeNodeModel> Build(SymbolConfigurationDocument document)
    {
        return Build(document, DeviceTreeBuildOptions.Default);
    }

    /// <summary>
    /// 从文档生成树形模型。
    /// </summary>
    /// <param name="document">符号配置文档。</param>
    /// <param name="options">树构建参数。</param>
    /// <returns>根节点列表。</returns>
    /// <exception cref="ArgumentNullException">document 为 <c>null</c>。</exception>
    public static List<DeviceTreeNodeModel> Build(SymbolConfigurationDocument document, DeviceTreeBuildOptions? options)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        options ??= DeviceTreeBuildOptions.Default;
        return DeviceTreeBuildPipeline.Build(document, options);
    }

    private static DeviceTreeNodeModel BuildNode(
        NodeDefinition node,
        string parentPath,
        SymbolConfigurationDocument document,
        HashSet<string> activeTypes)
    {
        string currentPath = string.IsNullOrEmpty(parentPath) ? node.Name : parentPath + "." + node.Name;
        ITypeDefinition? resolved = ResolveType(document, node.Type);

        DeviceTreeNodeModel model = new DeviceTreeNodeModel
        {
            Name = node.Name,
            DisplayText = node.Name,
            FullPath = currentPath,
            RawTypeName = node.Type,
            ResolvedTypeText = GetResolvedTypeText(resolved, node.Type),
            NodeKind = node.Children.Count > 0 && string.IsNullOrWhiteSpace(node.Type)
                ? "Group"
                : GetKindText(resolved, node.Type),
            Access = node.Access,
            DirectAddress = node.DirectAddress
        };

        if (resolved is TypeArrayDefinition arrayType)
        {
            ExpandArray(model, currentPath, arrayType, document, activeTypes);
            return model;
        }

        if (resolved is TypeUserDefDefinition userDef)
        {
            ExpandUserDef(model, currentPath, userDef, document, activeTypes);
            return model;
        }

        if (node.Children.Count > 0 && string.IsNullOrWhiteSpace(node.Type))
        {
            foreach (NodeDefinition child in node.Children)
            {
                model.Children.Add(BuildNode(child, currentPath, document, activeTypes));
            }
        }

        return model;
    }

    private static void ExpandArray(
        DeviceTreeNodeModel parent,
        string currentPath,
        TypeArrayDefinition arrayType,
        SymbolConfigurationDocument document,
        HashSet<string> activeTypes)
    {
        for (int index = arrayType.MinRange; index <= arrayType.MaxRange; index++)
        {
            string elementName = parent.Name + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
            string elementPath = currentPath + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";

            ITypeDefinition? elementType = ResolveType(document, arrayType.BaseType);
            DeviceTreeNodeModel elementNode = new DeviceTreeNodeModel
            {
                Name = elementName,
                DisplayText = elementName,
                FullPath = elementPath,
                RawTypeName = arrayType.BaseType,
                ResolvedTypeText = GetResolvedTypeText(elementType, arrayType.BaseType),
                NodeKind = GetKindText(elementType, arrayType.BaseType)
            };

            parent.Children.Add(elementNode);

            if (elementType is TypeArrayDefinition nestedArray)
            {
                if (!activeTypes.Add(arrayType.BaseType))
                {
                    continue;
                }

                try
                {
                    ExpandArray(elementNode, elementPath, nestedArray, document, activeTypes);
                }
                finally
                {
                    activeTypes.Remove(arrayType.BaseType);
                }

                continue;
            }

            if (elementType is TypeUserDefDefinition nestedUserDef && (!string.IsNullOrEmpty(nestedUserDef.PouClass)) && nestedUserDef.TypeClass == "Userdef")
            {
                try
                {
                    ExpandUserDef(elementNode, elementPath, nestedUserDef, document, activeTypes);
                }
                finally
                {
                    activeTypes.Remove(arrayType.BaseType);
                }
            }
        }
    }

    private static void ExpandUserDef(
        DeviceTreeNodeModel parent,
        string currentPath,
        TypeUserDefDefinition userDef,
        SymbolConfigurationDocument document,
        HashSet<string> activeTypes)
    {
        if (string.IsNullOrEmpty(userDef.PouClass))
        {
            return;
        }

        try
        {
            foreach (UserDefElement field in userDef.Elements)
            {
                string fieldPath = currentPath + "." + field.IecName;
                ITypeDefinition? fieldType = ResolveType(document, field.Type);

                DeviceTreeNodeModel fieldNode = new DeviceTreeNodeModel
                {
                    Name = field.IecName,
                    DisplayText = field.IecName,
                    FullPath = fieldPath,
                    RawTypeName = field.Type,
                    ResolvedTypeText = GetResolvedTypeText(fieldType, field.Type),
                    NodeKind = GetKindText(fieldType, field.Type)
                };

                parent.Children.Add(fieldNode);

                if (fieldType is TypeArrayDefinition nestedArray)
                {
                    ExpandArray(fieldNode, fieldPath, nestedArray, document, activeTypes);
                    continue;
                }

                if (fieldType is TypeUserDefDefinition nestedUserDef)
                {
                    ExpandUserDef(fieldNode, fieldPath, nestedUserDef, document, activeTypes);
                }
            }
        }
        finally
        {
            activeTypes.Remove(userDef.Name);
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

    private static string GetResolvedTypeText(ITypeDefinition? type, string fallback)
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

    private static string GetKindText(ITypeDefinition? type, string fallback)
    {
        if (type is TypeArrayDefinition)
        {
            return "Array";
        }

        if (type is TypeUserDefDefinition userDef)
        {
            return userDef.PouClass;
        }

        if (type is TypeSimpleDefinition)
        {
            return "Simple";
        }

        return string.IsNullOrWhiteSpace(fallback) ? "Group" : "Unknown";
    }
}

/// <summary>
/// 提供树模型的缩进预览格式化。
/// </summary>
public static class DeviceTreePreviewFormatter
{
    /// <summary>
    /// 格式化树模型为预览文本。
    /// </summary>
    /// <param name="node">树节点。</param>
    /// <returns>格式化后的文本。</returns>
    /// <exception cref="ArgumentNullException">node 为空。</exception>
    public static string Format(DeviceTreeNodeModel node)
    {
        return Format(node, int.MaxValue);
    }

    /// <summary>
    /// 格式化树模型为浅层预览文本，只展开直接子节点。
    /// </summary>
    /// <param name="node">树节点。</param>
    /// <returns>格式化后的文本。</returns>
    /// <exception cref="ArgumentNullException">node 为空。</exception>
    public static string FormatShallow(DeviceTreeNodeModel node)
    {
        return Format(node, 1);
    }

    private static string Format(DeviceTreeNodeModel node, int maxDepth)
    {
        if (node is null)
        {
            throw new ArgumentNullException(nameof(node));
        }

        StringBuilder builder = new StringBuilder();
        Append(builder, node, 0, maxDepth);
        return builder.ToString();
    }

    private static void Append(StringBuilder builder, DeviceTreeNodeModel node, int depth, int maxDepth)
    {
        builder.Append(' ', depth * 2);
        builder.AppendLine(node.FullPath);
        if (depth >= maxDepth)
        {
            return;
        }

        foreach (DeviceTreeNodeModel child in node.Children)
        {
            Append(builder, child, depth + 1, maxDepth);
        }
    }
}
