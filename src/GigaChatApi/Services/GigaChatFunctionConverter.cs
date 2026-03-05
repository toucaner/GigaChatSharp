using GigaChatSharp.Models;
using Microsoft.SemanticKernel;

namespace GigaChatSharp.Services;

/// <summary>
/// Converts Semantic Kernel plugin/function metadata to GigaChat API function format.
/// </summary>
internal static class GigaChatFunctionConverter
{
    /// <summary>
    /// Разделитель между именем плагина и функции в полном имени (формат "PluginName-function_name").
    /// </summary>
    public const char PluginFunctionSeparator = '-';

    /// <summary>
    /// Collects all functions from the kernel's plugins and converts them to GigaChat function descriptions.
    /// </summary>
    public static IList<GigaChatFunction> FromKernel(Kernel kernel)
    {
        var list = new List<GigaChatFunction>();
        foreach (var plugin in kernel.Plugins)
        {
            foreach (var metadata in plugin.GetFunctionsMetadata())
            {
                var giga = FromMetadata(plugin.Name, metadata);
                if (giga != null)
                    list.Add(giga);
            }
        }

        return list;
    }

    /// <summary>
    /// Converts a single function metadata to GigaChat function (name: PluginName-function_name).
    /// </summary>
    private static GigaChatFunction? FromMetadata(string pluginName, KernelFunctionMetadata metadata)
    {
        var name = string.IsNullOrEmpty(pluginName)
            ? metadata.Name
            : $"{pluginName}{PluginFunctionSeparator}{metadata.Name}";

        var parameters = BuildParameters(metadata.Parameters);
        if (parameters == null && metadata.Parameters.Count > 0)
            parameters = new GigaChatFunctionParameters
                { Type = "object", Properties = new Dictionary<string, object?>(), Required = new List<string>() };

        if (parameters == null)
            parameters = new GigaChatFunctionParameters
                { Type = "object", Properties = new Dictionary<string, object?>(), Required = new List<string>() };

        return new GigaChatFunction
        {
            Name = name,
            Description = metadata.Description,
            Parameters = parameters
        };
    }

    private static GigaChatFunctionParameters? BuildParameters(IReadOnlyList<KernelParameterMetadata> parameters)
    {
        if (parameters.Count == 0)
            return new GigaChatFunctionParameters
                { Type = "object", Properties = new Dictionary<string, object?>(), Required = new List<string>() };

        var properties = new Dictionary<string, object?>();
        var required = new List<string>();

        foreach (var p in parameters)
        {
            var paramType = GetParameterType(p);
            var prop = new Dictionary<string, object?>
            {
                ["type"] = paramType,
                ["description"] = p.Description ?? string.Empty
            };
            properties[p.Name] = prop;
            if (p.IsRequired)
                required.Add(p.Name);
        }

        return new GigaChatFunctionParameters
        {
            Type = "object",
            Properties = properties,
            Required = required.Count > 0 ? required : null
        };
    }

    private static string GetParameterType(KernelParameterMetadata p)
    {
        try
        {
            var type = p.ParameterType;
            return MapParameterType(type);
        }
        catch
        {
            return "string";
        }
    }

    private static string MapParameterType(Type? type)
    {
        if (type == null) return "string";
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(int) || t == typeof(long) || t == typeof(short)) return "integer";
        if (t == typeof(float) || t == typeof(double) || t == typeof(decimal)) return "number";
        if (t == typeof(bool)) return "boolean";
        if (t == typeof(string) || t == typeof(char)) return "string";
        if (t.IsArray) return "array";
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>)) return "array";
        return "object";
    }
}
