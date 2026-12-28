// System.Xml.Linq in the native core (TO-DO "M6: Binder: XML Tree", the user's answer (b) to TO-DO "M6: Binder: XML and
// Compression"): the tree Roslyn's include expander and XmlUtilities load, copy, change and write, over the core's
// XmlReader. XDocument.Load of a reader and Parse, XElement.Parse, the nodes and attributes with their annotations (line
// info as .NET keeps it with LoadOptions.SetLineInfo), XName and XNamespace atomized (one object a name, kept for the
// program's life, as .NET keeps them), and ToString as .NET's XmlWriter writes a tree (NativeCore.XmlTreeWriter). A
// container owns its nodes and an element its attributes, so freeing the root frees the tree; a node removed is the
// caller's, and a node added that has a parent is copied, as .NET copies it.
#nullable enable

namespace System.Xml.Linq
{
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    [Flags]
    public enum LoadOptions { None = 0, PreserveWhitespace = 1, SetBaseUri = 2, SetLineInfo = 4 }

    [Flags]
    public enum SaveOptions { None = 0, DisableFormatting = 1, OmitDuplicateNamespaces = 2 }

    /// <summary>A namespace's name, atomized as .NET's: one object a name, kept for the program's life, so == compares them.</summary>
    public sealed class XNamespace
    {
        static Dictionary<string, XNamespace>? s_namespaces;
        readonly string _namespaceName;
        readonly Dictionary<string, XName> _names = new Dictionary<string, XName>();

        XNamespace(string namespaceName)
        {
            _namespaceName = namespaceName;
        }

        public string NamespaceName => _namespaceName;

        public static XNamespace None => Get("");

        public static XNamespace Xml => Get("http://www.w3.org/XML/1998/namespace");

        public static XNamespace Xmlns => Get("http://www.w3.org/2000/xmlns/");

        public static XNamespace Get(string namespaceName)
        {
            if (namespaceName == null) throw new ArgumentNullException(nameof(namespaceName));
            if (s_namespaces == null) { long outside = NativeCore.Lasting.Begin(); s_namespaces = new Dictionary<string, XNamespace>(); NativeCore.Lasting.End(outside); }
            if (!s_namespaces.TryGetValue(namespaceName, out var ns))
            {
                ns = new XNamespace(namespaceName);
                s_namespaces.Add(namespaceName, ns);
            }
            return ns;
        }

        /// <summary>The name of a local name in this namespace, which must be a name without a colon, as .NET checks it.</summary>
        public XName GetName(string localName)
        {
            if (localName == null) throw new ArgumentNullException(nameof(localName));
            if (!_names.TryGetValue(localName, out var name))
            {
                NativeCore.XmlTreeWriter.VerifyLocalName(localName);
                name = new XName(this, localName);
                _names.Add(localName, name);
            }
            return name;
        }

        public static implicit operator XNamespace(string namespaceName) => Get(namespaceName);

        public static XName operator +(XNamespace ns, string localName) => ns.GetName(localName);

        public static bool operator ==(XNamespace? left, XNamespace? right) => (object?)left == (object?)right;

        public static bool operator !=(XNamespace? left, XNamespace? right) => (object?)left != (object?)right;

        public override bool Equals(object? obj) => (object)this == obj;

        public override int GetHashCode() => _namespaceName.GetHashCode();

        public override string ToString() => _namespaceName;
    }

    /// <summary>An element's or an attribute's name, a local name in a namespace, atomized with its namespace.</summary>
    public sealed class XName : IEquatable<XName>
    {
        readonly XNamespace _ns;
        readonly string _localName;

        internal XName(XNamespace ns, string localName)
        {
            _ns = ns;
            _localName = localName;
        }

        public string LocalName => _localName;

        public XNamespace Namespace => _ns;

        public string NamespaceName => _ns.NamespaceName;

        /// <summary>The name of an expanded name: "{namespace}local", or a local name in no namespace.</summary>
        public static XName Get(string expandedName)
        {
            if (expandedName == null) throw new ArgumentNullException(nameof(expandedName));
            if (expandedName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(expandedName));
            if (expandedName[0] != '{') return XNamespace.None.GetName(expandedName);
            int end = expandedName.Length - 1;
            while (end > 0 && expandedName[end] != '}') end--;
            if (end <= 1 || end == expandedName.Length - 1) throw new ArgumentException("'" + expandedName + "' is an invalid expanded name.");
            return XNamespace.Get(expandedName.Substring(1, end - 1)).GetName(expandedName.Substring(end + 1));
        }

        public static XName Get(string localName, string namespaceName) => XNamespace.Get(namespaceName).GetName(localName);

        public static implicit operator XName(string expandedName) => Get(expandedName);

        public static bool operator ==(XName? left, XName? right) => (object?)left == (object?)right;

        public static bool operator !=(XName? left, XName? right) => (object?)left != (object?)right;

        public bool Equals(XName? other) => (object)this == other;

        public override bool Equals(object? obj) => (object)this == obj;

        public override int GetHashCode() => _localName.GetHashCode() ^ _ns.GetHashCode();

        public override string ToString() => _ns.NamespaceName.Length == 0 ? _localName : "{" + _ns.NamespaceName + "}" + _localName;
    }

    /// <summary>A node or an attribute: its parent, its node type, its annotations, and its line info when loaded with LoadOptions.SetLineInfo.</summary>
    public abstract class XObject : IXmlLineInfo
    {
        internal XContainer? _parent;
        List<object>? _annotations;

        private protected XObject() { }

        public XElement? Parent => _parent as XElement;

        public XDocument? Document
        {
            get
            {
                XObject n = this;
                while (n._parent != null) n = n._parent;
                return n as XDocument;
            }
        }

        public abstract XmlNodeType NodeType { get; }

        public string BaseUri => "";

        public void AddAnnotation(object annotation)
        {
            if (annotation == null) throw new ArgumentNullException(nameof(annotation));
            _annotations ??= new List<object>();
            _annotations.Add(annotation);
        }

        public T? Annotation<T>() where T : class
        {
            if (_annotations != null)
                for (int i = 0; i < _annotations.Count; i++)
                    if (_annotations[i] is T found) return found;
            return null;
        }

        public IEnumerable<T> Annotations<T>() where T : class
        {
            if (_annotations == null) yield break;
            for (int i = 0; i < _annotations.Count; i++)
                if (_annotations[i] is T found) yield return found;
        }

