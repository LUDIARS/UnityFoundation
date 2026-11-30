using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Foundation.PlayMode;

namespace Foundation.PlayMode.Editor
{
    internal static class PlayModeStaticAudit
    {
        internal static IEnumerable<FieldInfo> FindUncoveredFields(
            IEnumerable<Type> types, IEnumerable<MethodInfo> resetMethods)
        {
            var resetFields = new HashSet<(Type owner, string name)>(resetMethods
                .Where(FoundationPlayModeReset.IsResetMethod)
                .SelectMany(method => method.GetCustomAttribute<PlayModeResetAttribute>().Fields
                    .Select(fieldName => (method.DeclaringType, fieldName))));

            return types
                .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), false))
                .SelectMany(type => type.GetFields(
                    BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .Where(field => IsUncoveredField(field) &&
                    !resetFields.Contains((field.DeclaringType, GetFieldName(field))))
                .OrderBy(field => field.DeclaringType.FullName, StringComparer.Ordinal)
                .ThenBy(GetFieldName, StringComparer.Ordinal);
        }

        internal static string GetFieldName(FieldInfo field)
        {
            const string suffix = ">k__BackingField";
            var name = field.Name;
            return name.StartsWith("<", StringComparison.Ordinal) && name.EndsWith(suffix, StringComparison.Ordinal)
                ? name.Substring(1, name.Length - suffix.Length - 1)
                : name;
        }

        private static bool IsUncoveredField(FieldInfo field)
        {
            return !field.IsInitOnly && !field.IsLiteral &&
                   string.IsNullOrWhiteSpace(field.GetCustomAttribute<PlayModeResetIgnoreAttribute>()?.Reason);
        }
    }
}
