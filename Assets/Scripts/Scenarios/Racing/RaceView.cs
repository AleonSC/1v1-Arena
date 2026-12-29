using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>
    /// The whole picture: circuit, surroundings, cars, cameras, effects, sound and HUD. It only ever looks at a RaceState,
    /// so it works the same whether that came from the simulation here or from an online host.
    /// </summary>
    public sealed class RaceView
    {
        /// <summary>Where the best lap of each circuit is kept, in the order of Layout.All.</summary>
        static readonly string[] RecordKeys = { "apexBestLap2", "apexBestLapHarbour", "apexBestLapPass", "apexBestLapMesa", "apexBestLapOrbit" };

        readonly Track track;
        readonly Surroundings surroundings;
        readonly CarView[] cars = new CarView[Race.CarCount];
        readonly ChaseCamera[] chase = new ChaseCamera[Race.Players];
        readonly bool[] shown = new bool[Race.Players];
        readonly PlayerState[] seen = new PlayerState[Race.Players];
        readonly float[] unsure = new float[Race.Players]; // for how long more has been seen of them than there is
        readonly int[] charged = new int[Race.Players]; // the size of slingshot each had saved up
        readonly Vector4[] carAt = new Vector4[Race.CarCount], carWay = new Vector4[Race.CarCount], carGlow = new Vector4[Race.CarCount];
        readonly Effects effects;
        readonly ItemView items;
        readonly WormholeView wormholes;
        readonly bool[] inside = new bool[Race.Players]; // who was in a wormhole
        readonly RaceAudio sound;
        readonly RaceHud hud;
        float time = float.MaxValue, record, clock;
        int events;
        bool finished;

        public RaceView(Transform root, Track track)
        {
            this.track = track;
            record = PlayerPrefs.GetFloat(RecordKeys[track.Which], 0);
            World world = World.Of(track);
            Theme theme = world.Theme;
            var look = new Look(track, world);
            var meshes = new Meshes();
            surroundings = new Surroundings(track, world, look, root);

            var rubber = Make.Unlit(Color.white);
            for (int i = 0; i < cars.Length; i++) cars[i] = new CarView(look, meshes, rubber, i, root);
            items = new ItemView(look, meshes, track, root);

            for (int i = 0; i < chase.Length; i++)
            {
                var cam = Make.Cam(root, "Camera " + (i + 1), Color.black);
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 4500f;
                cam.depthTextureMode |= DepthTextureMode.Depth; // smoke fades out where it meets things
                cam.cullingMask = ~(1 << Make.PrivateLayer(1 - i)); // the other player's rush of air
                var post = cam.GetComponent<PostFx>();
                post.Set(theme.bloom, theme.threshold, theme.vignette, theme.saturation, theme.contrast);
                post.Dark = theme.shade;
                post.Light = theme.tint;
                post.Occlusion = 0.55f;
                post.Shafts = theme.shafts;
                post.ShaftsFrom = theme.sun;
                post.Grain = 0.18f;
                post.Fringe = 0.18f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                chase[i] = new ChaseCamera(cam, i);
                cam.gameObject.AddComponent<RaceLens>().Before = () => surroundings.Seen(cam);
            }
            wormholes = new WormholeView(look, track, root);
            effects = new Effects(look, meshes, track, root);
            sound = new RaceAudio(root.gameObject);
            hud = new RaceHud(track);
        }

        public void Update(RaceState state, float dt)
        {
            for (int i = 0; i < shown.Length; i++) shown[i] = GameManager.ViewportFor(i).HasValue;
            if (state.time < time - 0.25f) Restart(state);
            time = state.time;
            clock += dt;
            Shader.SetGlobalFloat("_ApexTime", clock);

            effects.Begin(clock);
            for (int i = 0; i < cars.Length; i++)
            {
                cars[i].Update(track, state.cars[i], dt, clock);
                cars[i].Light(state.cars[i], i, carAt, carWay, carGlow);
                if (dt > 0) effects.Update(cars[i], state.cars[i], i, dt);
            }
            Shader.SetGlobalVectorArray("_ApexCar", carAt);
            Shader.SetGlobalVectorArray("_ApexCarWay", carWay);
            Shader.SetGlobalVectorArray("_ApexCarGlow", carGlow);
            items.Update(state, effects, clock, dt);
            wormholes.Update(state, effects, dt);
            Happened(state);
            hud.Update(dt);
            sound.Update(track, state, shown, dt);
            for (int i = 0; i < cars.Length; i++) if (sound.Shifted(i)) effects.Backfire(cars[i]);
            for (int i = 0; i < chase.Length; i++)
            {
                if (shown[i])
                {
                    React(i, seen[i], state.players[i], state.cars[i]);
                    chase[i].Follow(track, state.cars[i], dt);
                    effects.Rush(i, state.cars[i], dt);
                }
                if (!finished && state.players[i].finish >= 0)
                {
                    finished = true;
                    effects.Celebrate();
                }
                // Online, something can be foreseen, taken back and foreseen again within a few frames. That is one thing, not two.
                PlayerState most = PlayerState.Most(seen[i], state.players[i]);
                unsure[i] = most.Counts == state.players[i].Counts ? 0 : unsure[i] + dt;
                seen[i] = unsure[i] > 0.4f ? state.players[i] : most;
            }
            surroundings.Update(state, chase, clock, dt);
            effects.Finish(dt);
        }

        void Restart(RaceState state)
        {
            foreach (var car in cars) car.Reset();
            effects.Clear();
            hud.Reset();
            sound.Reset();
            events = (int)state.eventCount;
            finished = false;
            for (int i = 0; i < chase.Length; i++)
            {
                chase[i].Snap(state.cars[i].pose);
                seen[i] = state.players[i];
                inside[i] = false;
            }
        }

        /// <summary>Shows and sounds what the power-ups have done anywhere on the track since the last frame.</summary>
        void Happened(RaceState state)
        {
            int count = (int)state.eventCount;
            for (events = Mathf.Max(events, count - Items.Kept); events < count; events++)
            {
                var e = state.events[events % Items.Kept];
                Frame f = track.At(e.lane, e.s);
                Vector3 at = f.Point(e.x, e.y + (e.what == Happening.Box || e.what == Happening.Bang ? 0 : 0.6f));
                CarView nearest = cars[0];
                foreach (var car in cars) if ((car.Middle - at).sqrMagnitude < (nearest.Middle - at).sqrMagnitude) nearest = car;
                effects.Show(e, at, f.forward, nearest.Velocity);
                float loudest = 0, pan = 0;
                for (int i = 0; i < chase.Length; i++)
                {
                    if (!shown[i]) continue;
                    Vector3 to = at - chase[i].Camera.transform.position;
                    float near = 1 - Mathf.Clamp01((to.magnitude - 8f) / (e.what == Happening.Bang || e.what == Happening.Pulse ? 260f : 70f));
                    if (e.what == Happening.Bang) chase[i].Shake(1.1f * Mathf.Clamp01(1 - to.magnitude / 45f));
                    if (e.what == Happening.Pulse) chase[i].Shake(0.7f * Mathf.Clamp01(1 - to.magnitude / 60f));
                    if (near <= loudest) continue;
                    loudest = near;
                    pan = shown[0] && shown[1] ? (i == 0 ? -0.4f : 0.4f) : 0.7f * Vector3.Dot(to.normalized, chase[i].Camera.transform.right);
                }
                sound.Happened(e.what, loudest, pan);
            }
        }

        /// <summary>Turns what has happened to a player since the last frame into sound, sparks and messages.</summary>
        void React(int player, in PlayerState was, in PlayerState now, in CarState car)
        {
            ChaseCamera view = chase[player];
            bool turbo = now.uses > was.uses && (Item)(int)now.lastUsed == Item.Turbo;
            if (now.walls > was.walls)
            {
                view.Shake(now.wall / 35f);
                effects.Sparks(cars[player], Mathf.Sign(car.pose.x), 26);
                sound.Crash(player, now.wall / 28f);
            }
            if (now.bumps > was.bumps)
            {
                view.Shake(0.15f + now.bump / 45f);
                sound.Bump(player, now.bump / 25f);
            }
            if (now.landings > was.landings)
            {
                view.Shake(now.landing / 28f);
                effects.Landing(cars[player], Mathf.Clamp01(now.landing / 22f));
                sound.Land(player, now.landing / 25f);
            }
            if (car.Inside != inside[player])
            {
                inside[player] = car.Inside;
                hud.Warp(player, car.Inside);
                sound.Warp(player, car.Inside);
            }
            int level = Car.LevelOf(car.charge);
            if (level > charged[player])
            {
                effects.Charged(cars[player], level);
                sound.Charged(player, level);
            }
            charged[player] = level;
            bool slung = now.slings > was.slings;
            if (slung)
            {
                int size = Mathf.Clamp((int)now.sling, 1, Car.ChargeLevels);
                hud.Slung(player, size);
                effects.Sling(cars[player], size);
                sound.Sling(player, size);
                view.Shake(0.10f + 0.08f * size);
                view.Kick(0.35f + 0.3f * size);
            }
            if (now.boosts > was.boosts && !slung)
            {
                if (!turbo) sound.Boost(player);
                view.Shake(0.2f);
                view.Kick(0.7f);
            }
            if (now.boxes > was.boxes) hud.Took(player);
            if (now.uses > was.uses)
            {
                hud.Used(player, (Item)(int)now.lastUsed);
                sound.Used(player, (Item)(int)now.lastUsed);
                if (turbo) view.Kick(1f);
            }
            if (now.hits > was.hits)
            {
                hud.Hit(player);
                view.Shake(0.5f);
            }
            if (now.laps <= was.laps) return;

            bool best = record <= 0 || now.lastLap < record;
            if (best)
            {
                record = now.lastLap;
                PlayerPrefs.SetFloat(RecordKeys[track.Which], record);
            }
            sound.Lap(player, now.finish >= 0, now.laps == Race.LapCount - 1, now.place == 1);
            if (now.finish >= 0) hud.Message(player, "FINISH", 2f, Color.white);
            else if (now.laps == Race.LapCount - 1) hud.Message(player, "FINAL LAP", 1.6f, Look.Gold);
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
