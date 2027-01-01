using Manor.Sim;
using UnityEngine;

namespace Manor
{
    /// <summary>
    /// What is heard. The guest hears the room they are in, from where it is in the picture, and the next ones through the walls. The house hears where it looks,
    /// and a bell for every room the guest walks into.
    /// </summary>
    public sealed class ManorAudio
    {
        readonly AudioSource drone;
        readonly AudioSource[] shots = new AudioSource[20];
        readonly int who;
        int nextShot, second;
        float heart, mood;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <param name="who">Who listens here, or -1 for somebody who only watches, who hears what the guest does.</param>
        public ManorAudio(GameObject host, int who)
        {
            this.who = who;
            ManorSounds.Prepare();
            drone = Source(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        void Shot(ManorNoise which, float volume, float pan = 0f, float vary = 0.05f, int more = 0)
        {
            var clip = ManorSounds.Get(which, more);
            if (clip == null || volume < 0.02f || Time.timeScale <= 0f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Sfx.Volume);
            s.pitch = 1f + Random.Range(-vary, vary);
            s.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            s.Play();
        }

        /// <summary>From the hands of whoever plays here: see Hands.Heard.</summary>
        public void Click(int what) { if (what != 0) Shot(what == 1 ? ManorNoise.Pick : ManorNoise.No, 0.5f, 0f, 0f); }

        static ManorNoise Voice(Card kind) => kind == Card.Butler ? ManorNoise.Butler : kind == Card.Hound ? ManorNoise.Hound : ManorNoise.Cook;

        public void Happen(Match g, in Sim.Event e)
        {
            bool house = who >= 0 && g.IsHouse == who;
            var room = house ? g.Host.Room : g.Guest.Room;
            // As loud as it is near: here, next door or further off. Left and right are those of the picture
            float near = 0.07f, pan = 0f;
            if (e.Room == room)
            {
                near = 1f;
                pan = House.Shots[(int)room][house ? g.Host.Cam : g.Guest.Cam].Side(e.At) * 0.7f;
            }
            else foreach (var d in House.DoorsOf[(int)room]) if (d.Other(room) == e.Room) near = 0.3f;
            switch (e.Kind)
            {
                case Ev.Foot: Shot(ManorNoise.Foot, near * (e.N == 1 ? 0.5f : 0.25f), pan, 0.12f); break;
                case Ev.Tug: Shot(ManorNoise.Tug, near * 0.6f, pan); break;
                case Ev.Search: Shot(ManorNoise.Search, near * 0.5f, pan); break;
                case Ev.Take: Shot(e.N >= (int)Loot.Key0 ? ManorNoise.Key : e.N == (int)Loot.Dust ? ManorNoise.Dust : ManorNoise.Take, near * 0.7f, pan, 0f); break;
                case Ev.Bite: Shot(ManorNoise.Bite, near, pan); break;
                case Ev.Drink: Shot(ManorNoise.Drink, near * 0.6f, pan); break;
                case Ev.Hurt: Shot(ManorNoise.Hurt, near * 0.9f, pan); break;
                case Ev.Shove: Shot(ManorNoise.Shove, near * 0.7f, pan); break;
                case Ev.Shot: Shot(ManorNoise.Shot, near * 0.9f, pan); break;
                case Ev.Pop: Shot(ManorNoise.Pop, near * 0.8f, pan); break;
                case Ev.Hit: Shot(ManorNoise.Hit, near * 0.8f, pan); break;
                case Ev.Fall: Shot(ManorNoise.Fall, near * 0.8f, pan); break;
                case Ev.Click: Shot(ManorNoise.Click, near * 0.7f, pan); break;
                case Ev.Snap: Shot(ManorNoise.Snap, near, pan); break;
                case Ev.Rattle: case Ev.Shut: case Ev.Unlock: Shot(ManorNoise.Rattle, near * 0.8f, pan); break;
                case Ev.Open: Shot(ManorNoise.Door, house ? near * 0.6f : 0.9f, house ? pan : 0f, 0.03f); break;
                case Ev.Enter: if (house) Shot(ManorNoise.Bell, 0.5f, 0.5f, 0f, (int)e.Room); break;
                case Ev.Hop: if (house) Shot(ManorNoise.Hop, 0.35f); break;
                case Ev.Play:
                    var what = (Card)e.N;
                    if (house || e.Room == room && !g.Guest.Away) Shot(what == Card.Dark ? ManorNoise.Dark : what == Card.Lock ? ManorNoise.Rattle : ManorNoise.Play, 0.7f, pan);
                    break;
                case Ev.Wake: Shot(Voice((Card)e.N), near * 0.8f, pan); break;
                case Ev.Windup: Shot(ManorNoise.Windup, near * 0.8f, pan); break;
                case Ev.Strike: Shot(ManorNoise.Shove, near * 0.5f, pan); break;
                case Ev.Follow: if (e.Room == room) { Shot(ManorNoise.Door, 0.6f, pan); Shot(ManorNoise.Cook, 0.7f, pan); } break;
                case Ev.Chime: Shot(ManorNoise.Chime, 0.7f, 0f, 0f); break;
                case Ev.End: bool left = e.N == (int)How.Out; Shot(left ? ManorNoise.Out : ManorNoise.Lost, 0.8f, 0f, 0f); break;
            }
        }

        /// <param name="open">It has begun.</param>
        public void Update(Match g, bool open)
        {
            ManorSounds.Collect();
            float dt = Time.deltaTime;
            bool house = who >= 0 && g.IsHouse == who, on = open && g.Phase == Phase.Visit;
            bool any = false;
            foreach (var f in g.Foes) any |= f.Alive && f.Room == g.Guest.Room;
            mood = Mathf.MoveTowards(mood, !on ? 0f : any && !house ? 1f : g.Guest.Count / 4f, dt * 0.7f);
            if (drone.clip == null && (drone.clip = ManorSounds.Get(ManorNoise.Drone)) != null) drone.Play();
            drone.volume = Mathf.Lerp(drone.volume, (Time.timeScale > 0f ? Sfx.Volume : 0f) * (0.13f + mood * 0.27f), 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            heart -= dt;
            if (!on) return;
            if (!house && g.Guest.Hp <= 35f && g.Guest.Act != Act.Dead && heart <= 0f) { heart = 0.85f; Shot(ManorNoise.Heart, 0.7f, 0f, 0f); }
            int now = Mathf.CeilToInt(g.Left);
            if (now != second && now <= 10) Shot(ManorNoise.Tick, 0.6f, 0f, 0f);
            second = now;
        }
    }
}
