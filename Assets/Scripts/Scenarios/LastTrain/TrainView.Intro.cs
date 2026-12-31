using Train.Sim;
using UnityEngine;

namespace Train
{
    // Puts TrainIntro on screen before the round, with the train, the desert and the two that are there anyway.
    public sealed partial class TrainView
    {
        /// <summary>What only the intro has.</summary>
        sealed class Extras
        {
            public readonly Transform[] Cars = new Transform[TrainIntro.More.Length];
            public readonly Rolling[] Wheels = new Rolling[TrainIntro.More.Length * 4];
            public Transform Weed, Station;
            public readonly TrainCut Cut = new TrainCut();
            public readonly TrainState State = new TrainState();
            public float Puffs, Motes, Dust;
            public bool On;
        }

        /// <summary>How far into the intro we are: see Scenario.IntroAt.</summary>
        public float IntroAt = -1f;
        Extras extras; // made while the briefing is up, gone once the round starts

        /// <summary>True while the screen is the intro's.</summary>
        bool Introducing(float dt)
        {
            if (IntroAt >= TrainIntro.End) { if (extras != null) Leave(); return false; }
            if (extras == null) Prepare();
            if (IntroAt < 0f) return false;
            if (!extras.On) Enter();
            Introduce(IntroAt, dt);
            return true;
        }

        void Prepare()
        {
            extras = new Extras();
            int w = 0;
            for (int i = 0; i < extras.Cars.Length; i++)
            {
                int kind = TrainIntro.More[i].Kind;
                var car = extras.Cars[i] = TrainLook.Add(TrainLine.Names[kind], root, TrainLook.Goes.Train);
                for (int n = 0; n < 4; n++) extras.Wheels[w++] = Wheel("Wheels", car, TrainLand.Axle(kind, n), TrainLand.Small, 1f);
                car.gameObject.SetActive(false);
            }
            extras.Weed = TrainLook.Add("Weed", root, TrainLook.Goes.Self);
            extras.Weed.localScale = Vector3.one * TrainIntro.WeedSize;
            foreach (var r in extras.Weed.GetComponentsInChildren<Renderer>()) r.sharedMaterial = TrainLook.Solid("Wood", TrainLook.Goes.Self); // this close it isn't only a shadow
            extras.Weed.gameObject.SetActive(false);
            extras.Station = TrainLook.Add("Station", root, TrainLook.Goes.Train);
            extras.Station.gameObject.SetActive(false);
            audio.PrepareIntro();
        }

        void Enter()
        {
            extras.On = true;
            bits.Clear();
            foreach (var r in ridges) { r.Rock.gameObject.SetActive(false); r.Ropes.gameObject.SetActive(false); }
            foreach (var t in weeds) t.gameObject.SetActive(false);
            foreach (var t in extras.Cars) t.gameObject.SetActive(true);
            foreach (var t in cars) t.gameObject.SetActive(true);
            chain.gameObject.SetActive(false);
            foreach (var o in own) o.Show(null);
            both.Cut = extras.Cut;
        }

        /// <summary>Everything goes back to where the game has it. What moves in every picture of a round finds its own way.</summary>
        void Leave()
        {
            foreach (var t in extras.Cars) Object.Destroy(t.gameObject);
            Object.Destroy(extras.Weed.gameObject);
            Object.Destroy(extras.Station.gameObject);
            both.Cut = null;
            extras.Cut.Drop();
            audio.LeaveIntro();
            bool on = extras.On;
            extras = null;
            if (!on) return;
            bits.Clear();
            engine.localPosition = new Vector3(0f, 0f, TrainLine.EngineAt);
            foreach (var t in weeds) t.gameObject.SetActive(true);
            foreach (var p in people) p.Show(true);
            TrainLook.NoFace();
            film.Cut();
        }

