using UnityEngine;

namespace Train
{
    /// <summary>
    /// What the intro does to its picture once it's printed: hangs the two bills in the station, smears the passing train, wipes, whips over, and puts the title under the
    /// train (Resources/Train/TrainCut.shader). One of them at a time, or nothing. TrainPage runs it.
    /// </summary>
    public sealed class TrainCut
    {
        /// <summary>The numbers are the shader's.</summary>
        enum How { Nothing, Smear, Wipe, Whip, Title, Bills }

        static readonly int doing = Shader.PropertyToID("_Do"), size = Shader.PropertyToID("_Size"), keys = Shader.PropertyToID("_Keys"), keep = Shader.PropertyToID("_Kept"), title = Shader.PropertyToID("_Title"),
            spot = Shader.PropertyToID("_Spot"), cell = Shader.PropertyToID("_Cell"), eye = Shader.PropertyToID("_Eye"), ahead = Shader.PropertyToID("_Ahead"), aside = Shader.PropertyToID("_Aside"), above = Shader.PropertyToID("_Above"),
            eyeWas = Shader.PropertyToID("_EyeWas"), aheadWas = Shader.PropertyToID("_AheadWas"), asideWas = Shader.PropertyToID("_AsideWas"), aboveWas = Shader.PropertyToID("_AboveWas");
        /// <summary>The intro is framed for a screen this wide. A narrower one sees more above and below, a wider one more at the sides.</summary>
        const float Framed = 16f / 9f;

        readonly Material material;
        readonly Texture sheet, wanted;
        readonly Vector4[] spots = new Vector4[9], cells = new Vector4[9], bills = new Vector4[9], wind = new Vector4[9];
        RenderTexture kept;
        How how;
        float a, b, time, keptAt, wide = Framed;
        TrainIntro.Shot now, was;

        public TrainCut()
        {
            var shader = Resources.Load<Shader>("Train/TrainCut");
            if (shader != null && shader.isSupported) material = new Material(shader) { hideFlags = HideFlags.DontSave };
            sheet = Resources.Load<Texture2D>("Train/Title");
            wanted = Resources.Load<Texture2D>("Train/Wanted");
            for (int i = 0; i < 9; i++)
            {
                var l = TrainIntro.Letters[i];
                cells[i] = new Vector4(l.x / TrainIntro.SheetWide, 1f - (l.y + TrainIntro.LetterTall) / TrainIntro.SheetHigh, l.z / TrainIntro.SheetWide, TrainIntro.LetterTall / TrainIntro.SheetHigh);
            }
        }

        /// <summary>How far a camera has to open up for all of the picture to fit on a screen like that.</summary>
        public static float Fit(float fov, float wide) => wide >= Framed ? fov : 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Framed / wide) * Mathf.Rad2Deg;

        /// <summary>What the picture at t needs. shot: the camera, already fitted.</summary>
        public void Set(float t, in TrainIntro.Shot shot, float aspect)
        {
            how = How.Nothing;
            now = shot; time = t; wide = aspect;
            if (t < TrainIntro.Track)
            {
                how = How.Bills;
                a = TrainIntro.Board; b = t;
                for (int i = 0; i < 2; i++) { bills[i] = TrainIntro.Bill(i); wind[i] = new Vector4(i * 0.5f, 0f, 0.5f, TrainIntro.Flap(i, t)); }
            }
            else if (t < TrainIntro.Red)
            {
                if (t < TrainIntro.Pass - 0.8f) return;
                how = How.Smear;
                was = TrainIntro.Beside(t - TrainIntro.Shutter);
                was.Fov = Fit(was.Fov, wide);
            }
            else if (t < TrainIntro.Tail + 0.3f)
            {
                if (kept == null) return; // came too late to see the train
                how = How.Wipe;
                a = End(t); b = a - End(keptAt);
            }
            else if (TrainIntro.Whips(t, out a, out b)) how = How.Whip;
            else if (t >= TrainIntro.Words)
            {
                how = How.Title;
                // Right under the edges of the train, wherever those are now
                float unit = Mathf.Min(1f, wide / Framed), tuck = 0.014f * unit, pixel = 1f / TrainIntro.MadeFor * unit, tall = TrainIntro.LetterTall * pixel, room = TrainIntro.LetterRoom * pixel;
                for (int i = 0; i < 9; i++)
                {
                    int word = i < 4 ? 0 : 1;
                    var l = TrainIntro.Letters[i];
                    float x = 0.5f + (l.w * unit + TrainIntro.Off(word, word == 0 ? 3 - i : i - 4, t) * Framed * unit) / wide;
                    float y = Seen(now, new Vector3(word == 0 ? -1.42f : 1.42f, 0f, 0f)).y + (word == 0 ? -tuck - room : tuck + room - tall);
                    spots[i] = new Vector4(x, y, l.z * pixel / wide, tall);
                }
            }
        }

