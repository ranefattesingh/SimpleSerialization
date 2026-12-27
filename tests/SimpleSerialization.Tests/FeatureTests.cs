using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using SimpleDataSerialization;
using Xunit;
using static SimpleDataSerialization.SerializationExtensions;

namespace SimpleSerialization.Tests
{
    /// <summary>Load, stream encodings, FindByPath, typed values and WriteToAsync.</summary>
    public class FeatureTests
    {
        private const string Text = "é € 😀 <&>";

        private static List<XmlEntry> WithEncoding(string encoding)
        {
            var a = new XmlEntry("a", Text).SetAttribute("x", Text);
            return new List<XmlEntry> { XmlEntry.Declaration("version=\"1.0\" encoding=\"" + encoding + "\""), a };
        }

        // --- encodings and Load ---

        [Theory]
        [InlineData("utf-8", "", 0x3C)]
        [InlineData("UTF-8", "", 0x3C)]
        [InlineData("utf-16", "", 0xFF)]
        [InlineData("iso-8859-1", "é &#x20AC; &#x1F600;", 0x3C)]
        [InlineData("us-ascii", "&#xE9; &#x20AC; &#x1F600;", 0x3C)]
        public void Streams_use_the_declared_encoding(string name, string expected, int firstByte)
        {
            foreach (XmlOutputFormatting formatting in Enum.GetValues(typeof(XmlOutputFormatting)))
            foreach (bool validate in new[] { true, false })
            {
                var stream = new MemoryStream();
                WithEncoding(name).WriteTo(stream, new XmlStringOptions { Formatting = formatting, Validate = validate });

                Assert.Equal(firstByte, stream.ToArray()[0]);
                Assert.Contains(expected, Encoding.GetEncoding(name).GetString(stream.ToArray()));

                stream.Position = 0;
                XmlEntry back = Load(stream).Last();
                Assert.True(stream.CanRead, "the stream must stay open");
                Assert.Equal(Text, back.Value);
                Assert.Equal(Text, back.Attributes["x"]);
            }
        }

        [Fact]
        public void Encoding_problems_throw_before_anything_is_written()
        {
            var stream = new MemoryStream();

            Assert.Throws<XmlException>(() => WithEncoding("no-such-encoding").WriteTo(stream));

            var comment = WithEncoding("us-ascii");
            comment.Add(XmlEntry.Comment("€"));
            Assert.Throws<XmlException>(() => comment.WriteTo(stream));

            var name = WithEncoding("us-ascii");
            name[1].Name = "é";
            Assert.Throws<XmlException>(() => name.WriteTo(stream));

            var twoRoots = WithEncoding("utf-16");
            twoRoots.Add(new XmlEntry("b"));
            Assert.Throws<XmlException>(() => twoRoots.WriteTo(stream));

            Assert.Equal(0, stream.Length);
        }

        [Fact]
        public void Load_reads_a_file()
        {
            string path = Path.GetTempFileName();
            try
            {
                using (FileStream file = File.Create(path))
                {
                    WithEncoding("utf-16").WriteTo(file);
                }

                Assert.Equal(Text, Load(path).Last().Value);
                Assert.Single(Load(path, new XmlListOptions()), e => e.Kind == XmlEntryKind.Element);
            }
            finally
            {
                File.Delete(path);
            }

            Assert.Throws<FileNotFoundException>(() => Load(path));
            Assert.Throws<ArgumentNullException>(() => Load((string)null));
            Assert.Throws<ArgumentNullException>(() => Load((Stream)null));
        }

        // --- paths ---

        [Theory]
        [InlineData("/r", "r")]
        [InlineData("/r/b", "1,2,3")]
        [InlineData("/r/b[2]", "2")]
        [InlineData("/r/b/t", "x,y")]
        [InlineData("/r/b[3]/t[1]", "y")]
        [InlineData("/r/b[4]", "")]
        [InlineData("/r/none/t", "")]
        [InlineData("/r/p:q", "z")]
        public void FindByPath_uses_names_and_positions(string path, string expected)
        {
            var list = Parse("<r id='r' xmlns:p='u'><b id='1'/><!--b--><b id='2'><t id='x'/></b><b id='3'><t id='y'/></b><p:q id='z'/></r>");

            var found = list.FindAllByPath(path);

            Assert.Equal(expected, string.Join(",", found.Select(e => e.Attributes["id"])));
            Assert.Same(found.FirstOrDefault(), list.FindByPath(path));
        }

