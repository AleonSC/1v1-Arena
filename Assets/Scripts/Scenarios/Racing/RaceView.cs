using Racing.Procedural;
using Racing.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Racing
{
    /// <summary>
    /// The whole picture: circuit, city, cars, cameras, effects, sound and HUD. It only ever looks at a RaceState,
    /// so it works the same whether that came from the simulation here or from an online host.
    /// </summary>
    public sealed class RaceView
    {
        const string RecordKey = "apexBestLap";

        readonly Track track;
        readonly CarView[] cars = new CarView[Race.CarCount];
        readonly ChaseCamera[] chase = new ChaseCamera[Race.Players];
        readonly bool[] shown = new bool[Race.Players];
        readonly PlayerState[] seen = new PlayerState[Race.Players];
        readonly Effects effects;
        readonly RaceAudio sound;
        readonly RaceHud hud;
        float time = float.MaxValue, record;

        public RaceView(Transform root, Track track)
        {
            this.track = track;
            record = PlayerPrefs.GetFloat(RecordKey, 0);
            SetUpSky(root);

            var look = new Look();
            foreach (var mesh in TrackMesh.Build(track)) look.Spawn("Track", mesh, root);
            foreach (var mesh in CityMesh.Build(track)) look.Spawn("City", mesh, root);
            look.Spawn("Ground", CityMesh.Ground(), root, false);

            var trail = look.Glow(new Color(3f, 3f, 3f, 1f));
            var flame = look.Glow(new Color(0.5f, 1.6f, 5f, 0.9f));
            var rubber = Make.Unlit(Color.white);
            for (int i = 0; i < cars.Length; i++) cars[i] = new CarView(look, trail, flame, rubber, i, root);

            for (int i = 0; i < chase.Length; i++)
            {
                var cam = Make.Cam(root, "Camera " + (i + 1), Color.black);
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 4500f;
                cam.cullingMask = ~(1 << Make.PrivateLayer(1 - i)); // the other player's speed streaks
                cam.GetComponent<PostFx>().Set(0.55f, 0.9f, 0.3f, 1.05f, 0.12f);
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                chase[i] = new ChaseCamera(cam);
            }
            effects = new Effects(look, root, chase);
            sound = new RaceAudio(root.gameObject);
            hud = new RaceHud(track);
        }

        static void SetUpSky(Transform root)
        {
            var sky = Resources.Load<Shader>("DuskSky");
            if (sky != null) RenderSettings.skybox = new Material(sky);
            Make.Atmosphere(new Color(0.20f, 0.16f, 0.34f), new Color(0.34f, 0.18f, 0.24f), new Color(0.06f, 0.05f, 0.09f), new Color(0.3f, 0.17f, 0.24f), 0.0009f);
            // As bright as 2.2 is where intensity counts in linear light, which is not the default here.
            bool linear = GraphicsSettings.lightsUseLinearIntensity && QualitySettings.activeColorSpace == ColorSpace.Linear;
            var sun = Make.Sun(root, new Color(1f, 0.72f, 0.5f), linear ? 2.2f : 1.43f, Vector3.zero);
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.68f, -0.36f, -0.71f));

            // One capture of the sky gives paint, glass and tarmac something to reflect.
            var probe = new GameObject("Sky Reflection").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(root, false);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0;
            probe.resolution = 256;
            probe.size = Vector3.one * 10000f;
            probe.RenderProbe();
        }

        public void Update(RaceState state, float dt)
        {
            for (int i = 0; i < shown.Length; i++) shown[i] = GameManager.ViewportFor(i).HasValue;
            if (state.time < time - 0.25f) Restart(state);
            time = state.time;

            for (int i = 0; i < cars.Length; i++)
            {
                cars[i].Update(track, state.cars[i], dt, Time.time);
                if (dt > 0) effects.Update(cars[i], state.cars[i], i, dt);
            }
            hud.Update(dt);
            for (int i = 0; i < chase.Length; i++)
            {
                if (shown[i])
                {
                    React(i, seen[i], state.players[i]);
                    chase[i].Follow(track, state.cars[i], dt);
                    effects.Streak(i, state.cars[i].along, dt);
                }
                seen[i] = state.players[i];
            }
            sound.Update(track, state, shown, dt);
        }

        void Restart(RaceState state)
        {
            foreach (var car in cars) car.Reset();
            effects.Clear();
            hud.Reset();
            for (int i = 0; i < chase.Length; i++)
            {
                chase[i].Snap(state.cars[i].pose);
                seen[i] = state.players[i];
            }
        }

        /// <summary>Turns what has happened to a player since the last frame into sound, sparks and messages.</summary>
        void React(int player, in PlayerState was, in PlayerState now)
        {
            ChaseCamera view = chase[player];
            if (now.walls != was.walls)
            {
                view.Shake(now.wall / 35f);
                effects.Sparks(cars[player], Mathf.Sign(cars[player].Side), 18);
                sound.Crash(now.wall / 28f);
            }
            if (now.bumps != was.bumps)
            {
                view.Shake(0.15f + now.bump / 45f);
                sound.Crash(0.25f + now.bump / 30f);
            }
            if (now.landings != was.landings)
            {
                view.Shake(now.landing / 28f);
                sound.Crash(now.landing / 45f);
            }
            if (now.slings != was.slings) hud.Message(player, "SLINGSHOT", 0.7f, Look.Pink);
            if (now.boosts != was.boosts)
            {
                sound.Boost();
                view.Shake(0.25f);
            }
            if (now.laps == was.laps) return;

            sound.Chime();
            bool best = record <= 0 || now.lastLap < record;
            if (best)
            {
                record = now.lastLap;
                PlayerPrefs.SetFloat(RecordKey, record);
            }
            if (now.finish >= 0) hud.Message(player, "FINISH", 2f, Color.white);
            else if (now.laps == Race.LapCount - 1) hud.Message(player, "FINAL LAP", 1.6f, Color.white);
            else hud.Message(player, (best ? "RECORD " : "") + RaceHud.Format(now.lastLap), 1.6f, best ? Look.Cyan : Color.white);
        }

        public void DrawHud(RaceState state)
        {
            for (int i = 0; i < Race.Players; i++)
            {
                var view = GameManager.ViewportFor(i);
                if (view.HasValue) hud.Draw(state, i, new Rect(view.Value.x * UI.W, 0, view.Value.width * UI.W, UI.H), record);
            }
        }
    }
}
