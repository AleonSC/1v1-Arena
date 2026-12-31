using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The pictures a game hands to all of its shaders at once, mostly light that was worked out beforehand. Unity doesn't count a shader
/// global as using a picture, so the clean-up between two games would unload them under the game that has just been put up. Here they
/// are held on to for as long as it is on. A game has to hand them over every time it is put up, not only the first.
/// </summary>
public static class BakedLight
{
    static readonly Dictionary<string, Texture> held = new Dictionary<string, Texture>();

    public static void Set(string name, Texture picture)
    {
        held[name] = picture;
        Shader.SetGlobalTexture(name, picture);
    }

    /// <summary>The game they were for is over. Call before the next one is put up, and before Resources.UnloadUnusedAssets().</summary>
    public static void Forget() => held.Clear();
}
