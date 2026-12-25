using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using SAIN.Preset.Shared.Attributes;
#if SPT5
using System.Text.Json.Serialization;
#endif

namespace SAIN.Preset.Shared.GlobalSettings;

#if SPT5
public abstract class SAINSettingsBase<T> : ISAINSettings, IJsonOnDeserialized
{
    // System.Text.Json ignores the legacy [OnDeserialized] hooks that validate imported settings.
    void IJsonOnDeserialized.OnDeserialized() => Update();

#else
public abstract class SAINSettingsBase<T> : ISAINSettings
{
#endif
    public virtual void Update() { }

    public object GetDefaults()
    {
        return Defaults;
    }

    public void CreateDefault()
    {
        Defaults = (T)Activator.CreateInstance(typeof(T));
    }

    public void UpdateDefaults(object values)
    {
        CloneSettingsClass.CopyFields(values, Defaults);
    }

    [Hidden]
    [IgnoreDataMember]
    public T Defaults;

    public virtual void Init(List<ISAINSettings> list) { }
}