        void Introduce(float t, float dt)
        {
            bool station = t < TrainIntro.Track, track = t < TrainIntro.Red;
            float ridden = station ? TrainIntro.Stopped : track ? TrainIntro.Stood : TrainIntro.Stood + (t - TrainIntro.Red) * TrainLine.Speed;
            var off = TrainIntro.Train(t);
            Land(ridden);
            for (int c = 0; c < cars.Length; c++) cars[c].localPosition = off + new Vector3(0f, 0f, TrainLine.Middle[c]);
            for (int c = 0; c < extras.Cars.Length; c++) extras.Cars[c].localPosition = off + new Vector3(0f, 0f, TrainIntro.More[c].At);
            engine.localPosition = off + new Vector3(0f, 0f, TrainLine.EngineAt);
            float rolled = track ? TrainIntro.Gone(t) + 200f : ridden;
            Roll(rolled);
            foreach (var w in extras.Wheels) w.What.localRotation = Quaternion.Euler(TrainLand.Rolled(rolled, w.Radius), 0f, 0f);
            if (extras.Weed.gameObject.activeSelf != (track && !station)) extras.Weed.gameObject.SetActive(track && !station);
            if (extras.Station.gameObject.activeSelf != station) extras.Station.gameObject.SetActive(station);
            foreach (var p in people) p.Show(!track);

            TrainIntro.Shot shot;
            if (track)
            {
                for (int i = 0; i < shapes.Length; i++) shapes[i] = new Vector4(0f, -500f, 0f, 0f); // nobody up there to throw a shadow
                TrainLook.Set(t, ridden, false, new Vector2(Nowhere, Nowhere + 1f), Vector4.zero, shapes);
                TrainLook.NoFace();
                if (station) shot = Platform(t, dt);
                else
                {
                    TrainIntro.Weed(t, out var at, out var turn);
                    extras.Weed.localPosition = at; extras.Weed.localRotation = turn;
                    if (dt > 0f) Stir(t, at, off, dt);
                    shot = TrainIntro.Beside(t);
                }
            }
            else
            {
                extras.State.Time = t;
                for (int i = 0; i < 2; i++) stands[i] = TrainIntro.Stand(i);
                for (int i = 0; i < 2; i++)
                {
                    poses[i].Build(i, extras.State, stands[i], stands[1 - i], -1f);
                    people[i].Update(poses[i], true, Wind, dt);
                }
                Shapes();
                TrainLook.Set(t, ridden, false, new Vector2(Nowhere, Nowhere + 1f), Vector4.zero, shapes);
                shot = t < TrainIntro.Above ? Eyes(t) : Over(t, dt);
            }
            bits.Update(dt);
            bits.Draw(root);

            both.Show(new Rect(0f, 0f, 1f, 1f));
            shot.Fov = TrainCut.Fit(shot.Fov, both.Wide);
            both.Point(shot.Eye, shot.Look, shot.Fov, shot.Low, t);
            extras.Cut.Set(t, shot, both.Wide);
            audio.Intro(t);
        }

        TrainIntro.Shot Platform(float t, float dt)
        {
            foreach (var n in near) // nothing grows through the station, and no wires either
            {
                var at = n.localPosition;
                if (at.x < 0f && at.x > -13f && at.z < 10f && at.z > (n.name == "Pole" ? -46f : -9f)) n.localScale = Vector3.one * 0.001f;
            }
            for (extras.Motes += dt * 7f; extras.Motes > 1f; extras.Motes -= 1f)
                bits.Mote(new Vector3(Random.Range(-4.2f, 1.5f), TrainLine.Rail + Random.Range(0.6f, 2.6f), Random.Range(-4f, -1.5f)), "Streak", Random.Range(0.005f, 0.012f), new Vector3(0.2f, 0.1f, 5.5f), 1.0f);
            return TrainIntro.Arrive(t);
        }

