namespace SAIN.SAINComponent.Classes.Talk;

internal enum EContactShout
{
    None,
    First,
    Repeat,
}

/// <summary>
/// Decides when a bot may call out that it sees somebody: once when it first sees an enemy, and again when it finds one after losing sight for a
/// while. The caller rolls the chance, so a missed roll isn't tried again on the next check.
/// </summary>
internal struct ContactShout
{
    internal const float LostFor = 8f;
    private const float FreshFor = 1.5f;

    private float _firstSeen;
    private float _lastVisible;

    internal EContactShout Check(float now, bool visible, float timeFirstSeen)
    {
        if (!visible)
        {
            return EContactShout.None;
        }

        float gap = now - _lastVisible;
        bool seenBefore = _lastVisible > 0f;
        _lastVisible = now;

        if (timeFirstSeen > _firstSeen)
        {
            _firstSeen = timeFirstSeen;
            return now - timeFirstSeen <= FreshFor ? EContactShout.First : EContactShout.None;
        }

        return seenBefore && gap >= LostFor ? EContactShout.Repeat : EContactShout.None;
    }
}