        [Fact]
        public void FindByPath_finds_every_unedited_Path_and_follows_edits()
        {
            var list = Parse("<r><b/><c><b/><b/></c><b/></r>");
            Assert.All(list, e => Assert.Same(e, list.FindByPath(e.Path)));

            XmlEntry last = list.Last();
            list.RemoveAt(1);
            Assert.Same(last, list.FindByPath("/r/b[1]"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("/")]
        [InlineData("r")]
        [InlineData("//r")]
        [InlineData("/r/")]
        [InlineData("/r[0]")]
        [InlineData("/r[x]")]
        [InlineData("/r[1")]
        [InlineData("/r[")]
        [InlineData("/r[1]x")]
        [InlineData("/r/@id")]
        [InlineData("/*")]
        public void Invalid_paths_throw(string path)
        {
            Assert.Throws<ArgumentException>(() => Parse("<r/>").FindByPath(path));
        }

        // --- typed values ---

        private static void RoundTrip<T>(T value, string text)
        {
            XmlEntry entry = new XmlEntry("a").SetValue(value).SetAttribute("x", value);

            Assert.Equal(text, entry.Value);
            Assert.Equal(text, entry.Attributes["x"]);
            Assert.Equal(value, entry.GetValue<T>());
            Assert.Equal(value, entry.GetAttribute<T>("x"));
        }

        [Fact]
        public void Typed_values_do_not_depend_on_the_culture()
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            var comma = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            comma.NumberFormat.NumberDecimalSeparator = ",";
            comma.NumberFormat.NumberGroupSeparator = ".";
            comma.NumberFormat.NegativeSign = "~";
            CultureInfo.CurrentCulture = comma;
            try
            {
                RoundTrip(-5, "-5");
                RoundTrip((byte)5, "5");
                RoundTrip((sbyte)-5, "-5");
                RoundTrip((short)-5, "-5");
                RoundTrip((ushort)5, "5");
                RoundTrip(5u, "5");
                RoundTrip(long.MinValue, "-9223372036854775808");
                RoundTrip(5ul, "5");
                RoundTrip(1.5f, "1.5");
                RoundTrip(-1234.5, "-1234.5");
                RoundTrip(1234.50m, "1234.50");
                RoundTrip(true, "true");
                RoundTrip('x', "x");
                RoundTrip("x", "x");
                RoundTrip(Guid.Empty, "00000000-0000-0000-0000-000000000000");
                RoundTrip(TimeSpan.FromMinutes(90), "PT1H30M");
                RoundTrip(new DateTime(2024, 5, 31, 10, 0, 0, DateTimeKind.Utc), "2024-05-31T10:00:00Z");
                RoundTrip(new DateTimeOffset(2024, 5, 31, 10, 0, 0, TimeSpan.FromHours(2)), "2024-05-31T10:00:00+02:00");
                RoundTrip(DayOfWeek.Friday, "Friday");
                RoundTrip((int?)5, "5");
                RoundTrip((DayOfWeek?)DayOfWeek.Friday, "Friday");
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [Fact]
        public void Missing_and_invalid_typed_values()
        {
            var entry = new XmlEntry("a");
            Assert.Null(entry.GetValue<int?>());
            Assert.Null(entry.GetValue<string>());
            Assert.Null(entry.GetAttribute<int?>("x"));
            Assert.Throws<InvalidOperationException>(() => entry.GetValue<int>());
            Assert.Throws<InvalidOperationException>(() => entry.GetAttribute<int>("x"));
            Assert.Throws<ArgumentNullException>(() => entry.GetAttribute<int>(null));
            Assert.Throws<NotSupportedException>(() => entry.GetValue<Version>());
            Assert.Throws<NotSupportedException>(() => entry.SetValue(new Version(1, 0)));

            foreach (string text in new[] { "", "x", "1,5", "99999999999" })
            {
                entry.Value = text;
                Assert.Throws<FormatException>(() => entry.GetValue<int>());
            }

            Assert.Throws<FormatException>(() => entry.GetValue<Guid>());
            entry.Value = "Someday";
            Assert.Throws<FormatException>(() => entry.GetValue<DayOfWeek>());
            Assert.Null(entry.SetValue((int?)null).Value);
        }

        // --- async ---

        [Fact]
        public async Task WriteToAsync_gives_the_same_result_as_WriteTo()
        {
            var list = WithEncoding("utf-16");
            var expected = new MemoryStream();
            list.WriteTo(expected);

            var stream = new MemoryStream();
            await list.WriteToAsync(stream);
            Assert.Equal(expected.ToArray(), stream.ToArray());
            Assert.True(stream.CanWrite, "the stream must stay open");

            var writer = new StringWriter();
            await list.WriteToAsync(writer);
            Assert.Equal(list.ToXmlString(), writer.ToString());
        }

        [Fact]
        public async Task WriteToAsync_can_be_cancelled_and_checks_arguments()
        {
            var list = WithEncoding("utf-8");
            var cancelled = new CancellationToken(canceled: true);
            var stream = new MemoryStream();
            var writer = new StringWriter();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => list.WriteToAsync(stream, null, cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => list.WriteToAsync(writer, null, cancelled));
            await Assert.ThrowsAsync<ArgumentNullException>(() => list.WriteToAsync((Stream)null));
            await Assert.ThrowsAsync<ArgumentNullException>(() => list.WriteToAsync((TextWriter)null));
            await Assert.ThrowsAsync<ArgumentNullException>(() => ((List<XmlEntry>)null).WriteToAsync(stream));
            Assert.Equal(0, stream.Length);
            Assert.Equal("", writer.ToString());
        }
    }
}