        public void RemoveAnnotations<T>() where T : class
        {
            if (_annotations == null) return;
            for (int i = _annotations.Count - 1; i >= 0; i--)
                if (_annotations[i] is T) _annotations.RemoveAt(i);
        }

        /// <summary>The line info .NET keeps as the first annotation of its kind, which copies of a node do not have.</summary>
        bool LineInfo(out int line, out int position)
        {
            if (_annotations != null)
                for (int i = 0; i < _annotations.Count; i++)
                    if (_annotations[i] is NativeCore.LineInfoAnnotation info)
                    {
                        line = info.LineNumber;
                        position = info.LinePosition;
                        return true;
                    }
            line = position = 0;
            return false;
        }

        bool IXmlLineInfo.HasLineInfo() => LineInfo(out _, out _);

        int IXmlLineInfo.LineNumber => LineInfo(out int line, out _) ? line : 0;

        int IXmlLineInfo.LinePosition => LineInfo(out _, out int position) ? position : 0;

        internal void SetLineInfo(int line, int position) => AddAnnotation(new NativeCore.LineInfoAnnotation(line, position));

        ~XObject()
        {
            Object.Free(_annotations);
        }
    }

    /// <summary>A node of a tree: its siblings, its removal, and its XML as .NET's XmlWriter writes it.</summary>
    public abstract class XNode : XObject
    {
        private protected XNode() { }

        public XNode? NextNode
        {
            get
            {
                if (_parent == null) return null;
                var nodes = _parent._nodes;
                int i = nodes.IndexOf(this);
                return i + 1 < nodes.Count ? nodes[i + 1] : null;
            }
        }

        public XNode? PreviousNode
        {
            get
            {
                if (_parent == null) return null;
                var nodes = _parent._nodes;
                int i = nodes.IndexOf(this);
                return i > 0 ? nodes[i - 1] : null;
            }
        }

        /// <summary>The node out of its parent, which no longer owns it.</summary>
        public void Remove()
        {
            if (_parent == null) throw new InvalidOperationException("The parent is missing.");
            _parent.RemoveNode(this);
        }

        public override string ToString() => ToString(SaveOptions.None);

        public string ToString(SaveOptions options)
        {
            var writer = new NativeCore.XmlTreeWriter((options & SaveOptions.DisableFormatting) == 0, this is XText);
            string text;
            try
            {
                if (this is XDocument document) writer.WriteContent(document);
                else writer.WriteNode(this);
                text = writer.ToString();
            }
            finally
            {
                Object.Free(writer);
            }
            return text;
        }

        internal abstract XNode CloneNode();
    }

    public class XText : XNode
    {
        internal string _text;

        public XText(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            _text = value;
        }

        public XText(XText other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            _text = other._text;
        }

        public override XmlNodeType NodeType => XmlNodeType.Text;

        public string Value
        {
            get => _text;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _text = value;
            }
        }

