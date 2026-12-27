using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace SimpleDataSerialization
{
    /// <summary>Converts values to and from text the way xml writes them, whatever the current culture is.</summary>
    internal static class XmlValue
    {
        private static readonly Dictionary<Type, Func<string, object>> Parsers = new Dictionary<Type, Func<string, object>>
        {
            [typeof(string)] = s => s,
            [typeof(bool)] = s => XmlConvert.ToBoolean(s),
            [typeof(char)] = s => XmlConvert.ToChar(s),
            [typeof(byte)] = s => XmlConvert.ToByte(s),
            [typeof(sbyte)] = s => XmlConvert.ToSByte(s),
            [typeof(short)] = s => XmlConvert.ToInt16(s),
            [typeof(ushort)] = s => XmlConvert.ToUInt16(s),
            [typeof(int)] = s => XmlConvert.ToInt32(s),
            [typeof(uint)] = s => XmlConvert.ToUInt32(s),
            [typeof(long)] = s => XmlConvert.ToInt64(s),
            [typeof(ulong)] = s => XmlConvert.ToUInt64(s),
            [typeof(float)] = s => XmlConvert.ToSingle(s),
            [typeof(double)] = s => XmlConvert.ToDouble(s),
            [typeof(decimal)] = s => XmlConvert.ToDecimal(s),
            [typeof(Guid)] = s => XmlConvert.ToGuid(s),
            [typeof(TimeSpan)] = s => XmlConvert.ToTimeSpan(s),
            [typeof(DateTime)] = s => XmlConvert.ToDateTime(s, XmlDateTimeSerializationMode.RoundtripKind),
            [typeof(DateTimeOffset)] = s => XmlConvert.ToDateTimeOffset(s),
        };

        /// <summary>The same types, read by the <c>Parse</c> methods of .NET.</summary>
        private static readonly Dictionary<Type, Func<string, IFormatProvider, object>> CultureParsers = new Dictionary<Type, Func<string, IFormatProvider, object>>
        {
            [typeof(string)] = (s, p) => s,
            [typeof(bool)] = (s, p) => s.Trim() == "1" || (s.Trim() != "0" && bool.Parse(s)),
            [typeof(char)] = (s, p) => char.Parse(s),
            [typeof(byte)] = (s, p) => byte.Parse(s, p),
            [typeof(sbyte)] = (s, p) => sbyte.Parse(s, p),
            [typeof(short)] = (s, p) => short.Parse(s, p),
            [typeof(ushort)] = (s, p) => ushort.Parse(s, p),
            [typeof(int)] = (s, p) => int.Parse(s, p),
            [typeof(uint)] = (s, p) => uint.Parse(s, p),
            [typeof(long)] = (s, p) => long.Parse(s, p),
            [typeof(ulong)] = (s, p) => ulong.Parse(s, p),
            [typeof(float)] = (s, p) => float.Parse(s, p),
            [typeof(double)] = (s, p) => double.Parse(s, p),
            [typeof(decimal)] = (s, p) => decimal.Parse(s, p),
            [typeof(Guid)] = (s, p) => Guid.Parse(s),
            [typeof(TimeSpan)] = (s, p) => TimeSpan.Parse(s, p),
            [typeof(DateTime)] = (s, p) => DateTime.Parse(s, p, DateTimeStyles.RoundtripKind),
            [typeof(DateTimeOffset)] = (s, p) => DateTimeOffset.Parse(s, p),
        };

        /// <param name="text">The text, or <c>null</c> if there is none.</param>
        /// <param name="source">What the text belongs to, for the exception message.</param>
        /// <param name="provider">The culture for the .NET formats, or <c>null</c> for the xml formats.</param>
        public static T Parse<T>(string text, string source, IFormatProvider provider = null)
        {
            Type type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            if (!type.IsEnum && !Parsers.ContainsKey(type))
            {
                throw NotSupported(type);
            }

            return Parse(text, source, type.Name, s =>
                (T)(type.IsEnum ? Enum.Parse(type, s, ignoreCase: provider != null)
                    : provider == null ? Parsers[type](s)
                    : CultureParsers[type](s, provider)));
        }

        public static T Parse<T>(string text, string source, Func<string, T> parse) => Parse(text, source, typeof(T).Name, parse);

        private static T Parse<T>(string text, string source, string typeName, Func<string, T> parse)
        {
            if (text == null)
            {
                return default(T) == null
                    ? default(T)
                    : throw new InvalidOperationException("There is no " + source + ". Use a nullable type if it is optional.");
            }

            try
            {
                return parse(text);
            }
            catch (Exception e) when (e is FormatException || e is OverflowException || e is ArgumentException)
            {
                throw new FormatException("The " + source + " is '" + text + "', which is not a valid " + typeName + ".", e);
            }
        }

        public static string Format<T>(T value)
        {
            switch (value)
            {
                case null: return null;
                case string x: return x;
                case Enum x: return x.ToString();
                case bool x: return XmlConvert.ToString(x);
                case char x: return XmlConvert.ToString(x);
                case byte x: return XmlConvert.ToString(x);
                case sbyte x: return XmlConvert.ToString(x);
                case short x: return XmlConvert.ToString(x);
                case ushort x: return XmlConvert.ToString(x);
                case int x: return XmlConvert.ToString(x);
                case uint x: return XmlConvert.ToString(x);
                case long x: return XmlConvert.ToString(x);
                case ulong x: return XmlConvert.ToString(x);
                case float x: return XmlConvert.ToString(x);
                case double x: return XmlConvert.ToString(x);
                case decimal x: return XmlConvert.ToString(x);
                case Guid x: return XmlConvert.ToString(x);
                case TimeSpan x: return XmlConvert.ToString(x);
                case DateTime x: return XmlConvert.ToString(x, XmlDateTimeSerializationMode.RoundtripKind);
                case DateTimeOffset x: return XmlConvert.ToString(x);
                default: throw NotSupported(value.GetType());
            }
        }

        private static NotSupportedException NotSupported(Type type) =>
            new NotSupportedException("Values of type " + type + " are not supported. Pass a function that parses the text, or set the text yourself.");
    }
}
