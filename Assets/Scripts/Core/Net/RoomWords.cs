using System.Globalization;

/// <summary>
/// An open room in one line of text, for Steam to show to friends. Like the answers in Nearby, other versions of the game have to be
/// able to read this: only ever add to the end.
/// </summary>
public static class RoomWords
{
    public static string Write(OpenRoom room) => string.Join(" ", room.Version.ToString("x"), room.Id.ToString("x"), room.Here, room.Most);

    /// <summary>False if it's something else, or nothing.</summary>
    public static bool Read(string words, out OpenRoom room)
    {
        room = default;
        var w = (words ?? "").Split(' ');
        if (w.Length < 4 || !ulong.TryParse(w[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong version)
            || !ulong.TryParse(w[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong id)
            || !byte.TryParse(w[2], out byte here) || !byte.TryParse(w[3], out byte most)) return false;
        room = new OpenRoom { Version = version, Id = id, Here = here, Most = most };
        return true;
    }
}