        internal override XNode CloneNode() => new XText(this);
    }

    public class XCData : XText
    {
        public XCData(string value) : base(value) { }

        public XCData(XCData other) : base(other) { }

        public override XmlNodeType NodeType => XmlNodeType.CDATA;

        internal override XNode CloneNode() => new XCData(this);
    }

    public class XComment : XNode
    {
        string _value;

        public XComment(string value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            _value = value;
        }

        public XComment(XComment other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            _value = other._value;
        }

        public override XmlNodeType NodeType => XmlNodeType.Comment;

        public string Value
        {
            get => _value;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _value = value;
            }
        }

        internal override XNode CloneNode() => new XComment(this);
    }

    public class XProcessingInstruction : XNode
    {
        string _target, _data;

        public XProcessingInstruction(string target, string data)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (data == null) throw new ArgumentNullException(nameof(data));
            _target = target;
            _data = data;
        }

        public XProcessingInstruction(XProcessingInstruction other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            _target = other._target;
            _data = other._data;
        }

        public override XmlNodeType NodeType => XmlNodeType.ProcessingInstruction;

        public string Target => _target;

        public string Data
        {
            get => _data;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _data = value;
            }
        }

        internal override XNode CloneNode() => new XProcessingInstruction(this);
    }

    /// <summary>A node with nodes, which it owns: added, removed, replaced and walked as .NET's.</summary>
    public abstract class XContainer : XNode
    {
        internal readonly List<XNode> _nodes = new List<XNode>();
        internal bool _emptyContent;

        private protected XContainer() { }

        public XNode? FirstNode => _nodes.Count > 0 ? _nodes[0] : null;

        public XNode? LastNode => _nodes.Count > 0 ? _nodes[_nodes.Count - 1] : null;

        public IEnumerable<XNode> Nodes()
        {
            for (int i = 0; i < _nodes.Count; i++) yield return _nodes[i];
        }

        public IEnumerable<XElement> Elements()
        {
            for (int i = 0; i < _nodes.Count; i++)
                if (_nodes[i] is XElement element) yield return element;
        }

        public IEnumerable<XElement> Elements(XName? name)
        {
            if (name == null) yield break;
            for (int i = 0; i < _nodes.Count; i++)
                if (_nodes[i] is XElement element && element.Name == name) yield return element;
        }

        public XElement? Element(XName name)
        {
            for (int i = 0; i < _nodes.Count; i++)
                if (_nodes[i] is XElement element && element.Name == name) return element;
            return null;
        }

        /// <summary>The nodes below this one in document order.</summary>
        public IEnumerable<XNode> DescendantNodes()
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                yield return _nodes[i];
                if (_nodes[i] is XContainer container)
                    foreach (var node in container.DescendantNodes()) yield return node;
            }
        }

        public IEnumerable<XElement> Descendants()
        {
            foreach (var node in DescendantNodes())
                if (node is XElement element) yield return element;
        }

        public IEnumerable<XElement> Descendants(XName? name)
        {
            if (name == null) yield break;
            foreach (var node in DescendantNodes())
                if (node is XElement element && element.Name == name) yield return element;
        }

        /// <summary>Content added as .NET adds it: a node (a copy when it has a parent), an attribute, text, or each of a sequence.</summary>
        public void Add(object? content)
        {
            if (content == null) return;
            if (content is XNode node)
            {
                AddNode(node);
                return;
            }
            if (content is string text)
            {
                AddString(text);
                return;
            }
            if (content is XAttribute attribute)
            {
                AddAttribute(attribute);
                return;
            }
            var items = Items(content);
            if (items != null)
            {
                try
                {
                    for (int i = 0; i < items.Count; i++) Add(items[i]);
                }
                finally
                {
                    Object.Free(items);
                }
                return;
            }
            AddString(content.ToString() ?? "");
        }

        /// <summary>
        /// The items of content that is a sequence, in a list of their own: an array of objects, or a sequence of nodes,
        /// elements, attributes or objects (the core has not the variance by which .NET takes any sequence); null for other content.
        /// </summary>
        static List<object?>? Items(object content)
        {
            var items = new List<object?>();
            if (content is object?[] array)
                for (int i = 0; i < array.Length; i++) items.Add(array[i]);
            else if (content is IEnumerable<XNode> nodes)
                foreach (var node in nodes) items.Add(node);
            else if (content is IEnumerable<XElement> elements)
                foreach (var element in elements) items.Add(element);
            else if (content is IEnumerable<XAttribute> attributes)
                foreach (var attribute in attributes) items.Add(attribute);
            else if (content is IEnumerable<object?> objects)
                foreach (var item in objects) items.Add(item);
            else
            {
                Object.Free(items);
                return null;
            }
            return items;
        }

        public void Add(params object?[] content) => Add((object?)content);

        void AddNode(XNode node)
        {
            if (node._parent != null) node = node.CloneNode();
            else
            {
                XObject top = this;
                while (top._parent != null) top = top._parent;
                if ((object)node == top) node = node.CloneNode();
            }
            ValidateNode(node);
            AppendNode(node);
        }

        /// <summary>A node without a parent appended, which the container then owns.</summary>
        internal void AppendNode(XNode node)
        {
            node._parent = this;
            _nodes.Add(node);
        }

        /// <summary>The content of &lt;x&gt;&lt;/x&gt;: none, but not empty.</summary>
        internal void SetEmptyContent() => _emptyContent = true;

        /// <summary>Text appended to the last node when that is text (not CDATA), else as a new text node.</summary>
        internal void AddString(string text)
        {
            ValidateString(text);
            if (text.Length == 0)
            {
                if (_nodes.Count == 0) _emptyContent = true;
                return;
            }
            if (_nodes.Count > 0 && _nodes[_nodes.Count - 1] is XText last && last.NodeType == XmlNodeType.Text)
            {
                last._text = last._text + text;
                return;
            }
            AppendNode(new XText(text));
        }

        internal virtual void ValidateNode(XNode node)
        {
            if (node is XDocument) throw new ArgumentException("A node of type Document cannot be added to content.");
        }

        internal virtual void ValidateString(string text) { }

        internal virtual void AddAttribute(XAttribute attribute) => throw new ArgumentException("An attribute cannot be added to content.");

        /// <summary>The nodes out of the container, which no longer owns them.</summary>
        public void RemoveNodes()
        {
            for (int i = 0; i < _nodes.Count; i++) _nodes[i]._parent = null;
            _nodes.Clear();
            _emptyContent = false;
        }

        internal void RemoveNode(XNode node)
        {
            _nodes.Remove(node);
            node._parent = null;
        }

        /// <summary>The nodes replaced by the content, taken before the nodes are removed, as .NET takes it.</summary>
        public void ReplaceNodes(object? content)
        {
            var snapshot = content == null || content is string || content is XObject ? null : Items(content);
            RemoveNodes();
            if (snapshot == null) Add(content);
            else
            {
                try
                {
                    for (int i = 0; i < snapshot.Count; i++) Add(snapshot[i]);
                }
                finally
                {
                    Object.Free(snapshot);
                }
            }
        }

        public void ReplaceNodes(params object?[] content) => ReplaceNodes((object?)content);

        ~XContainer()
        {
            for (int i = 0; i < _nodes.Count; i++) Object.Free(_nodes[i]);
            Object.Free(_nodes);
        }
    }

    /// <summary>An element: its name, its attributes (which it owns) and its nodes.</summary>
    public class XElement : XContainer
    {
        XName _name;
        internal readonly List<XAttribute> _attributes = new List<XAttribute>();

        public XElement(XName name)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            _name = name;
        }

        public XElement(XName name, object? content) : this(name)
        {
            Add(content);
        }

        public XElement(XName name, params object?[] content) : this(name)
        {
            Add((object?)content);
        }

        /// <summary>A deep copy: the attributes and the nodes copied, the annotations not, as .NET's.</summary>
        public XElement(XElement other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            _name = other._name;
            for (int i = 0; i < other._attributes.Count; i++) AppendAttribute(new XAttribute(other._attributes[i]));
            for (int i = 0; i < other._nodes.Count; i++) AppendNode(other._nodes[i].CloneNode());
            _emptyContent = other._emptyContent;
        }

        public override XmlNodeType NodeType => XmlNodeType.Element;

        public XName Name
        {
            get => _name;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _name = value;
            }
        }

        /// <summary>No content, as &lt;x/&gt; has none and &lt;x&gt;&lt;/x&gt; has an empty one.</summary>
        public bool IsEmpty => _nodes.Count == 0 && !_emptyContent;

        public bool HasAttributes => _attributes.Count > 0;

        public bool HasElements
        {
            get
            {
                for (int i = 0; i < _nodes.Count; i++)
                    if (_nodes[i] is XElement) return true;
                return false;
            }
        }

        public XAttribute? FirstAttribute => _attributes.Count > 0 ? _attributes[0] : null;

        public XAttribute? LastAttribute => _attributes.Count > 0 ? _attributes[_attributes.Count - 1] : null;

        public IEnumerable<XAttribute> Attributes()
        {
            for (int i = 0; i < _attributes.Count; i++) yield return _attributes[i];
        }

        public IEnumerable<XAttribute> Attributes(XName? name)
        {
            if (name == null) yield break;
            for (int i = 0; i < _attributes.Count; i++)
                if (_attributes[i].Name == name) yield return _attributes[i];
        }

        public XAttribute? Attribute(XName name)
        {
            for (int i = 0; i < _attributes.Count; i++)
                if (_attributes[i].Name == name) return _attributes[i];
            return null;
        }

        /// <summary>The text of the element's text and CDATA, its descendants' with it; set, the element's nodes replaced by the text.</summary>
        public string Value
        {
            get
            {
                var text = new StringBuilder();
                foreach (var node in DescendantNodes())
                    if (node is XText t) text.Append(t._text);
                var value = text.ToString();
                Object.Free(text);
                return value;
            }
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                RemoveNodes();
                AddString(value);
            }
        }

        internal override void AddAttribute(XAttribute attribute)
        {
            if (attribute._parent != null) attribute = new XAttribute(attribute);
            if (Attribute(attribute.Name) != null) throw new InvalidOperationException("Duplicate attribute.");
            AppendAttribute(attribute);
        }

        internal void AppendAttribute(XAttribute attribute)
        {
            attribute._parent = this;
            _attributes.Add(attribute);
        }

        internal void RemoveAttribute(XAttribute attribute)
        {
            _attributes.Remove(attribute);
            attribute._parent = null;
        }

        /// <summary>The namespace a prefix stands for here, by the declarations of the element and its ancestors.</summary>
        public XNamespace? GetNamespaceOfPrefix(string prefix)
        {
            if (prefix == null) throw new ArgumentNullException(nameof(prefix));
            if (prefix.Length == 0) throw new ArgumentException("'' is an invalid prefix.");
            if (prefix == "xmlns") return XNamespace.Xmlns;
            for (XElement? e = this; e != null; e = e.Parent)
                for (int i = 0; i < e._attributes.Count; i++)
                {
                    var a = e._attributes[i];
                    if (a.IsNamespaceDeclaration && a.Name.NamespaceName.Length > 0 && a.Name.LocalName == prefix) return XNamespace.Get(a.Value);
                }
            return prefix == "xml" ? XNamespace.Xml : null;
        }

        /// <summary>
        /// The prefix the element or an ancestor declares a namespace with, innermost first, where no closer declaration
        /// binds the prefix to another; "xml" and "xmlns" for theirs, as .NET's.
        /// </summary>
        public string? GetPrefixOfNamespace(XNamespace ns)
        {
            if (ns == null) throw new ArgumentNullException(nameof(ns));
            string namespaceName = ns.NamespaceName;
            for (XElement? e = this; e != null; e = e.Parent)
                for (int i = 0; i < e._attributes.Count; i++)
                {
                    var a = e._attributes[i];
                    if (a.IsNamespaceDeclaration && a.Value == namespaceName && a.Name.NamespaceName.Length != 0
                        && GetNamespaceOfPrefix(a.Name.LocalName) == ns) return a.Name.LocalName;
                }
            if (namespaceName == "http://www.w3.org/XML/1998/namespace") return "xml";
            if (namespaceName == "http://www.w3.org/2000/xmlns/") return "xmlns";
            return null;
        }

        public XNamespace GetDefaultNamespace()
        {
            for (XElement? e = this; e != null; e = e.Parent)
                for (int i = 0; i < e._attributes.Count; i++)
                {
                    var a = e._attributes[i];
                    if (a.IsNamespaceDeclaration && a.Name.NamespaceName.Length == 0) return XNamespace.Get(a.Value);
                }
            return XNamespace.None;
        }

        public static XElement Parse(string text) => Parse(text, LoadOptions.None);

        public static XElement Parse(string text, LoadOptions options)
        {
            var input = new StringReader(text);
            var settings = NativeCore.XmlTreeLoader.Settings(options);
            var reader = XmlReader.Create(input, settings);
            XElement element;
            try
            {
                element = Load(reader, options);
            }
            finally
            {
                reader.Dispose();
                Object.Free(reader);
                Object.Free(settings);
                Object.Free(input);
            }
            return element;
        }

        public static XElement Load(XmlReader reader) => Load(reader, LoadOptions.None);

        public static XElement Load(XmlReader reader, LoadOptions options)
        {
            if (reader == null) throw new ArgumentNullException(nameof(reader));
            var type = reader.MoveToContent();
            if (type != XmlNodeType.Element) throw new InvalidOperationException("The XmlReader should not be on a node of type " + type.ToString() + ".");
            var element = NativeCore.XmlTreeLoader.LoadElement(reader, options);
            if (reader.MoveToContent() != XmlNodeType.None || !reader.EOF)
            {
                Object.Free(element);
                throw new InvalidOperationException("The XmlReader state should be EndOfFile after this operation.");
            }
            return element;
        }

        internal override XNode CloneNode() => new XElement(this);

        ~XElement()
        {
            for (int i = 0; i < _attributes.Count; i++) Object.Free(_attributes[i]);
            Object.Free(_attributes);
        }
    }

    /// <summary>An attribute: its name and value; written alone, name="value" as .NET's XmlWriter escapes it.</summary>
    public class XAttribute : XObject
    {
        readonly XName _name;
        string _value;

        public XAttribute(XName name, object value)
        {
            if (name == null) throw new ArgumentNullException(nameof(name));
            if (value == null) throw new ArgumentNullException(nameof(value));
            _name = name;
            _value = value as string ?? value.ToString() ?? "";
        }

        public XAttribute(XAttribute other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            _name = other._name;
            _value = other._value;
        }

        public override XmlNodeType NodeType => XmlNodeType.Attribute;

        public XName Name => _name;

        public string Value
        {
            get => _value;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _value = value;
            }
        }

        public bool IsNamespaceDeclaration => _name.NamespaceName == "http://www.w3.org/2000/xmlns/" || _name.NamespaceName.Length == 0 && _name.LocalName == "xmlns";

        public XAttribute? NextAttribute
        {
            get
            {
                var parent = _parent as XElement;
                if (parent == null) return null;
                int i = parent._attributes.IndexOf(this);
                return i + 1 < parent._attributes.Count ? parent._attributes[i + 1] : null;
            }
        }

        public XAttribute? PreviousAttribute
        {
            get
            {
                var parent = _parent as XElement;
                if (parent == null) return null;
                int i = parent._attributes.IndexOf(this);
                return i > 0 ? parent._attributes[i - 1] : null;
            }
        }

        /// <summary>The attribute out of its element, which no longer owns it.</summary>
        public void Remove()
        {
            var parent = _parent as XElement;
            if (parent == null) throw new InvalidOperationException("The parent is missing.");
            parent.RemoveAttribute(this);
        }

        public override string ToString() => NativeCore.XmlTreeWriter.AttributeText(this);
    }

    /// <summary>The XML declaration a document was loaded with; written, &lt;?xml version="..." encoding="..." standalone="..."?&gt;.</summary>
    public class XDeclaration
    {
        public XDeclaration(string? version, string? encoding, string? standalone)
        {
            Version = version;
            Encoding = encoding;
            Standalone = standalone;
        }

        public XDeclaration(XDeclaration other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            Version = other.Version;
            Encoding = other.Encoding;
            Standalone = other.Standalone;
        }

        public string? Version { get; set; }

        public string? Encoding { get; set; }

        public string? Standalone { get; set; }

        public override string ToString()
        {
            var text = "<?xml";
            if (Version != null) text += " version=\"" + Version + "\"";
            if (Encoding != null) text += " encoding=\"" + Encoding + "\"";
            if (Standalone != null) text += " standalone=\"" + Standalone + "\"";
            return text + "?>";
        }
    }

    /// <summary>A document: its declaration (which it owns), its one root element, and comments, instructions and white space around it.</summary>
    public class XDocument : XContainer
    {
        XDeclaration? _declaration;

        public XDocument() { }

        public XDocument(params object?[] content)
        {
            Add((object?)content);
        }

        public XDocument(XDeclaration? declaration, params object?[] content)
        {
            _declaration = declaration;
            Add((object?)content);
        }

        /// <summary>A deep copy: the declaration and the nodes copied, the annotations not, as .NET's.</summary>
        public XDocument(XDocument other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (other._declaration != null) _declaration = new XDeclaration(other._declaration);
            for (int i = 0; i < other._nodes.Count; i++) AppendNode(other._nodes[i].CloneNode());
        }

        public override XmlNodeType NodeType => XmlNodeType.Document;

        public XDeclaration? Declaration
        {
            get => _declaration;
            set => _declaration = value;
        }

        public XElement? Root
        {
            get
            {
                for (int i = 0; i < _nodes.Count; i++)
                    if (_nodes[i] is XElement element) return element;
                return null;
            }
        }

        internal override void ValidateNode(XNode node)
        {
            switch (node.NodeType)
            {
                case XmlNodeType.Text:
                    ValidateString(((XText)node)._text);
                    break;
                case XmlNodeType.Element:
                    if (Root != null) throw new InvalidOperationException("This operation would create an incorrectly structured document.");
                    break;
                case XmlNodeType.Document:
                case XmlNodeType.CDATA:
                    throw new ArgumentException("A node of type " + node.NodeType.ToString() + " cannot be added to content.");
            }
        }

        internal override void ValidateString(string text)
        {
            for (int i = 0; i < text.Length; i++)
                if (text[i] != ' ' && text[i] != '\t' && text[i] != '\n' && text[i] != '\r') throw new ArgumentException("Non-whitespace characters cannot be added to content.");
        }

        public static XDocument Parse(string text) => Parse(text, LoadOptions.None);

        public static XDocument Parse(string text, LoadOptions options)
        {
            var input = new StringReader(text);
            var settings = NativeCore.XmlTreeLoader.Settings(options);
            var reader = XmlReader.Create(input, settings);
            XDocument document;
            try
            {
                document = Load(reader, options);
            }
            finally
            {
                reader.Dispose();
                Object.Free(reader);
                Object.Free(settings);
                Object.Free(input);
            }
            return document;
        }

        public static XDocument Load(XmlReader reader) => Load(reader, LoadOptions.None);

        /// <summary>A file's document, its text read as File.ReadAllText reads it (TO-DO "Self-Hosting: .NET Members the Compiler Uses").</summary>
        public static XDocument Load(string uri) => Load(uri, LoadOptions.None);

        public static XDocument Load(string uri, LoadOptions options)
        {
            if (uri == null) throw new ArgumentNullException(nameof(uri));
            var text = new System.IO.StringReader(System.IO.File.ReadAllText(uri));
            var reader = XmlReader.Create(text);
            try { return Load(reader, options); }
            finally
            {
                Object.Free(reader);
                Object.Free(text);
            }
        }

        /// <summary>A document of what a reader reads, as .NET's: the declaration, then the content to the reader's end.</summary>
        public static XDocument Load(XmlReader reader, LoadOptions options)
        {
            if (reader == null) throw new ArgumentNullException(nameof(reader));
            if (reader.ReadState == ReadState.Initial) reader.Read();
            var document = new XDocument();
            try
            {
                if ((options & LoadOptions.SetLineInfo) != 0 && reader is IXmlLineInfo info && info.HasLineInfo()) document.SetLineInfo(info.LineNumber, info.LinePosition);
                if (reader.NodeType == XmlNodeType.XmlDeclaration)
                {
                    document._declaration = new XDeclaration(reader.GetAttribute("version"), reader.GetAttribute("encoding"), reader.GetAttribute("standalone"));
                    reader.Read();
                }
                NativeCore.XmlTreeLoader.LoadContent(document, reader, options);
                if (!reader.EOF) throw new InvalidOperationException("The XmlReader state should be EndOfFile after this operation.");
                if (document.Root == null) throw new InvalidOperationException("The root element is missing.");
            }
            catch
            {
                Object.Free(document);
                throw;
            }
            return document;
        }

        internal override XNode CloneNode() => new XDocument(this);

        ~XDocument()
        {
            Object.Free(_declaration);
        }
    }
}

