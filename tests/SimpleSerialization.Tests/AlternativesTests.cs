using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.XPath;
using SimpleDataSerialization;
using Xunit;
using static SimpleDataSerialization.SerializationExtensions;

namespace SimpleSerialization.Tests
{
    /// <summary>XPath, the index, typed values in other formats, and streaming.</summary>
    public class AlternativesTests
    {
        private const string Books = "<books xmlns:p='urn:p'><!--c--><book id='1'><price>5</price></book>x<book id='2'><price>15</price><p:tag/></book></books>";

        // --- XPath ---

        [Theory]
        [InlineData("//book[@id='2' and price > 10]", "/books/book[2]")]
        [InlineData("/books/book[last()]/price", "/books/book[2]/price")]
        [InlineData("//price/..", "/books/book[1],/books/book[2]")]
        [InlineData("//p:tag", "/books/book[2]/p:tag")]
        [InlineData("//none", "")]
        public void SelectByXPath_returns_the_entries_themselves(string xpath, string paths)
        {
            var list = Parse(Books);

            var found = list.SelectByXPath(xpath);

            Assert.Equal(paths, string.Join(",", found.Select(e => e.Path)));
            Assert.All(found, e => Assert.Contains(e, list));
        }

        [Fact]
        public void SelectByXPath_sees_edits_and_list_order()
        {
            var list = Parse(Books);
            list.Add(new XmlEntry("book") { Parent = list[0] }.SetAttribute("id", "R&D"));
            list.Reverse();

            Assert.Equal(new[] { "R&D", "2", "1" }, list.SelectByXPath("//book").Select(e => e.Attributes["id"]));
            Assert.Same(list[0], list.SelectByXPath("//book[@id='R&D']").Single());
        }

        [Fact]
        public void SelectByXPath_with_a_default_namespace()
        {
            var list = Parse("<a xmlns='urn:a'><b/></a>");
            var namespaces = new XmlNamespaceManager(new NameTable());
            namespaces.AddNamespace("x", "urn:a");

            Assert.Empty(list.SelectByXPath("//b"));
            Assert.Same(list[1], list.SelectByXPath("//x:b", namespaces).Single());
        }

        [Fact]
        public void SelectByXPath_ignores_elements_inside_entities()
        {
            var list = Parse("<!DOCTYPE a [<!ENTITY e '<b/>'>]><a>&e;<b/><c/></a>");

            Assert.Same(list.Single(e => e.Name == "b"), list.SelectByXPath("//b").Single());
            Assert.Same(list.Single(e => e.Name == "c"), list.SelectByXPath("//c").Single());
        }

        [Fact]
        public void SelectByXPath_errors()
        {
            var list = Parse(Books);

            Assert.Throws<XPathException>(() => list.SelectByXPath("//["));
            Assert.Throws<ArgumentException>(() => list.SelectByXPath("//@id"));
            Assert.Throws<ArgumentNullException>(() => list.SelectByXPath(null));
            Assert.Throws<ArgumentNullException>(() => ((List<XmlEntry>)null).SelectByXPath("/a"));
        }

        [Fact]
        public void SelectByXPath_matches_XmlDocument_on_many_elements()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var random = new Random(seed);
                var list = new List<XmlEntry> { new XmlEntry("e0").SetAttribute("n", 0) };
                for (int i = 1; i < 40; i++)
                {
                    list.Add(new XmlEntry("e" + random.Next(3)) { Parent = list[random.Next(i)] }.SetAttribute("n", i));
                }

