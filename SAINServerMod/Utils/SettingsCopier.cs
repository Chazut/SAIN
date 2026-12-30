using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using SAIN.Preset.Shared.Attributes;

namespace SAINServerMod.Utils;

public static class SettingsCopier
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public;

    public static bool ShouldCopyDefault(FieldInfo field)
    {
        return field.GetCustomAttribute<CopyValueAttribute>() != null;
    }

    /// <summary>
    /// Copies the matching values from the server's bot settings. Fields that no server member matches, by C# name or JSON name,
    /// or whose value can't be converted, are added to <paramref name="unmatched"/>.
    /// </summary>
    public static void CopyValues(
        object source,
        object target,
        Func<FieldInfo, bool>? shouldCopyField = null,
        ISet<string>? unmatched = null
    )
    {
        foreach (FieldInfo targetCategory in target.GetType().GetFields(Flags))
        {
            MemberInfo? categoryMember = FindMember(source.GetType(), targetCategory.Name);
            object? sourceCategory = categoryMember == null ? null : GetValue(categoryMember, source);
            if (categoryMember != null && sourceCategory == null)
            {
                // This bot type has no values for the category: keep SAIN's defaults.
                continue;
            }

            if (targetCategory.GetValue(target) is not { } targetCategoryObj)
            {
                continue;
            }

            foreach (FieldInfo targetVar in targetCategory.FieldType.GetFields(Flags))
            {
                if (shouldCopyField != null && !shouldCopyField(targetVar))
                {
                    continue;
                }

                MemberInfo? member = sourceCategory == null ? null : FindMember(sourceCategory.GetType(), targetVar.Name);
                if (member == null)
                {
                    unmatched?.Add($"{targetCategory.Name}.{targetVar.Name}");
                    continue;
                }

                object? value = GetValue(member, sourceCategory!);
                if (value == null)
                {
                    // An unset nullable on the server: keep SAIN's default.
                    continue;
                }

                if (TryConvert(value, targetVar.FieldType, out object? converted))
                {
                    targetVar.SetValue(targetCategoryObj, converted);
                }
                else
                {
                    unmatched?.Add($"{targetCategory.Name}.{targetVar.Name}");
                }
            }
        }
    }

    // The same few names are looked up for every bot type and difficulty.
    private static readonly ConcurrentDictionary<(Type, string), MemberInfo?> _members = new();

    // SPT's server names some members in C# style and keeps the game's name (MAX_AIM_TIME) as the JSON name.
    private static MemberInfo? FindMember(Type type, string name)
    {
        return _members.GetOrAdd(
            (type, name),
            static key =>
                (MemberInfo?)key.Item1.GetField(key.Item2, Flags)
                ?? ReadableProperty(key.Item1.GetProperty(key.Item2, Flags))
                ?? key.Item1.GetMembers(Flags)
                    .FirstOrDefault(member =>
                        (member is FieldInfo || (member is PropertyInfo property && ReadableProperty(property) != null))
                        && member.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name == key.Item2
                    )
        );
    }

    private static PropertyInfo? ReadableProperty(PropertyInfo? property)
    {
        return property is { CanRead: true } ? property : null;
    }

    private static object? GetValue(MemberInfo member, object obj)
    {
        return member is FieldInfo field ? field.GetValue(obj) : ((PropertyInfo)member).GetValue(obj);
    }

    // A boxed nullable is already its plain value, so only the number type can differ.
    private static bool TryConvert(object value, Type type, out object? converted)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsInstanceOfType(value))
        {
            converted = value;
            return true;
        }

        converted = null;
        if (!IsNumber(value.GetType()) || !IsNumber(type))
        {
            return false;
        }

        try
        {
            converted = Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private static bool IsNumber(Type type)
    {
        return !type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;
    }
}