namespace NativeCore
{
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Xml;
    using System.Xml.Linq;

    /// <summary>Where a node or an attribute was read (.NET's LineInfoAnnotation): a struct, so that the box copies of a node share is counted.</summary>
    readonly struct LineInfoAnnotation
    {
        public readonly int LineNumber, LinePosition;

        public LineInfoAnnotation(int lineNumber, int linePosition)
        {
            LineNumber = lineNumber;
            LinePosition = linePosition;
        }
    }

    /// <summary>Where an element's end tag was read (.NET's LineInfoEndElementAnnotation).</summary>
    readonly struct LineInfoEndElementAnnotation
    {
        public readonly int LineNumber, LinePosition;

        public LineInfoEndElementAnnotation(int lineNumber, int linePosition)
        {
            LineNumber = lineNumber;
            LinePosition = linePosition;
        }
    }

    /// <summary>A tree of what an XmlReader reads, as .NET's XContainer.ReadContentFrom and XElement's reader constructor build it.</summary>
    static class XmlTreeLoader
    {
        /// <summary>The reader settings .NET loads text with: white space kept only when asked, a DTD parsed (which the core refuses).</summary>
        public static XmlReaderSettings Settings(LoadOptions options) => new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Parse,
            IgnoreWhitespace = (options & LoadOptions.PreserveWhitespace) == 0,
        };