                foreach (string xpath in new[] { "//e1", "//e1/e2", "//e0[e1]", "//e2[position()=1]", "//*[@n mod 2 = 0]/parent::*" })
                {
                    var expected = list.ToXmlDocument().SelectNodes(xpath).Cast<System.Xml.XmlElement>().Select(e => e.GetAttribute("n"));
                    Assert.Equal(expected, list.SelectByXPath(xpath).Select(e => e.Attributes["n"]));
                }
            }
        }

        // --- index ---

        [Fact]
        public void Index_gives_the_same_results_as_the_list()
        {
            var list = Parse(Books);
            XmlListIndex index = list.CreateIndex();

            foreach (string path in new[] { "/books", "/books/book", "/books/book[2]/price", "/books/book/price", "/x", "/books/book[9]" })
            {
                Assert.Equal(list.FindAllByPath(path), index.FindAllByPath(path));
                Assert.Same(list.FindByPath(path), index.FindByPath(path));
            }

            Assert.All(list, e => Assert.Equal(list.GetChildren(e), index.GetChildren(e)));
            Assert.All(list, e => Assert.Equal(list.GetSubtree(e), index.GetSubtree(e)));
            Assert.Throws<ArgumentException>(() => index.GetChildren(new XmlEntry("a")));
            Assert.Throws<ArgumentNullException>(() => index.GetSubtree(null));
            Assert.Throws<ArgumentNullException>(() => ((List<XmlEntry>)null).CreateIndex());
        }

        [Fact]
        public void Index_makes_many_lookups_in_a_large_list_practical()
        {
            const int count = 50000;
            var root = new XmlEntry("r");
            var list = new List<XmlEntry> { root };
            list.AddRange(Enumerable.Range(0, count).Select(_ => new XmlEntry("b") { Parent = root }));

            // Would be 2.5 billion steps if each lookup went through the list.
            XmlListIndex index = list.CreateIndex();
            for (int i = 1; i <= count; i++)
            {
                Assert.Same(list[i], index.FindByPath("/r/b[" + i.ToString(CultureInfo.InvariantCulture) + "]"));
            }
        }

        // --- typed values ---

        [Fact]
        public void Values_in_the_formats_of_a_culture()
        {
            var german = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            german.NumberFormat.NumberDecimalSeparator = ",";
            german.NumberFormat.NumberGroupSeparator = ".";
            german.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy";
            german.DateTimeFormat.DateSeparator = ".";
            CultureInfo invariant = CultureInfo.InvariantCulture;

            Assert.True(new XmlEntry("a", "True").GetValue<bool>(invariant));
            Assert.True(new XmlEntry("a", "1").GetValue<bool>(invariant));
            Assert.False(new XmlEntry("a", "0").GetValue<bool>(invariant));
            Assert.Equal(1234.5m, new XmlEntry("a", "1.234,50").GetValue<decimal>(german));
            Assert.Equal(new DateTime(2024, 5, 31), new XmlEntry("a", "31.05.2024").GetValue<DateTime>(german));
            Assert.Equal(TimeSpan.FromMinutes(90), new XmlEntry("a", "01:30:00").GetValue<TimeSpan>(invariant));
            Assert.Equal(DayOfWeek.Friday, new XmlEntry("a", "friday").GetValue<DayOfWeek>(invariant));
            Assert.Equal(1.5, new XmlEntry("a").SetAttribute("x", "1,5").GetAttribute<double?>("x", german));
            Assert.Null(new XmlEntry("a").GetValue<int?>(invariant));

            Assert.Throws<FormatException>(() => new XmlEntry("a", "yes").GetValue<bool>(invariant));
            Assert.Throws<InvalidOperationException>(() => new XmlEntry("a").GetValue<int>(invariant));
            Assert.Throws<ArgumentNullException>(() => new XmlEntry("a", "1").GetValue<int>((IFormatProvider)null));
        }

        [Fact]
        public void Values_with_an_own_parser()
        {
            XmlEntry entry = new XmlEntry("a", "1.2.3").SetAttribute("x", "yes");

            Assert.Equal(new Version(1, 2, 3), entry.GetValue(Version.Parse));
            Assert.True(entry.GetAttribute("x", s => s == "yes"));
            Assert.Null(new XmlEntry("a").GetValue(Version.Parse));
            Assert.Throws<FormatException>(() => new XmlEntry("a", "?").GetValue(Version.Parse));
            Assert.Throws<ArgumentNullException>(() => entry.GetValue((Func<string, int>)null));
            Assert.Throws<ArgumentNullException>(() => entry.GetAttribute(null, Version.Parse));
        }

        [Fact]
        public void Values_written_in_a_format()
        {
            var date = new DateTime(2024, 5, 31);

            XmlEntry entry = new XmlEntry("a").SetValue(date, "dd/MM/yyyy").SetAttribute("x", 1234.5m, "N2");

            Assert.Equal("31/05/2024", entry.Value);
            Assert.Equal("1,234.50", entry.Attributes["x"]);
            Assert.Equal(date, entry.GetValue(s => DateTime.ParseExact(s, "dd/MM/yyyy", CultureInfo.InvariantCulture)));
        }

        // --- streaming ---

        private static List<XmlEntry> Large()
        {
            var root = new XmlEntry("r");
            var list = new List<XmlEntry> { root };
            list.AddRange(Enumerable.Range(0, 20000).Select(i => new XmlEntry("item", "é 😀 <" + i) { Parent = root }));
            return list;
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Async_writing_is_streamed_and_never_synchronous(bool validate)
        {
            var list = Large();
            var options = new XmlStringOptions { Validate = validate };
            var stream = new AsyncOnlyStream();

            await list.WriteToAsync(stream, options);

            Assert.Equal(list.ToXmlString(), new System.Text.UTF8Encoding(false).GetString(stream.Written.ToArray()));
            Assert.True(stream.Writes > 10, "expected many small writes");
            Assert.True(stream.LargestWrite < 100000, "largest write: " + stream.LargestWrite);
        }

        [Fact]
        public async Task Async_writing_can_be_cancelled_halfway()
        {
            var cancellation = new CancellationTokenSource();
            var stream = new AsyncOnlyStream { OnWrite = () => cancellation.Cancel() };

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Large().WriteToAsync(stream, null, cancellation.Token));

            Assert.InRange(stream.Written.Length, 1, 200000);
        }

        [Fact]
        public async Task Validation_happens_before_the_first_write()
        {
            var list = Large();
            list.Add(new XmlEntry("second-root"));
            var stream = new AsyncOnlyStream();

            await Assert.ThrowsAsync<XmlException>(() => list.WriteToAsync(stream));
            Assert.Throws<XmlException>(() => list.WriteTo(stream));
            Assert.Throws<XmlException>(() => list.WriteTo(new StreamWriter(stream)));

            Assert.Equal(0, stream.Writes);
        }

        /// <summary>Refuses synchronous use, like an ASP.NET Core response.</summary>
        private sealed class AsyncOnlyStream : Stream
        {
            public MemoryStream Written { get; } = new MemoryStream();

            public int Writes { get; private set; }

            public int LargestWrite { get; private set; }

            public Action OnWrite { get; set; }

            public override bool CanRead => false;

            public override bool CanSeek => false;

            public override bool CanWrite => true;

            public override long Length => throw new NotSupportedException();

            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

            public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                await Task.Yield();
                Written.Write(buffer, offset, count);
                Writes++;
                LargestWrite = Math.Max(LargestWrite, count);
                OnWrite?.Invoke();
            }

            public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public override void Flush() => throw new InvalidOperationException("Synchronous flush");

            public override void Write(byte[] buffer, int offset, int count) => throw new InvalidOperationException("Synchronous write");

            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();
        }
    }
}