        /// <summary>Where the train's end is in the picture, from its left (0) to its right (1).</summary>
        float End(float t) { var s = TrainIntro.Beside(t); s.Fov = Fit(s.Fov, wide); return Seen(s, TrainIntro.Back(t)).x; }

        Vector2 Seen(in TrainIntro.Shot s, Vector3 at)
        {
            var to = Quaternion.Inverse(Quaternion.LookRotation(s.Look - s.Eye, Vector3.up)) * (at - s.Eye);
            float tall = Mathf.Tan(s.Fov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(to.z, 0.05f);
            return new Vector2(0.5f + 0.5f * to.x / (tall * wide), 0.5f + 0.5f * to.y / tall);
        }

        public bool Busy => how != How.Nothing && material != null;

        /// <summary>page: what's printed. film: what TrainSolid wrote down for it.</summary>
        public void Finish(RenderTexture page, RenderTexture film, RenderTexture to)
        {
            material.SetVector(doing, new Vector4((float)how, how == How.Title ? Mathf.Max(0f, Mathf.Log(TrainIntro.MadeFor / (page.height * Mathf.Min(1f, wide / Framed)), 2f)) : a, b, wide));
            material.SetVector(size, new Vector4(film.width, film.height, 1f / page.width, 1f / page.height));
            material.SetTexture(keys, film);
            if (how == How.Smear || how == How.Title || how == How.Bills) Camera(now, eye, ahead, aside, above, 0f);
            if (how == How.Smear) Camera(was, eyeWas, aheadWas, asideWas, aboveWas, TrainLine.Speed * TrainIntro.Shutter);
            if (how == How.Wipe) material.SetTexture(keep, kept);
            if (how == How.Title) { material.SetTexture(title, sheet); material.SetVectorArray(spot, spots); material.SetVectorArray(cell, cells); }
            if (how == How.Bills) { material.SetTexture(title, wanted); material.SetVectorArray(spot, bills); material.SetVectorArray(cell, wind); }
            if (how != How.Smear || time < TrainIntro.Red - 0.3f) { Graphics.Blit(page, to, material); return; }

            // The last of these is what the train takes with it
            if (kept == null || kept.width != page.width || kept.height != page.height)
            {
                Free();
                kept = new RenderTexture(page.width, page.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default) { name = "Train passing", wrapMode = TextureWrapMode.Clamp };
            }
            keptAt = time;
            Graphics.Blit(page, kept, material);
            Graphics.Blit(kept, to);
        }

        void Camera(in TrainIntro.Shot s, int at, int forward, int right, int up, float more)
        {
            var turn = Quaternion.LookRotation(s.Look - s.Eye, Vector3.up);
            float tall = Mathf.Tan(s.Fov * 0.5f * Mathf.Deg2Rad);
            material.SetVector(at, new Vector4(s.Eye.x, s.Eye.y, s.Eye.z, more));
            material.SetVector(forward, (Vector4)(turn * Vector3.forward));
            material.SetVector(right, (Vector4)(turn * Vector3.right * (tall * wide)));
            material.SetVector(up, (Vector4)(turn * Vector3.up * tall));
        }

        void Free()
        {
            if (kept == null) return;
            kept.Release();
            Object.Destroy(kept);
            kept = null;
        }

        public void Drop()
        {
            Free();
            how = How.Nothing;
            if (material != null) Object.Destroy(material);
        }
    }
}
