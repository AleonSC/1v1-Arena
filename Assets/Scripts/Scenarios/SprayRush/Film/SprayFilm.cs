using System;
using System.Collections.Generic;
using UnityEngine;

namespace SprayFilming
{
    /// <summary>
    /// Spray Rush's intro: who does what in it, and where the camera is. Everything goes by the beat of the music (SprayFilmSound):
    ///   0 to 32  over the town: the two cans write SPRAY and RUSH, the words jump three times, each time further
    ///   32 to 72 the two of them, each shot shorter than the last
    ///   72 to 96 the town again, all of it painted
    /// It's always the same rooftops, whichever town the round is in. SprayFilmView puts it on screen.
    /// Red and blue take turns no more than three times a second, however fast the cuts: any faster can set off seizures.
    /// </summary>
    sealed class SprayFilm
    {
        public const float Beat = 60f / 174f, Drop = 32f, Calm = 72f, End = 96f;
        public const float Seconds = End * Beat;
        /// <summary>When red and blue write, and the three jumps.</summary>
        public const float RedFrom = 3f, RedTo = 13f, BlueFrom = 13.5f, BlueTo = 21.5f;
        public static readonly float[] Jumps = { 24f, 26f, 28f }, High = { 0.09f, 0.19f, 0.34f };

        static readonly Vector3 Middle = new Vector3(21.5f, 7f, 21.5f);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float S(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static Func<float, Look> Move(Look a, Look b, float seconds, bool soft = false) => t =>
        {
            float k = Mathf.Clamp01(t / seconds); if (soft) k = Mathf.SmoothStep(0f, 1f, k);
            return new Look(Vector3.Lerp(a.Eye, b.Eye, k), Vector3.Lerp(a.To, b.To, k), Mathf.Lerp(a.Fov, b.Fov, k), Mathf.Lerp(a.Roll, b.Roll, k));
        };
        /// <summary>Behind somebody's shoulder, looking where they spray. side: to their right, up: over their feet, back: behind them.</summary>
        static Func<float, Look> Behind(Actor a, float back, float side, float up, float fov, float toAim = 0.5f, float lag = 0.10f) => t =>
        {
            var feet = Vector3.Lerp(a.At(t), a.At(t - lag), 0.7f); var way = Vector3.zero;
            for (int i = 0; i < 6; i++) { var w = a.Aim(t - i * 0.04f) - a.At(t - i * 0.04f); w.y = 0f; way += w.normalized; }
            way = way.normalized; var right = V(way.z, 0f, -way.x);
            return new Look(feet - way * back + right * side + Vector3.up * up, Vector3.Lerp(feet + Vector3.up * 1.25f + way * 1.5f, a.Aim(t), toAim), fov);
        };

        public static readonly List<Shot> Shots = Direct();

        static List<Shot> Direct()
        {
            var all = new List<Shot>();
            void Add(Shot s) { s.Long = s.Beats * Beat; s.From = (all.Count == 0 ? Drop : all[all.Count - 1].From / Beat + all[all.Count - 1].Beats) * Beat; all.Add(s); }
            const int Red = 0, Blue = 1;

            // ---- on their own, on a town that nobody has touched

            { // Red over the bridge, painting it as they go.
                var r = new Actor(Red).Go(-0.4f, 4.4f, 6f, 8.4f).Go(0.32f, 9.4f, 6f, 6.9f).Go(0.45f, 10.6f, 6f, 5.2f).Go(1.35f, 16.3f, 6f, 5.0f).Go(1.95f, 20.4f, 6f, 5.2f, 'j').Go(2.6f, 25f, 6f, 5.4f);
                r.Aim = t => r.At(t) + V(4.0f, -0.35f + 0.5f * Mathf.Sin(t * 7f), 1.7f * Mathf.Sin(t * 9.5f + 0.6f));
                Add(new Shot { Name = "bridge", Beats = 6, Cast = new[] { r }, Eye = Behind(r, 3.2f, -0.9f, 2.7f, 66f, 0.35f), Rush = 0.35f });
            }
            { // Blue along a hoarding, over the drop.
                var b = new Actor(Blue).Go(-0.35f, 34.6f, 6f, 35.7f).Go(0.10f, 31.9f, 6.2f, 35.45f).Go(0.22f, 31.0f, 7.0f, 35.34f).Go(0.70f, 27.4f, 7.55f, 35.34f).Go(1.02f, 25.4f, 7.1f, 35.36f).Go(1.5f, 22f, 6f, 36.6f, 'j');
                b.Aim = t => V(b.At(t).x - 2.2f, 8.5f + 1.15f * Mathf.Sin(t * 11f), 35f); b.Roll = t => -24f * S(0.05f, 0.25f, t) * (1f - S(0.95f, 1.12f, t)); b.Face = t => -90f;
                Add(new Shot { Name = "hoarding", Beats = 4, Painted = 0.06f, Cast = new[] { b }, Eye = Move(new Look(V(35.2f, 8.6f, 39.0f), V(29.5f, 7.9f, 34.8f), 64f, -4f), new Look(V(28.0f, 8.7f, 39.2f), V(24.2f, 7.5f, 34.9f), 64f, -7f), 1.38f), Rush = 0.35f });
            }
            { // Red up to the tower, painting its wall on the way.
                var r = new Actor(Red).Go(-0.3f, 24.4f, 6f, 8.6f).Go(0.08f, 24.7f, 6f, 10.7f).Go(0.50f, 24.6f, 6f, 13.6f, 'j').Go(0.60f, 24.2f, 6f, 13.9f).Go(1.02f, 21.7f, 8f, 13.7f, 'j').Go(1.12f, 21.4f, 8f, 14.2f).Go(1.55f, 20.8f, 9f, 17.2f, 'b');
                r.Aim = Actor.Sweep(V(25.6f, 7.8f, 16f), V(-7.2f, 0f, 0f), V(0f, -4.0f, 0f), 4, 1.3f);
                Add(new Shot { Name = "leap", Beats = 4, Painted = 0.13f, Cast = new[] { r }, Eye = Move(new Look(V(25.0f, 8.6f, 7.4f), V(23.4f, 7.0f, 16f), 62f, 3f), new Look(V(23.6f, 9.8f, 8.4f), V(21.4f, 8.0f, 16f), 62f, -3f), 1.38f) });
                all[all.Count - 1].Ready = s => s.Box(16, 0, 16, 26, 8, 16, -1);
            }
            { // Blue takes a whole billboard.
                var b = new Actor(Blue).Go(-0.3f, 1.8f, 5f, 32.4f).Go(1.4f, 1.9f, 5f, 34.6f);
                b.Aim = Actor.Sweep(V(4f, 9.6f, 32.1f), V(0f, 0f, 3.8f), V(0f, -3.5f, 0f), 4, 1.25f); b.Face = t => 88f;
                Add(new Shot { Name = "billboard", Beats = 4, Painted = 0.20f, Cast = new[] { b }, Eye = Move(new Look(V(-2.4f, 6.7f, 31.0f), V(4f, 7.5f, 33.9f), 58f, 2f), new Look(V(-1.6f, 6.4f, 32.4f), V(4f, 7.7f, 34.1f), 58f, -2f), 1.38f), Ready = s => s.Box(1, 5, 31, 6, 9, 36, -1) });
            }

            // ---- they meet

            { // One long wall, one from each end.
                var r = new Actor(Red).Go(-0.2f, 17.6f, 9f, 17.0f).Go(1.1f, 20.6f, 9f, 16.95f); var b = new Actor(Blue).Go(-0.2f, 25.2f, 9f, 17.0f).Go(1.1f, 22.4f, 9f, 16.95f);
                r.Aim = t => V(r.At(t).x + 0.9f, 10.5f + 1.35f * Mathf.Sin(t * 13f), 18f); b.Aim = t => V(b.At(t).x - 0.9f, 10.5f + 1.35f * Mathf.Sin(t * 12f + 2f), 18f);
                Add(new Shot { Name = "wall", Beats = 3, Painted = 0.28f, Cast = new[] { r, b }, Eye = Move(new Look(V(17.4f, 10.6f, 12.6f), V(20.2f, 10.4f, 18f), 58f), new Look(V(21.4f, 10.8f, 12.2f), V(21.8f, 10.4f, 18f), 58f), 1.03f, true), Ready = s => s.Box(16, 8, 16, 26, 11, 18, -1) });
            }
            { // Round the top of the tower.
                var r = new Actor(Red).Go(-0.2f, 18.9f, 12f, 19.2f).Go(1.1f, 21.0f, 12f, 18.8f); var b = new Actor(Blue).Go(-0.2f, 24.2f, 12f, 19.0f).Go(1.1f, 24.1f, 12f, 21.6f);
                r.Aim = Actor.Sweep(V(20.1f, 15.4f, 20f), V(2.8f, 0f, 0f), V(0f, -2.8f, 0f), 4, 1.0f); b.Aim = Actor.Sweep(V(23f, 12.6f, 20.2f), V(0f, 0f, 2.7f), V(0f, 2.8f, 0f), 4, 1.0f);
                Add(new Shot { Name = "tower", Beats = 3, Painted = 0.36f, Cast = new[] { r, b }, Eye = t => { float a = Mathf.Lerp(150f, 118f, t / 1.03f) * Mathf.Deg2Rad; return new Look(V(21.5f + Mathf.Sin(a) * 6.6f, 14.6f, 21.5f + Mathf.Cos(a) * 6.6f), V(21.6f, 13.5f, 20.6f), 60f, 3f); }, Ready = s => s.Box(20, 12, 20, 22, 15, 22, -1) });
            }

            // ---- and want the same spots

            { // Blue goes over red's wall.
                var b = new Actor(Blue).Go(-0.2f, 20.0f, 9f, 16.9f).Go(0.8f, 21.4f, 9f, 16.85f); b.Aim = Actor.Sweep(V(18.6f, 11.4f, 18f), V(5.2f, 0f, 0f), V(0f, -1.6f, 0f), 3, 0.7f); b.Spread = 1.05f;
                var r = new Actor(Red).Go(-0.2f, 24.6f, 9f, 17.1f).Go(0.8f, 23.6f, 9f, 17.0f); r.Aim = t => V(24.2f - t, 10.3f + Mathf.Sin(t * 14f), 18f);
                Add(new Shot { Name = "over red", Beats = 2, Painted = 0.44f, Cast = new[] { b, r }, Eye = Move(new Look(V(18.4f, 10.9f, 14.0f), V(21.6f, 10.4f, 18f), 60f), new Look(V(19.0f, 10.8f, 14.3f), V(22.0f, 10.4f, 18f), 57f), 0.69f), Ready = s => s.Box(17, 8, 16, 25, 11, 18, 0) });
            }
            { // Over the bridge: one paints it, the other is right behind.
                var r = new Actor(Red).Go(-0.2f, 8.8f, 6f, 24.6f).Go(0.12f, 8.9f, 6f, 26.2f).Go(0.34f, 8.9f, 5f, 27.5f, 'j').Go(0.9f, 8.9f, 5f, 32f); r.Aim = t => r.At(t) + V(1.2f * Mathf.Sin(t * 16f), -0.2f, 3.4f);
                var b = new Actor(Blue).Go(-0.2f, 9.0f, 6f, 22.3f).Go(0.62f, 8.8f, 6f, 26.0f).Go(0.86f, 8.9f, 5f, 27.6f, 'j'); b.Aim = t => b.At(t) + V(1.1f * Mathf.Sin(t * 17f + 1f), -0.2f, 2.6f);
                Add(new Shot { Name = "chase", Beats = 2, Painted = 0.52f, Cast = new[] { r, b }, Eye = Behind(b, 2.9f, 1.0f, 2.35f, 68f, 0.5f), Rush = 0.4f, Ready = s => { s.Box(1, 5, 16, 11, 6, 26, 0); s.Box(8, 4, 26, 9, 4, 32, 1); } });
            }
            { // Along the same hoarding, one each way.
                var r = new Actor(Red).Go(-0.2f, 9.9f, 7.0f, 7.66f).Go(0.9f, 17.6f, 7.1f, 7.66f); r.Aim = t => V(r.At(t).x + 1.7f, 8.4f + 1.2f * Mathf.Sin(t * 15f), 8f); r.Roll = _ => -20f; r.Face = _ => 90f;
                var b = new Actor(Blue).Go(-0.2f, 18.6f, 8.6f, 7.4f).Go(0.9f, 10.4f, 8.3f, 7.4f); b.Aim = t => V(b.At(t).x - 1.5f, 8.8f - 1.2f * Mathf.Sin(t * 15f), 8f); b.Roll = _ => 26f; b.Face = _ => -90f; b.Turn = t => 0f;
                Add(new Shot { Name = "crossing", Beats = 2, Painted = 0.58f, Cast = new[] { r, b }, Eye = Move(new Look(V(11.6f, 8.9f, 2.4f), V(13.6f, 8.2f, 8f), 60f, 5f), new Look(V(15.4f, 8.7f, 2.6f), V(14.4f, 8.2f, 8f), 60f, -4f), 0.69f), Rush = 0.35f, Ready = s => { s.Box(14, 7, 8, 16, 9, 8, 0); s.Box(11, 7, 8, 13, 9, 8, 1); } });
            }
            { // Red jumps off the tower and sprays down at blue's floor.
                var b = new Actor(Blue).Go(-0.2f, 18.0f, 9f, 16.9f).Go(0.8f, 19.4f, 9f, 17.0f); b.Aim = t => V(21.4f + 0.9f * Mathf.Sin(t * 15f), 9f, 17.2f);
                var r = new Actor(Red).Go(-0.25f, 23.4f, 12f, 18.6f).Go(0.62f, 22.6f, 9f, 16.8f, 'b'); r.Aim = t => V(20.6f + 1.2f * Mathf.Sin(t * 13f), 9f, 17.0f);
                Add(new Shot { Name = "from above", Beats = 2, Painted = 0.64f, Cast = new[] { b, r }, Eye = Move(new Look(V(15.0f, 10.3f, 15.0f), V(21.6f, 11.9f, 17.6f), 66f, -6f), new Look(V(15.6f, 10.4f, 15.0f), V(21.6f, 10.8f, 17.4f), 66f, -2f), 0.69f), Ready = s => s.Box(17, 8, 16, 25, 8, 17, 1) });
            }

            // ---- one beat each

            { // Close behind red.
                var r = new Actor(Red).Go(-0.2f, 36.9f, 6f, 36.4f).Go(0.5f, 36.9f, 6f, 37.0f); r.Aim = Actor.Sweep(V(40.0f, 9.4f, 40f), V(-1.9f, 0f, -1.9f), V(0f, -3f, 0f), 2, 0.36f); r.Aim = Actor.Sweep(V(38.2f, 9.6f, 38f), V(2.7f, 0f, 0f), V(0f, -2.6f, 0f), 2, 0.36f);
                Add(new Shot { Name = "red, close", Beats = 1, Painted = 0.70f, Cast = new[] { r }, Eye = Behind(r, 2.2f, 0.85f, 1.9f, 60f, 0.22f), Ready = s => s.Box(37, 5, 37, 41, 10, 41, 1) });
            }
            { // Close behind blue.
                var b = new Actor(Blue).Go(-0.2f, 4.0f, 6f, 8.4f).Go(0.5f, 3.8f, 6f, 7.8f); b.Aim = Actor.Sweep(V(2.2f, 8.9f, 6f), V(2.5f, 0f, 0f), V(0f, -1.9f, 0f), 2, 0.36f);
                Add(new Shot { Name = "blue, close", Beats = 1, Painted = 0.74f, Cast = new[] { b }, Eye = Behind(b, 2.2f, -0.95f, 1.9f, 60f, 0.2f), Ready = s => s.Box(1, 5, 1, 5, 10, 5, 0) });
            }
            { // Shoulder to shoulder on the billboard.
                var r = new Actor(Red).Go(-0.2f, 1.7f, 5f, 32.9f).Go(0.5f, 1.9f, 5f, 33.3f); r.Aim = t => V(4f, 7.8f + 1.4f * Mathf.Sin(t * 21f), 33.9f + 0.9f * Mathf.Sin(t * 13f));
                var b = new Actor(Blue).Go(-0.2f, 1.7f, 5f, 35.0f).Go(0.5f, 1.9f, 5f, 34.6f); b.Aim = t => V(4f, 7.8f + 1.4f * Mathf.Cos(t * 20f), 34.1f - 0.9f * Mathf.Sin(t * 14f));
                Add(new Shot { Name = "shoulder to shoulder", Beats = 1, Painted = 0.78f, Cast = new[] { r, b }, Eye = Move(new Look(V(-1.9f, 6.6f, 33.9f), V(4f, 7.4f, 34f), 58f, 3f), new Look(V(-1.3f, 6.6f, 33.9f), V(4f, 7.4f, 34f), 58f, -2f), 0.345f), Ready = s => { s.Box(4, 5, 34, 4, 9, 36, 1); s.Box(4, 5, 31, 4, 9, 33, 0); } });
            }
            { // Both thrown up out of the net.
                var r = new Actor(Red).Go(-0.3f, 13.2f, 1.5f, 12.5f).Go(0.6f, 13.6f, 8.6f, 13.6f); r.Aim = t => V(12f, r.At(t).y + 1.2f, 17.4f + Mathf.Sin(t * 14f)); r.Turn = _ => -8f;
                var b = new Actor(Blue).Go(-0.3f, 14.6f, 0.9f, 15.0f).Go(0.6f, 14.4f, 7.2f, 15.4f); b.Aim = t => V(16f, b.At(t).y + 1.6f, 18.6f + Mathf.Sin(t * 14f)); b.Turn = _ => 12f;
                Add(new Shot { Name = "out of the net", Beats = 1, Painted = 0.82f, Cast = new[] { r, b }, Eye = Move(new Look(V(13.4f, 3.4f, 9.4f), V(14f, 5.6f, 15f), 62f, 8f), new Look(V(13.6f, 4.8f, 9.6f), V(14f, 7.2f, 15f), 62f, 2f), 0.345f), Rush = 0.5f });
            }

            // ---- half a beat each

            void Quick(string name, float painted, Actor[] cast, Look a, Look b, Action<Reel> ready = null) => Add(new Shot { Name = name, Beats = 0.5f, Painted = painted, Cast = cast, Eye = Move(a, b, 0.172f), Ready = ready ?? (_ => { }), Rush = 0.45f, Shake = 1.6f });
            Actor Still(int who, float x, float y, float z, Func<float, Vector3> aim, float roll = 0f) { var a = new Actor(who).Go(-0.2f, x, y, z).Go(0.3f, x, y, z); a.Aim = aim; a.Roll = _ => roll; return a; }

            Quick("the can, red", 0.85f, new[] { Still(Red, 20.4f, 12f, 18.8f, t => V(21.6f + t * 3f, 13.6f, 20f)) }, new Look(V(22.3f, 13.9f, 18.0f), V(20.7f, 13.4f, 19.2f), 52f, 6f), new Look(V(22.1f, 13.8f, 18.1f), V(20.8f, 13.4f, 19.2f), 50f, 3f), s => s.Box(20, 12, 20, 22, 15, 20, 1));
            Quick("the can, blue", 0.87f, new[] { Still(Blue, 24.3f, 12f, 20.2f, t => V(23f, 13.6f, 20.4f - t * 1.5f)) }, new Look(V(24.9f, 13.9f, 18.2f), V(23.8f, 13.4f, 20.0f), 52f, -6f), new Look(V(24.8f, 13.8f, 18.3f), V(23.8f, 13.4f, 19.9f), 50f, -3f), s => s.Box(22, 12, 20, 22, 15, 22, 0));
            { var r = new Actor(Red).Go(-0.25f, 10.6f, 6f, 24.4f).Go(0.45f, 14.6f, 8f, 22.0f, 'b'); r.Aim = t => V(16f, 8.2f + t * 3f, 21.4f);
              Quick("red leaps", 0.89f, new[] { r }, new Look(V(9.7f, 9.6f, 20.4f), V(13.6f, 9.0f, 22.8f), 66f, 7f), new Look(V(10.1f, 9.7f, 20.3f), V(14.4f, 9.2f, 22.4f), 66f, 4f), s => s.Box(16, 5, 19, 16, 9, 24, 1)); }
            { var b = new Actor(Blue).Go(-0.2f, 31.4f, 7.3f, 35.34f).Go(0.3f, 27.4f, 7.5f, 35.34f); b.Aim = t => V(b.At(t).x - 1.8f, 8.4f + Mathf.Sin(t * 20f), 35f); b.Roll = _ => -24f; b.Face = _ => -90f;
              Quick("blue on the wall", 0.91f, new[] { b }, new Look(V(32.4f, 8.5f, 38.0f), V(28.0f, 8.1f, 35f), 64f, -8f), new Look(V(31.4f, 8.5f, 38.0f), V(27.0f, 8.1f, 35f), 64f, -8f), s => s.Box(25, 7, 34, 31, 9, 34, 0)); }
            Quick("face to face", 0.93f, new[] { Still(Red, 19.4f, 9f, 17.1f, t => V(21.4f, 9f, 17.3f)), Still(Blue, 23.5f, 9f, 17.1f, t => V(21.6f, 9f, 17.2f)) }, new Look(V(21.5f, 10.5f, 13.2f), V(21.5f, 10.1f, 17.4f), 58f, 4f), new Look(V(21.5f, 10.4f, 13.6f), V(21.5f, 10.1f, 17.4f), 58f, 2f));
            Quick("red's mask", 0.95f, new[] { Still(Red, 19.6f, 9f, 16.9f, t => V(21.0f, 10.9f - t * 2f, 18f)) }, new Look(V(21.6f, 10.7f, 16.2f), V(19.8f, 10.45f, 17.0f), 46f, -5f), new Look(V(21.4f, 10.7f, 16.25f), V(19.8f, 10.45f, 17.0f), 46f, -3f));
            Quick("blue's mask", 0.97f, new[] { Still(Blue, 23.4f, 9f, 16.9f, t => V(22.0f, 10.9f - t * 2f, 18f)) }, new Look(V(21.4f, 10.7f, 16.2f), V(23.2f, 10.45f, 17.0f), 46f, 5f), new Look(V(21.6f, 10.7f, 16.25f), V(23.2f, 10.45f, 17.0f), 46f, 3f));
            Quick("the last spot", 0.985f, new[] { Still(Red, 20.1f, 9f, 16.6f, t => V(21.45f, 10.6f, 18f)), Still(Blue, 22.9f, 9f, 16.6f, t => V(21.55f, 10.5f, 18f)) }, new Look(V(21.5f, 11.0f, 13.6f), V(21.5f, 10.5f, 18f), 52f, 0f), new Look(V(21.5f, 10.9f, 14.4f), V(21.5f, 10.5f, 18f), 50f, 0f), s => s.Box(21, 10, 18, 21, 10, 18, -1));
            return all;
        }

        // ---------------------------------------------------------------- the title

        /// <summary>How much larger the words are: 0 most of the time, and each jump after the other.</summary>
        static float Jump(float beat)
        {
            float s = 0f;
            for (int i = 0; i < 3; i++) if (beat >= Jumps[i]) { float t = (beat - Jumps[i]) * Beat; s = High[i] * (t < 0.045f ? t / 0.045f : Mathf.Exp(-(t - 0.045f) * (i == 2 ? 2.6f : 5.2f)) * (1f - 0.12f * Mathf.Sin((t - 0.045f) * 40f) * Mathf.Exp(-t * 9f))) + 0.02f * i; }
            return s;
        }

        static Look Above(float beat)
        {
            // Straight down but for a little, and slowly round.
            float k = beat / Drop, a = Mathf.Lerp(-20f, 4f, k) * Mathf.Deg2Rad, high = Mathf.Lerp(66f, 41f, Mathf.SmoothStep(0f, 1f, k)), kick = Jump(beat);
            var eye = Middle + V(Mathf.Sin(a) * -9f, high - kick * 9f, Mathf.Cos(a) * -9f);
            return new Look(eye, Middle, 50f, 0f);
        }

        static void Titles(Stage s, Letters words, float beat)
        {
            var look = Above(beat);
            var turn = Quaternion.LookRotation((look.To - look.Eye).normalized, V(0f, 1f, 0f));
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up, ahead = turn * Vector3.forward;
            const float far = 10f; float tall = far * Mathf.Tan(25f * Mathf.Deg2Rad), wide = tall * 16f / 9f;
            float jump = Jump(beat), rush = Mathf.Clamp01(beat - (Drop - 1.1f)); rush = rush * rush * rush * 4.5f;
            float size = 1f + jump + rush, beatNow = 0f;
            for (int i = 0; i < 3; i++) if (beat >= Jumps[i]) beatNow = (0.35f + 0.3f * i) * Mathf.Exp(-(beat - Jumps[i]) * Beat * 5f);
            Vector3 mid = look.Eye + ahead * far;
            Vector3 On(Vector2 p, float near) => mid + right * ((p.x / Letters.Wide * 2f - 1f) * wide * size) + up * ((p.y / Letters.Tall * 2f - 1f) * tall * size) - ahead * near;

            float red = (beat - RedFrom) / (RedTo - RedFrom), blue = (beat - BlueFrom) / (BlueTo - BlueFrom);
            s.Veil(look.Eye + ahead * 30f, right * wide * 12f, up * tall * 12f, 1f - Mathf.SmoothStep(0f, 1f, (beat - 1f) / 17f));
            s.Title(mid, right * wide * size, up * tall * size, new Vector4(red, blue, beatNow, 1f));
            s.Lamps((up * 0.75f - right * 0.7f - ahead * 0.75f).normalized, (right * 0.9f - up * 0.3f - ahead * 0.25f).normalized);

            for (int who = 0; who < 2; who++)
            {
                float word = who == 0 ? red : blue, from = who == 0 ? RedFrom : BlueFrom, to = who == 0 ? RedTo : BlueTo;
                var (at, on) = words.Pen(who, word);
                var (was, _) = words.Pen(who, word - 0.02f);
                // In from the side, shaken, along the word, and then to its place beside it.
                float arrive = S(from - (who == 0 ? 3.2f : 3.6f), from - 1.4f, beat), leave = S(to + 0.1f, to + 1.8f, beat), shaken = S(from - 2.6f, from - 2.2f, beat) * (1f - S(from - 0.8f, from - 0.4f, beat));
                var home = who == 0 ? new Vector2(2.6f, 3.4f) : new Vector2(13.9f, 3.3f);
                var outside = who == 0 ? new Vector2(-1.5f, 1.5f) : new Vector2(17.5f, 0.5f);
                var spot = Vector2.Lerp(Vector2.Lerp(outside, at, arrive), home, leave);
                float idle = leave * Mathf.Sin(beat * Mathf.PI + who * 2f) * 0.10f, shake = shaken * Mathf.Sin(beat * Mathf.PI * 4f);
                var lagX = Mathf.Clamp((at.x - was.x) * 14f, -10f, 10f) * (1f - leave);
                float near = 2.0f - 0.5f * leave + jump * 2.5f + rush * 1.3f, reach = 1f - leave;
                // Its nozzle is to the right of what it sprays, nearer to us.
                var nozzle = On(spot, near) + right * (0.62f * reach + (who == 0 ? -1f : 1f) * rush * 1.5f) + up * (-0.42f * reach + idle * 1f + shake * 0.34f);
                var stands = turn * Quaternion.Euler(Mathf.Lerp(-6f, -4f, leave) + shake * 9f, Mathf.Lerp(-24f, who == 0 ? 38f : -38f, leave), Mathf.Lerp(17f, who == 0 ? 10f : -10f, leave) - lagX + shake * 12f + jump * (who == 0 ? 40f : -40f));
                const float high = 1.55f;
                var can = Matrix4x4.TRS(Vector3.zero, stands, Vector3.one);
                can = Matrix4x4.TRS(nozzle - Shapes.Nozzle(can, high), stands, Vector3.one);
                if (beat > from - 3.6f) s.Shapes.Can(can, high, who, on, 0.32f);
                if (!on) continue;
                Color paint = SprayNight.Paint[who], pale = SprayNight.Neon[who], hot = SprayNight.Hot[who];
                var hits = On(at, 0.05f); var mouth = Shapes.Nozzle(can, high);
                s.Mist.Eye = look.Eye;
                s.Mist.Cone(mouth, hits, 0.36f, Color.Lerp(paint, pale, 0.5f), 0.95f, 1.2f);
                s.Mist.Cone(mouth, hits, 0.13f, Color.Lerp(pale, Color.white, 0.5f), 0.75f, 1.2f);
                s.Mist.Dot(hits - ahead * 0.05f, 1.25f, Color.Lerp(paint, hot, 0.4f), 0.7f, 0f, 1.3f);
                float now = beat * Beat; int last = (int)(now * 200f);
                for (int k = last - 60; k <= last; k++)
                {
                    float age = now - k / 200f, life = 0.30f; if (age < 0f || age > life) continue;
                    int n = 20; float R() => Stage.Luck(k, n++) * 2f - 1f;
                    var (there, still) = words.Pen(who, word - age / ((to - from) * Beat)); if (!still) continue;
                    var p = On(there, 0.12f) + (right * R() + up * R()) * (0.25f + age * 2.4f) - ahead * (age * 2.2f * (0.5f + 0.5f * R())) - up * (age * age * 5f);
                    s.Mist.Dot(p, 0.022f + 0.03f * (R() * 0.5f + 0.5f) * (1f - age / life), Color.Lerp(paint, pale, R() * 0.5f + 0.5f), 1f - age / life, 1f, 1.2f);
                }
            }
            // Paint flies off the words on every jump.
            for (int i = 0; i < 3; i++)
            {
                float age = (beat - Jumps[i]) * Beat; if (age < 0f || age > 0.75f) continue;
                for (int k = 0; k < 70 + 90 * i; k++)
                {
                    int n = 40; float R() => Stage.Luck(k * 7 + i * 1000, n++);
                    int who = k % 2; float life = 0.35f + 0.4f * R(); if (age > life) continue;
                    var from = On(words.Somewhere(who, R(), R()), 0.1f); var way = (from - mid) * (0.35f + 0.6f * R()) + (right * (R() - 0.5f) + up * (R() - 0.5f)) * 2.6f - ahead * (2.5f + 3.5f * R()) * (0.5f + 0.35f * i);
                    var v = way * (0.8f + 0.55f * i); float slow = (1f - Mathf.Exp(-3f * age)) / 3f; var p = from + v * slow - up * (3.5f * age * age);
                    s.Mist.Streak(p, (v * Mathf.Exp(-3f * age) - up * (7f * age)) * 0.018f, (0.03f + 0.07f * R() * R()) * (1f - age / life), Color.Lerp(SprayNight.Paint[who], SprayNight.Neon[who], R() * 0.8f), 1f, 1.2f);
                }
            }
            s.Shoot(look, beat * Beat, 0.12f + jump * 1.6f, Mathf.Clamp01(jump * 0.7f + rush * 0.4f), 22f + beatNow * 4f, 3.2f + beatNow * 6f, jump * 1.2f + rush * 0.3f, 0.25f, 0.05f);
        }

        static void Painted(Stage s, float beat)
        {
            float t = (beat - Calm) * Beat, k = t / ((End - Calm) * Beat);
            // Close to the roofs for a moment, and away up to where it began.
            float up = 1f - Mathf.Pow(1f - k, 3.2f), a = Mathf.Lerp(-48f, 4f, up) * Mathf.Deg2Rad, high = Mathf.Lerp(20f, 50f, up), out_ = Mathf.Lerp(17f, 9f, up);
            var look = new Look(Middle + V(Mathf.Sin(a) * -out_, high, Mathf.Cos(a) * -out_), Middle, Mathf.Lerp(56f, 50f, up), 0f);
            // The two of them, done, on top of the tower.
            for (int who = 0; who < 2; who++)
            {
                float side = who == 0 ? -1f : 1f;
                Figure.Build(s.Shapes, who, new Figure.Pose { Feet = V(21.5f + side * 2.5f, 12f, 21.5f + side * 2.2f), Yaw = who == 0 ? -125f : 55f, Aim = V(side * 0.35f, -0.9f, side * 0.3f), Lean = 2f * Mathf.Sin(t * 2f + who) });
                s.Mist.Shade(V(21.5f + side * 2.5f, 12.02f, 21.5f + side * 2.2f), 0.7f, 0.6f);
            }
            s.Shoot(look, beat * Beat, 0.12f, 0.25f * Mathf.Exp(-t * 5f), 1.0f, 1.4f, 0f, 0.14f, 0.35f);
        }

        // ---------------------------------------------------------------- one picture after the other

        /// <summary>Paint goes on this often, however many pictures there are.</summary>
        const float Tick = 0.075f;

        /// <summary>Seconds it takes to go dark at the end.</summary>
        const float Out = 0.6f;
        /// <summary>How dark it is over everything, 0 to 1.</summary>
        public static float Dark(float at) => Mathf.InverseLerp(Seconds - Out, Seconds - 0.05f, at);

        int now = -1;           // which shot we're in. Shots.Count: the painted town, -1: the title
        float next, last = -1f; // when somebody sprays again, and where we were

        /// <summary>Has the stage show what is to be seen `at` seconds into the film.</summary>
        public void Show(Stage stage, Reel reel, float at)
        {
            float beat = at / Beat + 1e-4f;
            int shot = beat < Drop ? -1 : beat >= Calm ? Shots.Count : Shots.FindLastIndex(q => q.From <= at + 1e-3f);
            if (shot != now || at < last)
            {
                now = shot;
                next = -0.10f;
                stage.Begin(shot < 0 ? reel.Bare : shot == Shots.Count ? reel.Done : reel.Begins[shot]);
            }
            last = at;
            stage.Clear();
            if (shot < 0) { Titles(stage, reel.Words, beat); return; }
            if (shot == Shots.Count) { Painted(stage, beat); return; }
            var s = Shots[shot];
            float t = at - s.From, cut = Mathf.Exp(-t * 16f);
            for (; next <= t; next += Tick) foreach (var a in s.Cast) stage.Spray(a, next);
            stage.Play(s, t);
            stage.Shoot(s.Eye(t), at, s.Shake, s.Rush + 0.35f * cut, Mathf.Lerp(s.Bright, 0.8f, s.Painted), 1.3f, 0.12f + 0.5f * cut, Mathf.Lerp(0.25f, 0.15f, s.Painted));
        }
    }
}
