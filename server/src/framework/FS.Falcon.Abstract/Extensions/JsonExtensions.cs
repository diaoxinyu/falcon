using System.Runtime.Serialization.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Unicode;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace JW.Gazelle.Abstract.Extensions
{
    /// <summary>
    ///     Json辅助扩展操作
    /// </summary>
    public static class JsonExtensions
    {
        public static JsonSerializerOptions _options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,// 兼容反序列化 忽略大小写
            WriteIndented = false,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            ReferenceHandler = ReferenceHandler.IgnoreCycles
        };

        /// <summary>
        /// 序列化为Json字符串
        /// </summary>
        public static string ToJson(this object? item, JsonSerializerOptions? options = null)
        {
            if (item == null)
            {
                return null;
            }
            // 兼容 newtonsoft jobject 无法正确 ToJson问题（主要是hangfire用的是 newtonsfot 做json操作）
           
            return JsonSerializer.Serialize(item, options ?? _options);

        }

        /// <summary>
        /// 不使用 驼峰格式，原始字段名称 json
        /// </summary>
        public static string ToJsonWithNotCamelCase(this object? item)
        {
            if (item == null)
            {
                return null;
            }

            return JsonSerializer.Serialize(item, new JsonSerializerOptions
            {
                PropertyNamingPolicy = null,
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
                ReferenceHandler = ReferenceHandler.IgnoreCycles
            });

        }

        public static string ToDefaultJson(this object? item)
        {
            DataContractJsonSerializer serilializer = new DataContractJsonSerializer(item.GetType());
            using (Stream stream = new MemoryStream())
            {
                serilializer.WriteObject(stream, item);
                stream.Flush();
                stream.Position = 0;
                StreamReader reader = new(stream);
                return reader.ReadToEnd();              
            }

        }
        public static T Deserialize<T>(Stream stream)
        {
            DataContractJsonSerializer serilializer = new DataContractJsonSerializer(typeof(T));
            return (T)serilializer.ReadObject(stream);
        }

        public static T Deserialize<T>(string json)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                StreamWriter writer = new(stream);
                writer.Write(json);
                writer.Flush();
                stream.Position = 0;
                T result = Deserialize<T>(stream);
                return result;
            }
        }



        public static object Deserialize(string json,Type tagetType)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                StreamWriter writer = new(stream);
                writer.Write(json);
                writer.Flush();
                stream.Position = 0;

          

                var result = Deserialize(stream, tagetType);
                return result;
            }
        }
        public static object Deserialize(Stream stream, Type tagetType)
        {
            DataContractJsonSerializer serilializer = new DataContractJsonSerializer(tagetType);
            return serilializer.ReadObject(stream);
        }

        /// <summary>
        /// Json字符串反序列化对象
        /// </summary>
        public static T? FromJsonToObj<T>(this string jsonString, JsonSerializerOptions? options = null)
        {
            return JsonSerializer.Deserialize<T>(jsonString, options ?? _options);
        }

        /// <summary>
        /// Json字符串反序列化对象
        /// </summary>
        public static object? FromJsonToObj(this string value, Type type, JsonSerializerOptions? options = null)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }
            return value != null ? JsonSerializer.Deserialize(value, type, options ?? _options) : null;
        }
    }
}
