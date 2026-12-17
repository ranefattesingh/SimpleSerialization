using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using SimpleDataSerialization;
using SimpleDataSerialization.Models;
using Xunit;
using XmlElement = SimpleDataSerialization.Models.XmlElement;

namespace SimpleSerialization.Tests
{
    /// <summary>
    /// Every public member of 1.0.4 must still exist with the same signature.
    /// Adding new members is allowed; removing, renaming or changing these is a
    /// breaking change and is not allowed in 1.x (docs/roadmap.md, rule 1).
    /// </summary>
    public class PublicApiTests
    {
        private static readonly Assembly Library = typeof(SerializationExtensions).Assembly;

        [Fact]
        public void Assembly_identity_is_unchanged()
        {
            AssemblyName name = Library.GetName();

            Assert.Equal("SimpleDataSerialization", name.Name);
            // Must stay 1.0.0.0 so .NET Framework consumers need no binding redirects.
            Assert.Equal(new Version(1, 0, 0, 0), name.Version);
        }

        [Fact]
        public void Version_1_0_4_public_types_still_exist()
        {
            var types = Library.GetExportedTypes().Select(t => t.FullName).ToList();

            Assert.Contains("SimpleDataSerialization.SerializationExtensions", types);
            Assert.Contains("SimpleDataSerialization.Models.XmlElement", types);
            Assert.Contains("SimpleDataSerialization.Models.ElementType", types);
        }

        [Fact]
        public void SerializationExtensions_is_a_static_class()
        {
            Type type = typeof(SerializationExtensions);

            Assert.True(type.IsAbstract && type.IsSealed, "must stay static");
        }

        [Theory]
        [InlineData("ToList", typeof(XmlDocument), typeof(List<XmlElement>))]
        [InlineData("ToXmlString", typeof(List<XmlElement>), typeof(string))]
        [InlineData("ToXmlDocument", typeof(List<XmlElement>), typeof(XmlDocument))]
        public void Extension_method_signatures_are_unchanged(string name, Type parameter, Type returns)
        {
            MethodInfo method = typeof(SerializationExtensions).GetMethod(
                name, BindingFlags.Public | BindingFlags.Static, null, new[] { parameter }, null);

            Assert.NotNull(method);
            Assert.Equal(returns, method.ReturnType);
            Assert.True(method.IsDefined(typeof(ExtensionAttribute), false), $"{name} must stay an extension method");
        }

        [Fact]
        public void XmlElement_constructor_signature_is_unchanged()
        {
            ConstructorInfo ctor = typeof(XmlElement).GetConstructor(new[]
            {
                typeof(string), typeof(string), typeof(IDictionary<string, string>),
                typeof(string), typeof(int), typeof(ElementType),
            });

            Assert.NotNull(ctor);
            Assert.True(ctor.IsPublic);
            Assert.Equal(
                new[] { "name", "value", "attributes", "parent", "noOfChildren", "elementType" },
                ctor.GetParameters().Select(p => p.Name)); // names matter for callers using named arguments
        }

        [Theory]
        [InlineData("Name", typeof(string))]
        [InlineData("Value", typeof(string))]
        [InlineData("Attributes", typeof(IDictionary<string, string>))]
        [InlineData("Parent", typeof(string))]
        public void XmlElement_public_properties_are_unchanged(string name, Type type)
        {
            PropertyInfo property = typeof(XmlElement).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

            Assert.NotNull(property);
            Assert.Equal(type, property.PropertyType);
            Assert.True(property.GetMethod?.IsPublic, $"{name} getter must stay public");
            Assert.True(property.SetMethod?.IsPublic, $"{name} setter must stay public");
        }

        [Fact]
        public void XmlElement_is_a_public_unsealed_class()
        {
            Type type = typeof(XmlElement);

            Assert.True(type.IsClass);
            Assert.False(type.IsSealed, "sealing would break subclasses");
        }

        [Theory]
        [InlineData("NoOfChildren", typeof(int))]
        [InlineData("ElementType", typeof(ElementType))]
        [InlineData("Depth", typeof(int))]
        [InlineData("Path", typeof(string))]
        public void XmlElement_structure_properties_are_readable_but_not_settable(string name, Type type)
        {
            PropertyInfo property = typeof(XmlElement).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

            Assert.NotNull(property);
            Assert.Equal(type, property.PropertyType);
            Assert.True(property.GetMethod.IsPublic);
            Assert.False(property.SetMethod?.IsPublic ?? false, "not settable from outside, so the counts stay consistent");
        }

        [Fact]
        public void Version_1_1_additions_are_not_extension_methods_on_string_or_hidden_by_List()
        {
            // Roadmap rule 4: no new name may hide or be hidden by an existing one.
            var extensions = typeof(SerializationExtensions)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.IsDefined(typeof(ExtensionAttribute), false))
                .ToList();

            Assert.DoesNotContain(extensions, m => m.GetParameters()[0].ParameterType == typeof(string));

            var listMethods = typeof(List<XmlElement>).GetMethods().Select(m => m.Name).ToList();
            Assert.DoesNotContain(extensions, m => m.GetParameters()[0].ParameterType == typeof(List<XmlElement>) && listMethods.Contains(m.Name));
        }

        [Fact]
        public void ElementType_members_are_unchanged()
        {
            var members = Enum.GetNames(typeof(ElementType))
                .ToDictionary(n => n, n => (int)Enum.Parse(typeof(ElementType), n));

            Assert.Equal(0, members["Empty"]);
            Assert.Equal(1, members["NotEmpty"]);
            Assert.Equal(2, members["Document"]);
            Assert.Equal(3, members["Useless"]);
            Assert.Equal(typeof(int), Enum.GetUnderlyingType(typeof(ElementType)));
        }
    }
}
