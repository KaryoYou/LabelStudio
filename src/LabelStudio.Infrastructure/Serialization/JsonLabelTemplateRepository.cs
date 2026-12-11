using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using LabelStudio.Application.Abstractions;
using LabelStudio.Domain.Models;

namespace LabelStudio.Infrastructure.Serialization
{
    public sealed class JsonLabelTemplateRepository : ILabelTemplateRepository
    {
        private const string DomainNamespace = "LabelStudio.Domain.Models.";

        private static readonly string[] LegacyNamespaces =
        {
            "ComfortAuxiliaryTool.Controls.Forms.LabelDesigner.",
            "ComfortAuxiliaryTool.Controls.UserControls.LabelDesigner.",
            "QRLabelDesigner.Domain.Models."
        };

        private static readonly HashSet<string> AllowedTypeNames = new HashSet<string>(StringComparer.Ordinal)
        {
            DomainNamespace + "LabelTemplate",
            DomainNamespace + "CanvasSettings",
            DomainNamespace + "PrintSettings",
            DomainNamespace + "TextElement",
            DomainNamespace + "QrCodeElement",
            DomainNamespace + "BarcodeElement",
            DomainNamespace + "ImageElement"
        };

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            TypeNameHandling = TypeNameHandling.Objects,
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            Converters = { new StringEnumConverter() },
            SerializationBinder = new DomainSerializationBinder()
        };

        public LabelTemplate Load(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("模板路径不能为空。", nameof(filePath));
            if (!File.Exists(filePath)) throw new FileNotFoundException("找不到标签模板文件。", filePath);

            string json = File.ReadAllText(filePath, Encoding.UTF8).Trim('\uFEFF', '\u200B');
            try
            {
                var template = JsonConvert.DeserializeObject<LabelTemplate>(json, Settings);
                if (template == null) throw new JsonSerializationException("模板内容为空。");
                template.Normalize();
                return template;
            }
            catch (Exception ex) when (!(ex is JsonSerializationException))
            {
                throw new JsonSerializationException("模板 JSON 解析失败，请检查文件是否被改动。", ex);
            }
        }

        public void Save(LabelTemplate template, string filePath)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("模板路径不能为空。", nameof(filePath));

            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

            string json = JsonConvert.SerializeObject(template, Settings);
            File.WriteAllText(filePath, json, new UTF8Encoding(false));
        }

        public LabelElement CloneElement(LabelElement element)
        {
            if (element == null) throw new ArgumentNullException(nameof(element));
            string json = JsonConvert.SerializeObject(element, Settings);
            var clone = JsonConvert.DeserializeObject<LabelElement>(json, Settings);
            if (clone == null) throw new JsonSerializationException("元素复制失败。");
            clone.Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            clone.X += 3;
            clone.Y += 3;
            if (!string.IsNullOrWhiteSpace(clone.Name))
                clone.Name = clone.Name.Replace("(副本)", string.Empty) + "(副本)";
            return clone;
        }

        private sealed class DomainSerializationBinder : ISerializationBinder
        {
            public Type BindToType(string assemblyName, string typeName)
            {
                string normalized = NormalizeTypeName(typeName);
                if (string.IsNullOrWhiteSpace(normalized) || !AllowedTypeNames.Contains(normalized))
                    throw new JsonSerializationException($"标签模板包含不允许的类型：{typeName}");

                Type type = typeof(LabelTemplate).Assembly.GetType(normalized, false);
                if (type == null)
                    throw new JsonSerializationException($"无法加载标签模板类型：{normalized}");
                return type;
            }

            public void BindToName(Type serializedType, out string assemblyName, out string typeName)
            {
                assemblyName = null;
                typeName = serializedType.FullName;
            }

            private static string NormalizeTypeName(string typeName)
            {
                if (string.IsNullOrWhiteSpace(typeName)) return null;
                foreach (string legacy in LegacyNamespaces)
                {
                    if (typeName.StartsWith(legacy, StringComparison.Ordinal))
                        return DomainNamespace + typeName.Substring(legacy.Length);
                }
                return typeName;
            }
        }
    }
}