        /// <summary>The element the reader is on, with its content; the reader past it.</summary>
        public static XElement LoadElement(XmlReader r, LoadOptions options)
        {
            if (r.ReadState != ReadState.Interactive) throw new InvalidOperationException("The XmlReader state should be Interactive.");
            var info = (options & LoadOptions.SetLineInfo) != 0 ? r as IXmlLineInfo : null;
            bool lines = info != null && info.HasLineInfo();
            var element = StartElement(r, lines ? info : null);
            try
            {
                if (!r.IsEmptyElement)
                {
                    r.Read();
                    LoadContent(element, r, options);
                }
                r.Read();
            }
            catch
            {
                Object.Free(element);
                throw;
            }
            return element;
        }

        static XElement StartElement(XmlReader r, IXmlLineInfo? info)
        {
            var element = new XElement(XNamespace.Get(r.NamespaceURI).GetName(r.LocalName));
            if (info != null) element.SetLineInfo(info.LineNumber, info.LinePosition);
            if (r.MoveToFirstAttribute())
            {
                do
                {
                    var attribute = new XAttribute(XNamespace.Get(r.Prefix.Length == 0 ? "" : r.NamespaceURI).GetName(r.LocalName), r.Value);
                    if (info != null) attribute.SetLineInfo(info.LineNumber, info.LinePosition);
                    element.AppendAttribute(attribute);
                }
                while (r.MoveToNextAttribute());
                r.MoveToElement();
            }
            return element;
        }

