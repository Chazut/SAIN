using System.Reflection;
using SAIN.Preset.Shared.Attributes;

namespace SAINServerMod.Utils;

public static class SettingsCopier
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public;

    public static bool ShouldCopyDefault(FieldInfo field)
    {
        return field.GetCustomAttribute<CopyValueAttribute>() != null;
    }

    public static void CopyValues(object source, object target, Func<FieldInfo, bool>? shouldCopyField = null)
    {
        foreach (FieldInfo targetCategory in target.GetType().GetFields(Flags))
        {
#if SPT5
            if (!TryGetMemberValue(source, targetCategory.Name, out object? sourceCategory) || sourceCategory == null)
#else
            if (!TryGetMemberValue(source, targetCategory.Name, out object sourceCategory) || sourceCategory == null)
#endif
            {
                continue;
            }

#if SPT5
            if (targetCategory.GetValue(target) is not { } targetCategoryObj)
            {
                continue;
            }
#else
            object targetCategoryObj = targetCategory.GetValue(target);
#endif

            foreach (FieldInfo targetVar in targetCategory.FieldType.GetFields(Flags))
            {
                if (shouldCopyField != null && !shouldCopyField(targetVar))
                {
                    continue;
                }

#if SPT5
                if (!TryGetMemberValue(sourceCategory, targetVar.Name, out object? value) || value == null)
#else
                if (!TryGetMemberValue(sourceCategory, targetVar.Name, out object value) || value == null)
#endif
                {
                    // Not present, or an unset nullable on the server: keep SAIN's default.
                    continue;
                }

                targetVar.SetValue(targetCategoryObj, value);
            }
        }
    }

#if SPT5
    private static bool TryGetMemberValue(object obj, string name, out object? value)
#else
    private static bool TryGetMemberValue(object obj, string name, out object value)
#endif
    {
        Type type = obj.GetType();

#if SPT5
        FieldInfo? field = type.GetField(name, Flags);
#else
        FieldInfo field = type.GetField(name, Flags);
#endif
        if (field != null)
        {
            value = field.GetValue(obj);
            return true;
        }

#if SPT5
        PropertyInfo? property = type.GetProperty(name, Flags);
#else
        PropertyInfo property = type.GetProperty(name, Flags);
#endif
        if (property != null && property.CanRead)
        {
            value = property.GetValue(obj);
            return true;
        }

        value = null;
        return false;
    }
}
