using UnityEngine;

namespace Watch
{
    /// <summary>Draws the whole picture: see WatchFilm.shader. WatchView says what is on it.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WatchFilm : MonoBehaviour
    {
        public Material Paint;
        /// <summary>0 looking up, 1 down at the lock, 2 on the way.</summary>
        public int Pass;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (Paint != null) Graphics.Blit(source, destination, Paint, Pass);
        }
    }
}
