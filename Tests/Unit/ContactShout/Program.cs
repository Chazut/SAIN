using SAIN.SAINComponent.Classes.Talk;

int checks = 0;
void Check(bool ok, string what)
{
    if (!ok)
        throw new Exception(what);
    checks++;
}

// Counts the calls between two moments, looking ten times a second.
static (int first, int repeat) Watch(ref ContactShout shout, float from, float to, float firstSeen, Func<float, bool> visible)
{
    int first = 0, repeat = 0;
    for (float now = from; now < to; now += 0.1f)
    {
        var result = shout.Check(now, visible(now), firstSeen);
        if (result == EContactShout.First) first++;
        if (result == EContactShout.Repeat) repeat++;
    }
    return (first, repeat);
}

var shout = new ContactShout();
Check(Watch(ref shout, 100f, 130f, 100f, _ => true) == (1, 0), "one call for a first contact, however long it lasts");
Check(Watch(ref shout, 130f, 150f, 100f, now => now >= 133f) == (0, 0), "losing sight for 3 s isn't a new contact");
Check(Watch(ref shout, 150f, 180f, 100f, now => now >= 162f) == (0, 1), "one call after losing sight for 12 s");
Check(Watch(ref shout, 180f, 190f, 185f, now => now >= 185f) == (1, 0), "a second enemy gets a call of his own");

var late = new ContactShout();
Check(Watch(ref late, 50f, 60f, 20f, _ => true) == (0, 0), "nothing for somebody first seen long ago, out of a player's hearing");

var unseen = new ContactShout();
Check(Watch(ref unseen, 10f, 40f, 0f, _ => false) == (0, 0), "nothing without seeing anybody");

Console.WriteLine($"ContactShout: {checks} checks passed");
