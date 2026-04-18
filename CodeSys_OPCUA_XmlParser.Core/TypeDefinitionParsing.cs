using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

namespace CodeSys_OPCUA_XmlParser.Core;

/// <summary>
/// 解析 TypeList 中单个 XML 节点的扩展点。
/// </summary>
public interface ITypeDefinitionElementParser
{
    /// <summary>
    /// 判断解析器是否支持当前 XML 节点。
    /// </summary>
    /// <param name="element">待解析节点。</param>
    /// <returns>支持则返回 <c>true</c>。</returns>
    bool CanParse(XElement element);

    /// <summary>
    /// 将 XML 节点解析为类型定义并写入文档。
    /// </summary>
    /// <param name="element">待解析节点。</param>
    /// <param name="ns">XML 命名空间。</param>
    /// <param name="document">目标文档。</param>
    void Parse(XElement element, XNamespace ns, SymbolConfigurationDocument document);
}

/// <summary>
/// TypeList 解析器注册表。
/// </summary>
public sealed class TypeDefinitionParserRegistry
{
    private readonly List<ITypeDefinitionElementParser> _parsers;

    /// <summary>
    /// 创建注册表。
    /// </summary>
    /// <param name="parsers">解析器集合。</param>
    /// <exception cref="ArgumentNullException">parsers 为 <c>null</c>。</exception>
    public TypeDefinitionParserRegistry(IEnumerable<ITypeDefinitionElementParser> parsers)
    {
        if (parsers is null)
        {
            throw new ArgumentNullException(nameof(parsers));
        }

        _parsers = new List<ITypeDefinitionElementParser>(parsers);
    }

    /// <summary>
    /// 获取默认注册表。
    /// </summary>
    public static TypeDefinitionParserRegistry Default { get; } = new TypeDefinitionParserRegistry(
        new ITypeDefinitionElementParser[]
        {
            new TypeSimpleDefinitionParser(),
            new TypeArrayDefinitionParser(),
            new TypeUserDefDefinitionParser()
        });

    /// <summary>
    /// 获取可用解析器列表。
    /// </summary>
    public IReadOnlyList<ITypeDefinitionElementParser> Parsers => _parsers;

    /// <summary>
    /// 尝试解析指定 XML 节点。
    /// </summary>
    /// <param name="element">待解析节点。</param>
    /// <param name="ns">XML 命名空间。</param>
    /// <param name="document">目标文档。</param>
    /// <returns>解析成功返回 <c>true</c>，否则返回 <c>false</c>。</returns>
    public bool TryParse(XElement element, XNamespace ns, SymbolConfigurationDocument document)
    {
        foreach (ITypeDefinitionElementParser parser in _parsers)
        {
            if (!parser.CanParse(element))
            {
                continue;
            }

            parser.Parse(element, ns, document);
            return true;
        }

        return false;
    }
}

/// <summary>
/// TypeSimple 解析器。
/// </summary>
public sealed class TypeSimpleDefinitionParser : ITypeDefinitionElementParser
{
    /// <inheritdoc />
    public bool CanParse(XElement element)
    {
        return string.Equals(element.Name.LocalName, "TypeSimple", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public void Parse(XElement element, XNamespace ns, SymbolConfigurationDocument document)
    {
        TypeSimpleDefinition type = new TypeSimpleDefinition
        {
            Name = XmlElementReader.GetAttr(element, "name"),
            IecName = XmlElementReader.GetAttr(element, "iecname"),
            TypeClass = XmlElementReader.GetAttr(element, "typeclass"),
            AliasedType = XmlElementReader.GetAttr(element, "aliasedtype"),
            AliasedIecName = XmlElementReader.GetAttr(element, "aliasediecname")
        };

        document.Types[type.Name] = type;
    }
}

/// <summary>
/// TypeArray 解析器。
/// </summary>
public sealed class TypeArrayDefinitionParser : ITypeDefinitionElementParser
{
    /// <inheritdoc />
    public bool CanParse(XElement element)
    {
        return string.Equals(element.Name.LocalName, "TypeArray", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public void Parse(XElement element, XNamespace ns, SymbolConfigurationDocument document)
    {
        TypeArrayDefinition type = new TypeArrayDefinition
        {
            Name = XmlElementReader.GetAttr(element, "name"),
            IecName = XmlElementReader.GetAttr(element, "iecname"),
            TypeClass = XmlElementReader.GetAttr(element, "typeclass"),
            BaseType = XmlElementReader.GetAttr(element, "basetype")
        };

        XElement? dim = element.Element(ns + "ArrayDim");
        if (dim is not null)
        {
            type.MinRange = XmlElementReader.ParseInt(XmlElementReader.GetAttr(dim, "minrange"));
            type.MaxRange = XmlElementReader.ParseInt(XmlElementReader.GetAttr(dim, "maxrange"));
        }

        document.Types[type.Name] = type;
    }
}

/// <summary>
/// TypeUserDef 解析器。
/// </summary>
public sealed class TypeUserDefDefinitionParser : ITypeDefinitionElementParser
{
    /// <inheritdoc />
    public bool CanParse(XElement element)
    {
        return string.Equals(element.Name.LocalName, "TypeUserDef", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public void Parse(XElement element, XNamespace ns, SymbolConfigurationDocument document)
    {
        TypeUserDefDefinition type = new TypeUserDefDefinition
        {
            Name = XmlElementReader.GetAttr(element, "name"),
            IecName = XmlElementReader.GetAttr(element, "iecname"),
            TypeClass = XmlElementReader.GetAttr(element, "typeclass"),
            PouClass = XmlElementReader.GetAttr(element, "pouclass")
        };

        foreach (XElement child in element.Elements(ns + "UserDefElement"))
        {
            type.Elements.Add(new UserDefElement
            {
                IecName = XmlElementReader.GetAttr(child, "iecname"),
                Type = XmlElementReader.GetAttr(child, "type"),
                VarType = XmlElementReader.GetAttr(child, "vartype"),
                ByteOffset = XmlElementReader.ParseInt(XmlElementReader.GetAttr(child, "byteoffset"))
            });
        }

        document.Types[type.Name] = type;
    }
}

internal static class XmlElementReader
{
    public static string GetAttr(XElement element, string name)
    {
        XAttribute? attr = element.Attribute(name);
        return attr is null ? string.Empty : attr.Value;
    }

    public static string GetElementValue(XElement element, XNamespace ns, string localName)
    {
        XElement? child = element.Element(ns + localName);
        return child is null ? string.Empty : child.Value;
    }

    public static int ParseInt(string value)
    {
        return int.TryParse(value, out int number) ? number : 0;
    }
}
