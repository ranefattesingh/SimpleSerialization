using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using SimpleDataSerialization.Models;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleDataSerialization
{
    public static class SerializationExtensions
    {
        /// <summary>
        /// Flattens an XmlDocument into a list of elements (document order).
        /// </summary>
        public static List<XmlElement> ToList(this XmlDocument xmlDocument)
        {
            List<XmlElement> elements = ProcessChild(xmlDocument);
            elements.RemoveAll(x => x.ElementType == ElementType.Useless);
            return elements;
        }

        /// <summary>
        /// Rebuilds an XmlDocument from a list produced by <see cref="ToList"/>.
        /// </summary>
        public static XmlDocument ToXmlDocument(this List<XmlElement> xmlElements)
        {
            Stack<XmlElement> stack = new Stack<XmlElement>();
            StringBuilder stringBuilder = new StringBuilder();

            foreach (XmlElement element in xmlElements)
            {
                if (element.ElementType == ElementType.Document
                    && !string.IsNullOrWhiteSpace(element.Value)
                    && element.Name.Equals("xml"))
                {
                    stringBuilder.Append("<?xml ");
                    stringBuilder.Append(element.Value);
                    stringBuilder.Append("?>");
                    continue;
                }

                if (stack.Any())
                {
                    XmlElement parent = stack.Pop();
                    parent.NoOfChildren--;
                    stack.Push(parent);
                }

                stack.Push(element);
                stringBuilder.Append(ConstructElement(element, element.ElementType == ElementType.Empty));

                if (stack.Peek().ElementType == ElementType.Empty)
                {
                    stack.Pop();
                }

                while (stack.Any() && stack.Peek().NoOfChildren == 0)
                {
                    stringBuilder.Append(stack.Peek().Value ?? string.Empty);
                    stringBuilder.Append("</");
                    stringBuilder.Append(stack.Peek().Name);
                    stringBuilder.Append(">");
                    stack.Pop();
                }
            }

            XmlDocument xmlDocument = new XmlDocument();
            xmlDocument.LoadXml(stringBuilder.ToString());
            return xmlDocument;
        }

        /// <summary>
        /// Rebuilds an xml string from a list produced by <see cref="ToList"/>.
        /// </summary>
        public static string ToXmlString(this List<XmlElement> elements)
        {
            XmlDocument xmlDocument = elements.ToXmlDocument();

            using (StringWriter stringWriter = new StringWriter())
            using (XmlWriter xmlWriter = XmlWriter.Create(stringWriter))
            {
                xmlDocument.WriteTo(xmlWriter);
                xmlWriter.Flush();
                return stringWriter.GetStringBuilder().ToString();
            }
        }

        private static XmlElement ProcessNode(XmlNode node)
        {
            IDictionary<string, string> attributes = null;
            if (node.Attributes != null && node.Attributes.Count > 0)
            {
                attributes = new Dictionary<string, string>();
                foreach (XmlAttribute attribute in node.Attributes)
                {
                    attributes.Add(attribute.Name, attribute.Value);
                }
            }

            string value = null;
            if (node.ChildNodes.Count == 1 && node.ChildNodes[0].NodeType == XmlNodeType.Text)
            {
                value = node.ChildNodes[0].InnerText;
            }

            int noOfChildren = node.ChildNodes
                .Cast<XmlNode>()
                .Count(child => child.NodeType != XmlNodeType.Text && child.NodeType != XmlNodeType.XmlDeclaration);

            ElementType elementType = ElementType.NotEmpty;
            if (node.NodeType == XmlNodeType.XmlDeclaration)
            {
                elementType = ElementType.Document;
                value = node.Value;
            }
            else if (!node.HasChildNodes && node.Value == null)
            {
                elementType = ElementType.Empty;
            }

            if (node.Name == "#document")
            {
                elementType = ElementType.Useless;
            }

            return new XmlElement(node.Name, value, attributes, node.ParentNode?.Name, noOfChildren, elementType);
        }

        private static List<XmlElement> ProcessChild(XmlNode node)
        {
            List<XmlElement> elements = new List<XmlElement> { ProcessNode(node) };

            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Text)
                {
                    elements.AddRange(ProcessChild(child));
                }
            }

            return elements;
        }

        private static string ConstructElement(XmlElement element, bool isEmpty)
        {
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append("<");
            stringBuilder.Append(element.Name);

            if (element.Attributes != null && element.Attributes.Count > 0)
            {
                foreach (KeyValuePair<string, string> attribute in element.Attributes)
                {
                    stringBuilder.Append(" ");
                    stringBuilder.Append(attribute.Key);
                    stringBuilder.Append("=");
                    stringBuilder.Append("\"");
                    stringBuilder.Append(attribute.Value);
                    stringBuilder.Append("\"");
                }
            }

            stringBuilder.Append(isEmpty ? "/>" : ">");
            return stringBuilder.ToString();
        }
    }
}
