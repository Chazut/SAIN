using System;
using System.Reflection;

namespace SAIN.Preset.Shared.GlobalSettings;

public static class CloneSettingsClass
{
    public static void CopyFields(object original, object clone)
    {
        Type type = original.GetType();
#if SPT5
        // Instance fields only: static fields are shared, so copying them did nothing, and .NET (SPT 5.0, CoreCLR) throws
        // FieldAccessException when setting a static readonly field after its type is initialized (Mono allowed it).
        FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
#else
        FieldInfo[] fields = type.GetFields();
#endif

        foreach (FieldInfo field in fields)
        {
            var fieldType = field.FieldType;
            if (fieldType == type)
            {
                continue;
            }

            object originalValue = field.GetValue(original);
            field.SetValue(clone, originalValue);
        }
    }
}
