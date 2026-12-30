internal sealed class AIGreanageThrowData
{
    public bool ThrowComplete;

#if SPT5
    private Il2CppSystem.Nullable<EFT.InventoryLogic.ThrowWeapType> _grenadeType = new(EFT.InventoryLogic.ThrowWeapType.frag_grenade);

    public Il2CppSystem.Nullable<EFT.InventoryLogic.ThrowWeapType> GrenadeType
    {
        get
        {
            return _grenadeType;
        }
        set
        {
            _grenadeType = value ?? throw new NullReferenceException("IL2CPP.StoreValue rejects a null Nullable<T> wrapper.");
        }
    }
#else
    public EFT.InventoryLogic.ThrowWeapType? GrenadeType { get; set; } = EFT.InventoryLogic.ThrowWeapType.frag_grenade;
#endif
}

internal sealed class BotGrenadeController
{
    public bool HaveGrenade = true;
    public bool ThrowindNow;
    public bool Accept = true;
    public bool Replace;
    public int ReadyReads;
    public AIGreanageThrowData AIGreanageThrowData;
    public bool ReadyToThrow
    {
        get { ReadyReads++; return AIGreanageThrowData != null && HaveGrenade && !AIGreanageThrowData.ThrowComplete; }
    }

    public bool SetThrowData(AIGreanageThrowData requested)
    {
        AIGreanageThrowData = Replace ? new AIGreanageThrowData() : requested;
        return Accept;
    }
}

namespace EFT.InventoryLogic
{
    internal enum ThrowWeapType
    {
        frag_grenade,
    }
}

#if SPT5
namespace Il2CppSystem
{
    internal sealed class Nullable<T> where T : struct
    {
        public bool HasValue { get; }
        public T Value { get; }

        public Nullable()
        {
        }

        public Nullable(T value)
        {
            HasValue = true;
            Value = value;
        }
    }
}
#endif
