using UnityEditor;

/// <summary>For trying out the wildcard, which otherwise turns up when it likes (see Bridge.Sim.Rules.Due).</summary>
public static class WildcardMenu
{
    const string Item = "Tools/1v1 Arena/Next Round Is The Handoff";

    [MenuItem(Item)]
    static void Next() => GameManager.WildcardNext = !GameManager.WildcardNext;

    [MenuItem(Item, true)]
    static bool Mark() { Menu.SetChecked(Item, GameManager.WildcardNext); return true; }
}