        /// <summary>
        /// The reader's nodes into the container, from the one it is on: to the container's end tag for an element, else to
        /// the reader's end. Text read with line info is a node of its own; without, it joins the text before it.
        /// </summary>
        public static void LoadContent(XContainer root, XmlReader r, LoadOptions options)
        {
            if (r.ReadState != ReadState.Interactive) throw new InvalidOperationException("The XmlReader state should be Interactive.");
            var info = (options & LoadOptions.SetLineInfo) != 0 ? r as IXmlLineInfo : null;
            if (info != null && !info.HasLineInfo()) info = null;
            XContainer current = root;
            do
            {
                XNode? node = null;
                switch (r.NodeType)
                {
                    case XmlNodeType.Element:
                        var element = StartElement(r, info);
                        current.AppendNode(element);
                        if (!r.IsEmptyElement) current = element;
                        break;
                    case XmlNodeType.EndElement:
                        if (current._nodes.Count == 0) current.SetEmptyContent();
                        if (info != null) current.AddAnnotation(new LineInfoEndElementAnnotation(info.LineNumber, info.LinePosition));
                        if (current == root) return;
                        current = current._parent!;
                        break;
                    case XmlNodeType.Text:
                    case XmlNodeType.SignificantWhitespace:
                    case XmlNodeType.Whitespace:
                        if (info != null) node = new XText(r.Value);
                        else current.AddString(r.Value);
                        break;
                    case XmlNodeType.CDATA:
                        node = new XCData(r.Value);
                        break;
                    case XmlNodeType.Comment:
                        node = new XComment(r.Value);
                        break;
                    case XmlNodeType.ProcessingInstruction:
                        node = new XProcessingInstruction(r.Name, r.Value);
                        break;
                    default:
                        throw new InvalidOperationException("The XmlReader should not be on a node of type " + r.NodeType.ToString() + ".");
                }
                if (node != null)
                {
                    if (info != null) node.SetLineInfo(info.LineNumber, info.LinePosition);
                    current.AppendNode(node);
                }
            }
            while (r.Read());
        }
    }

    /// <summary>
    /// What .NET's XmlWriter writes of a tree for ToString (OmitXmlDeclaration, Indent unless SaveOptions.DisableFormatting,
    /// NewLineHandling.Replace with Windows' "\r\n"): two spaces a level, except in an element that has had text written in
    /// it, and in what is in that (.NET's mixed content); text, values, comments, instructions and CDATA escaped as .NET
    /// escapes them; the namespaces the elements written need declared where they first need them, after their attributes.
    /// </summary>
    sealed class XmlTreeWriter
    {
        static string NewLine => Environment.NewLine;
        const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";
        const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";
        readonly StringBuilder _out = new StringBuilder();
        readonly bool _indent, _fragment;
        int _indentLevel, _textPos, _contentPos;
        bool _mixedContent;
        readonly List<bool> _mixedStack = new List<bool>();
        // The tree's declarations in scope (the ancestors' of what is written, and the written elements'), and the ones written.
        readonly List<string> _treePrefixes = new List<string>(), _treeUris = new List<string>();
        readonly List<int> _treeScopes = new List<int>();
        readonly List<string> _outPrefixes = new List<string>(), _outUris = new List<string>();
        readonly List<int> _outScopes = new List<int>();
        readonly List<string> _pendingPrefixes = new List<string>(), _pendingUris = new List<string>();

        public XmlTreeWriter(bool indent, bool fragment)
        {
            _indent = indent;
            _fragment = fragment;
        }

        public override string ToString() => _out.ToString();

        /// <summary>A document's nodes, without its declaration, as XDocument.ToString writes them.</summary>
        public void WriteContent(XDocument document)
        {
            for (int i = 0; i < document._nodes.Count; i++) WriteNode(document._nodes[i]);
        }

        public void WriteNode(XNode node)
        {
            switch (node)
            {
                case XElement element:
                    PushAncestors(element);
                    WriteElement(element);
                    break;
                case XText text:
                    if (text.NodeType == XmlNodeType.CDATA) WriteCData(text._text);
                    else WriteString(text._text);
                    break;
                case XComment comment:
                    WriteComment(comment.Value);
                    break;
                case XProcessingInstruction instruction:
                    WriteProcessingInstruction(instruction.Target, instruction.Data);
                    break;
                case XDocument document:
                    WriteContent(document);
                    break;
            }
        }

        /// <summary>The declarations of the element's ancestors, which its names are written by and need not be written again.</summary>
        void PushAncestors(XElement element)
        {
            var ancestors = new List<XElement>();
            for (var e = element.Parent; e != null; e = e.Parent) ancestors.Add(e);
            for (int k = ancestors.Count - 1; k >= 0; k--) PushTreeDeclarations(ancestors[k]);
            Object.Free(ancestors);
        }

        void PushTreeDeclarations(XElement element)
        {
            for (int i = 0; i < element._attributes.Count; i++)
            {
                var a = element._attributes[i];
                if (!a.IsNamespaceDeclaration) continue;
                _treePrefixes.Add(a.Name.NamespaceName.Length == 0 ? "" : a.Name.LocalName);
                _treeUris.Add(a.Value);
            }
        }

        /// <summary>The prefix the tree declares a namespace with innermost, not redeclared further in; "" for no namespace.</summary>
        string? TreePrefix(string ns, bool allowDefault)
        {
            if (ns.Length == 0) return "";
            for (int i = _treeUris.Count - 1; i >= 0; i--)
            {
                if (_treeUris[i] != ns || !allowDefault && _treePrefixes[i].Length == 0) continue;
                bool redeclared = false;
                for (int j = i + 1; j < _treePrefixes.Count; j++)
                    if (_treePrefixes[j] == _treePrefixes[i]) redeclared = true;
                if (!redeclared) return _treePrefixes[i];
            }
            if (ns == XmlNamespace) return "xml";
            if (ns == XmlnsNamespace) return "xmlns";
            return null;
        }

        /// <summary>The namespace a prefix stands for in what is written, the reserved ones and no namespace for "" too.</summary>
        string? WrittenNamespace(string prefix)
        {
            for (int i = _pendingPrefixes.Count - 1; i >= 0; i--)
                if (_pendingPrefixes[i] == prefix) return _pendingUris[i];
            for (int i = _outPrefixes.Count - 1; i >= 0; i--)
                if (_outPrefixes[i] == prefix) return _outUris[i];
            return prefix == "xml" ? XmlNamespace : prefix == "xmlns" ? XmlnsNamespace : prefix.Length == 0 ? "" : null;
        }

        string? WrittenPrefix(string ns)
        {
            for (int i = _outUris.Count - 1; i >= 0; i--)
                if (_outUris[i] == ns && WrittenNamespace(_outPrefixes[i]) == ns) return _outPrefixes[i];
            return ns == XmlNamespace ? "xml" : null;
        }

        /// <summary>A declaration the written XML needs for a prefix, unless what is written already binds it so.</summary>
        void Need(string prefix, string ns)
        {
            if (WrittenNamespace(prefix) == ns) return;
            _pendingPrefixes.Add(prefix);
            _pendingUris.Add(ns);
        }

        void WriteElement(XElement element)
        {
            _treeScopes.Add(_treePrefixes.Count);
            PushTreeDeclarations(element);
            _outScopes.Add(_outPrefixes.Count);
            var ns = element.Name.NamespaceName;
            var prefix = TreePrefix(ns, true) ?? WrittenPrefix(ns) ?? "";
            // .NET's raw writer: indented unless in mixed content or right after text.
            if (_indent && !_mixedContent && _textPos != _out.Length) WriteIndent();
            _indentLevel++;
            _mixedStack.Add(_mixedContent);
            _out.Append('<');
            if (prefix.Length > 0) _out.Append(prefix).Append(':');
            _out.Append(element.Name.LocalName);
            Need(prefix, ns);
            for (int i = 0; i < element._attributes.Count; i++) WriteAttribute(element._attributes[i]);
            // The declarations still needed, the last needed first, as .NET's well-formed writer writes them.
            for (int i = _pendingPrefixes.Count - 1; i >= 0; i--)
            {
                _out.Append(' ').Append(_pendingPrefixes[i].Length == 0 ? "xmlns" : "xmlns:" + _pendingPrefixes[i]).Append("=\"");
                AppendAttributeValue(_pendingUris[i]);
                _out.Append('"');
                _outPrefixes.Add(_pendingPrefixes[i]);
                _outUris.Add(_pendingUris[i]);
            }
            _pendingPrefixes.Clear();
            _pendingUris.Clear();
            // .NET's StartElementContent: always a '>', which an element without content makes " />".
            _mixedContent = _indentLevel == 1 && !_fragment ? false : _mixedStack[_mixedStack.Count - 1];
            _out.Append('>');
            _contentPos = _out.Length;
            bool full = !element.IsEmpty;
            if (element._nodes.Count == 0 && full) WriteString("");
            for (int i = 0; i < element._nodes.Count; i++)
            {
                var node = element._nodes[i];
                if (node is XElement child) WriteElement(child);
                else WriteNode(node);
            }
            _indentLevel--;
            if (_indent && !_mixedContent && _contentPos != _out.Length && _textPos != _out.Length) WriteIndent();
            _mixedContent = _mixedStack[_mixedStack.Count - 1];
            _mixedStack.RemoveAt(_mixedStack.Count - 1);
            if (!full && _contentPos == _out.Length)
            {
                _out.Length = _out.Length - 1;
                _out.Append(" />");
            }
            else
            {
                _out.Append("</");
                if (prefix.Length > 0) _out.Append(prefix).Append(':');
                _out.Append(element.Name.LocalName).Append('>');
            }
            int outScope = _outScopes[_outScopes.Count - 1];
            _outScopes.RemoveAt(_outScopes.Count - 1);
            Truncate(_outPrefixes, outScope);
            Truncate(_outUris, outScope);
            int treeScope = _treeScopes[_treeScopes.Count - 1];
            _treeScopes.RemoveAt(_treeScopes.Count - 1);
            Truncate(_treePrefixes, treeScope);
            Truncate(_treeUris, treeScope);
        }

        static void Truncate(List<string> list, int count)
        {
            while (list.Count > count) list.RemoveAt(list.Count - 1);
        }

        void WriteAttribute(XAttribute attribute)
        {
            var name = attribute.Name;
            string ns = name.NamespaceName, local = name.LocalName;
            if (ns.Length == 0 && local == "xmlns") ns = XmlnsNamespace;
            _out.Append(' ');
            if (ns == XmlnsNamespace)
            {
                // A declaration written as it is, which a declaration the element needs of its prefix is then.
                string declared = name.NamespaceName.Length == 0 ? "" : local;
                for (int i = 0; i < _pendingPrefixes.Count; i++)
                    if (_pendingPrefixes[i] == declared)
                    {
                        _pendingPrefixes.RemoveAt(i);
                        _pendingUris.RemoveAt(i);
                        break;
                    }
                _outPrefixes.Add(declared);
                _outUris.Add(attribute.Value);
                _out.Append(declared.Length == 0 ? "xmlns" : "xmlns:" + declared);
            }
            else if (ns.Length > 0)
            {
                var prefix = TreePrefix(ns, false) ?? WrittenPrefix(ns);
                if (prefix == null || prefix.Length == 0)
                {
                    prefix = "p" + _outPrefixes.Count.ToString();
                    for (int k = 0; WrittenNamespace(prefix) != null; k++) prefix = "p" + _outPrefixes.Count.ToString() + k.ToString();
                }
                Need(prefix, ns);
                _out.Append(prefix).Append(':').Append(local);
            }
            else _out.Append(local);
            _out.Append("=\"");
            AppendAttributeValue(attribute.Value);
            _out.Append('"');
        }

        /// <summary>An attribute written alone, as XAttribute.ToString writes it: name="value", its prefix its element's.</summary>
        public static string AttributeText(XAttribute attribute)
        {
            var writer = new XmlTreeWriter(false, true);
            string text;
            try
            {
                var name = attribute.Name;
                string? prefix = name.NamespaceName.Length == 0 ? "" : attribute.Parent?.GetPrefixOfNamespace(name.Namespace)
                    ?? (name.NamespaceName == XmlNamespace ? "xml" : name.NamespaceName == XmlnsNamespace ? "xmlns" : null);
                if (prefix == null) throw new NotSupportedException("The native core writes an attribute in a namespace without a prefix only within its element.");
                if (prefix.Length > 0) writer._out.Append(prefix).Append(':');
                writer._out.Append(name.LocalName).Append("=\"");
                writer.AppendAttributeValue(attribute.Value);
                writer._out.Append('"');
                text = writer.ToString();
            }
            finally
            {
                Object.Free(writer);
            }
            return text;
        }

        void WriteIndent()
        {
            _out.Append(NewLine);
            for (int i = _indentLevel; i > 0; i--) _out.Append("  ");
        }

        void WriteString(string text)
        {
            _mixedContent = true;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case '<': _out.Append("&lt;"); break;
                    case '>': _out.Append("&gt;"); break;
                    case '&': _out.Append("&amp;"); break;
                    case '\n': _out.Append(NewLine); break;
                    case '\r':
                        if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                        _out.Append(NewLine);
                        break;
                    default:
                        i = AppendChecked(text, i);
                        break;
                }
            }
            _textPos = _out.Length;
        }

        void AppendAttributeValue(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case '<': _out.Append("&lt;"); break;
                    case '>': _out.Append("&gt;"); break;
                    case '&': _out.Append("&amp;"); break;
                    case '"': _out.Append("&quot;"); break;
                    case '\t': _out.Append("&#x9;"); break;
                    case '\n': _out.Append("&#xA;"); break;
                    case '\r': _out.Append("&#xD;"); break;
                    default: i = AppendChecked(text, i); break;
                }
            }
        }

        /// <summary>A char appended as it is, a surrogate pair together; one XML does not allow throws, as .NET's writer checks characters.</summary>
        int AppendChecked(string text, int i)
        {
            char c = text[i];
            if (c >= 0xD800 && c <= 0xDBFF && i + 1 < text.Length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF)
            {
                _out.Append(c).Append(text[i + 1]);
                return i + 1;
            }
            if (c < 0x20 && c != '\t' || c >= 0xD800 && c <= 0xDFFF || c == 0xFFFE || c == 0xFFFF)
                throw new ArgumentException("'" + (c == 0 ? "." : c.ToString()) + "', hexadecimal value 0x" + ((int)c).ToString("X2") + ", is an invalid character.");
            _out.Append(c);
            return i;
        }

        void WriteCData(string text)
        {
            _mixedContent = true;
            _out.Append("<![CDATA[");
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '>' && _out.Length >= 2 && _out[_out.Length - 1] == ']' && _out[_out.Length - 2] == ']') _out.Append("]]><![CDATA[>");
                else if (c == '\n') _out.Append(NewLine);
                else if (c == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                    _out.Append(NewLine);
                }
                else i = AppendChecked(text, i);
            }
            _out.Append("]]>");
            _textPos = _out.Length;
        }

        void WriteComment(string text)
        {
            if (_indent && !_mixedContent && _textPos != _out.Length) WriteIndent();
            _out.Append("<!--");
            AppendCommentOrInstruction(text, '-');
            _out.Append("-->");
        }

        void WriteProcessingInstruction(string target, string data)
        {
            if (_indent && !_mixedContent && _textPos != _out.Length) WriteIndent();
            _out.Append("<?").Append(target);
            if (data.Length > 0)
            {
                _out.Append(' ');
                AppendCommentOrInstruction(data, '?');
            }
            _out.Append("?>");
        }

        /// <summary>A comment's or an instruction's text: a space after a '-' before another or at the end, and between '?' and '>'.</summary>
        void AppendCommentOrInstruction(string text, char stop)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\n') _out.Append(NewLine);
                else if (c == '\r')
                {
                    if (i + 1 < text.Length && text[i + 1] == '\n') i++;
                    _out.Append(NewLine);
                }
                else if (c == '\t') _out.Append(c);
                else
                {
                    i = AppendChecked(text, i);
                    if (c == stop && stop == '-' && (i + 1 == text.Length || text[i + 1] == '-')) _out.Append(' ');
                    if (c == stop && stop == '?' && i + 1 < text.Length && text[i + 1] == '>') _out.Append(' ');
                }
            }
        }

        /// <summary>A local name checked as .NET's XmlConvert.VerifyNCName checks it.</summary>
        public static void VerifyLocalName(string name)
        {
            if (name.Length == 0) throw new ArgumentNullException("name", "The empty string '' is not a valid name.");
            if (!XmlTextReaderCore.IsNameStart(name[0]) || name[0] == ':')
                throw new XmlException("Name cannot begin with the '" + name[0] + "' character, hexadecimal value 0x" + ((int)name[0]).ToString("X2") + ".");
            for (int i = 1; i < name.Length; i++)
                if (!XmlTextReaderCore.IsName(name[i]) || name[i] == ':')
                    throw new XmlException("The '" + name[i] + "' character, hexadecimal value 0x" + ((int)name[i]).ToString("X2") + ", cannot be included in a name.");
        }

        ~XmlTreeWriter()
        {
            Object.Free(_out);
            Object.Free(_mixedStack);
            Object.Free(_treePrefixes);
            Object.Free(_treeUris);
            Object.Free(_treeScopes);
            Object.Free(_outPrefixes);
            Object.Free(_outUris);
            Object.Free(_outScopes);
            Object.Free(_pendingPrefixes);
            Object.Free(_pendingUris);
        }
    }
}
