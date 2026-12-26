/// <summary>
/// Which of the two builds this is. The Friend's Pass is the free one: it plays every game, but only in the room of somebody who has
/// the full game. So it can't open a room of its own, or start a match at home. The nook, the arcade and the wardrobe are open to all.
///
/// Both builds speak the same language online, and keep what's been won in the same place: whoever buys the full game later still has it.
/// Tools → 1v1 Arena makes the build, or tries it out in the editor (see FriendPassMenu.cs).
/// </summary>
public static class Edition
{
#if FRIEND_PASS
    public static bool Pass => true;
#elif UNITY_EDITOR
    public const string Trying = "friendPass";
    public static bool Pass => UnityEditor.SessionState.GetBool(Trying, false);
#else
    public static bool Pass => false;
#endif
}