        /// <summary>Dust, sand in the wind and smoke, beside the track. train: how far it still has to come.</summary>
        void Stir(float t, Vector3 weed, Vector3 train, float dt)
        {
            var e = extras;
            if (TrainIntro.Dusty(t, weed.x))
                for (e.Dust += dt * 9f; e.Dust > 1f; e.Dust -= 1f) bits.Puff(new Vector3(weed.x + 0.1f, TrainIntro.Floor(weed.x) + 0.05f, weed.z), "Dust", 0.05f, 0.24f, 0.7f, new Vector3(-0.5f, 0.25f, 0f), 1.5f);
            float near = TrainLine.Part(TrainIntro.Pass - 1.2f, TrainIntro.Pass, t);
            for (e.Motes += dt * Mathf.Lerp(5f, 40f, near); e.Motes > 1f; e.Motes -= 1f)
                bits.Mote(new Vector3(Random.Range(1.6f, 3.2f) + (near > 0.5f ? 0f : 2.5f), TrainLine.Rail + Random.Range(-0.35f, 1.3f), Random.Range(-9f, -2f)), "Streak", Random.Range(0.006f, 0.014f), near > 0.5f ? new Vector3(0.6f, 0.4f, 17f) : new Vector3(-6.5f, 0.1f, 0.6f), 0.7f);
            if (TrainIntro.Risen(t) > 0f)
                for (e.Puffs += dt * 11f; e.Puffs > 1f; e.Puffs -= 1f)
                    bits.Puff(train + new Vector3(0f, 0.15f, TrainLine.EngineAt + 12.03f), "Smoke", 0.7f, Random.Range(3.6f, 5.2f), 2.6f, new Vector3(Random.Range(-0.7f, 0.2f), Random.Range(3.4f, 4.6f), 13f), 0.25f);
            if (TrainIntro.Passing(t) && Random.value < dt * 30f) bits.Puff(new Vector3(Random.Range(0.9f, 1.35f), TrainLine.Rail - 0.12f, Random.Range(-3.4f, 0.2f)), "Dust", 0.04f, Random.Range(0.12f, 0.30f), 0.5f, new Vector3(0.2f, 0.7f, 8f), 1f);
        }

        TrainIntro.Shot Eyes(float t)
        {
            int who = t < TrainIntro.Blue ? 0 : 1;
            var e = TrainIntro.Stare(who, t);
            Vector3 hat = poses[who].HatAt; var turned = poses[who].HatTurn;
            people[who].Stare(e.Aside, -0.12f * e.Tight, e.Tight, e.Shut);
            if (e.Shut < 0.3f)
                for (int side = -1; side <= 1; side += 2) TrainLook.Draw(Shape.Puff, "Streak", root, TrainIntro.Glint(e, side, hat, turned), turned, Vector3.one * 0.0034f);
            TrainLook.Shine(TrainIntro.Lit(who, turned), t);
            return TrainIntro.Close(who, t, e.Zoom, hat, turned);
        }

        TrainIntro.Shot Over(float t, float dt)
        {
            TrainLook.NoFace();
            foreach (var n in near) if (n.name != "Brush" && n.name != "Pole" && Mathf.Abs(n.localPosition.x) < 9f) n.localScale = Vector3.one * 0.001f; // nothing large under the words
            for (extras.Motes += dt * 9f; extras.Motes > 1f; extras.Motes -= 1f)
                bits.Mote(new Vector3(Random.Range(-6f, 6f), Random.Range(-1.5f, 3.0f), Random.Range(9f, 14f)), "Streak", Random.Range(0.012f, 0.026f), new Vector3(Random.Range(-0.6f, 0.3f), 0f, -TrainLine.Speed * 0.85f), 1.1f);
            return TrainIntro.FromAbove(t);
        }

        /// <summary>It comes up out of black, and goes back into it. From OnGUI.</summary>
        public void DrawIntro()
        {
            if (extras == null || !extras.On || Event.current.type != EventType.Repaint) return;
            float dark = TrainIntro.Dark(IntroAt);
            if (dark > 0f) UI.Fill(new Rect(0f, 0f, UI.W, UI.H), new Color(0f, 0f, 0f, dark));
        }
    }
}
