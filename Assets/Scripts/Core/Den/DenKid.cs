using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>A guest's body: Art/Den/kid.py's skin and clothes, bent by the bones of Rig.cs, and on its limbs whatever else they wear.</summary>
    public sealed class DenKid
    {
        public readonly Transform Root;
        public readonly Stance Stance = new Stance();
        readonly Transform[] limbs = new Transform[Rig.Count]; // and the bones between them
        readonly Vector3[] joints = new Vector3[Rig.Count], sizes = new Vector3[Rig.Count];
        readonly Quaternion[] turns = new Quaternion[Rig.Count];
        readonly List<SkinnedMeshRenderer> soft = new List<SkinnedMeshRenderer>();
        readonly Dictionary<Renderer, SkinnedMeshRenderer> linings = new Dictionary<Renderer, SkinnedMeshRenderer>(); // see Line
        readonly HashSet<Limb> hidden = new HashSet<Limb>();
        readonly DenModel body, wear, pad;
        readonly Transform eyes, blades, cape, load, held;
        readonly List<Renderer> stowed = new List<Renderer>(); // what's in their hands instead of on their back
        Prop carried;
        readonly Dictionary<string, List<Renderer>> mouths = new Dictionary<string, List<Renderer>>();
        readonly Dictionary<string, (Limb limb, Color main, Color second)> want = new Dictionary<string, (Limb, Color, Color)>();
        readonly List<Renderer> controller = new List<Renderer>(), calm = new List<Renderer>(), cross = new List<Renderer>(); // the last two: their brows
        Outfit worn;
        bool dressed, bright, angry;
        Mouth mouth = (Mouth)99;
        float busy, wantBusy, nextBusy;

        /// <summary>Hats that have no room for hair under them, and what hair that stands up or out becomes there.</summary>
        static readonly HashSet<string> Covers = new HashSet<string> { "Cap", "Beanie", "Bucket", "Propeller", "ChefHat", "SpaceHelmet", "PirateHat", "WizardHat", "Viking", "TopHat", "Fedora", "Cowboy" };
        static readonly Dictionary<string, string> Under = new Dictionary<string, string> { ["Curtains"] = "Bowl", ["Spikes"] = "Buzz", ["Afro"] = "Buzz", ["HiTop"] = "Buzz", ["Buns"] = "Long", ["Ponytail"] = "Long" };

        public DenKid(Transform parent, string name)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            for (int i = 0; i < limbs.Length; i++)
            {
                limbs[i] = new GameObject(i < Frame.Limbs ? ((Limb)i).ToString() : ((Rig.Bone)i).ToString()).transform;
                limbs[i].SetParent(Root, false);
            }
            body = DenLook.Add("Kid", Root);
            wear = DenLook.Add("Wear", Root);
            pad = DenLook.Add("Pad", Root);
            foreach (var model in new[] { body, wear })
                for (int i = 0; i < model.All.Count; i++)
                {
                    var (part, made, r) = model.All[i];
                    var bent = DenSkin.Bend(r, Root, limbs);
                    if (bent == r) continue;
                    model.All[i] = (part, made, bent);
                    soft.Add((SkinnedMeshRenderer)bent);
                }
            // These move by themselves, round a point of their own: see kid.py and wear.py.
            eyes = body.Joint("Eyes", Vector3.zero, limbs[(int)Limb.Head]);
            eyes.localPosition = new Vector3(0f, 0.178f, 0f);
            blades = wear.Joint("Blades", Vector3.zero, limbs[(int)Limb.Head]);
            blades.localPosition = new Vector3(0f, 0.408f, -0.006f);
            cape = new GameObject("Cape").transform;
            cape.SetParent(limbs[(int)Limb.Chest], false);
            load = new GameObject("Load").transform;
            load.SetParent(limbs[(int)Limb.Chest], false);
            held = new GameObject("Held").transform;
            held.SetParent(Root, false);
            foreach (var (part, _, r) in body.All)
            {
                if (part == "Brows") calm.Add(r);
                if (part == "Scowl") { cross.Add(r); r.enabled = false; }
                if (part == "Smile" || part == "Grin" || part == "Oh" || part == "Grit")
                {
                    if (!mouths.TryGetValue(part, out var all)) mouths[part] = all = new List<Renderer>();
                    all.Add(r);
                    r.transform.SetParent(limbs[(int)Limb.Head], true);
                }
            }
            foreach (var (part, _, r) in pad.All)
            {
                r.transform.SetParent(limbs[(int)Limb.Pad], true);
                if (part == "Plug") r.gameObject.SetActive(false); // the cable has one of its own
                else controller.Add(r);
            }
        }

        public bool Shown { set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        public void Dress(in Outfit o)
        {
            if (dressed && worn.Same(o)) return;
            Behind(0); // what's on their head is something else now
            Carry(Prop.None);
            dressed = true;
            worn = o;
            want.Clear();
            void Put(string part, Limb limb, Color main, Color second) => want[part] = (limb, main, second);
            Color skin = DenLook.Rgb(Locker.Of(o, Wear.Skin).Paint), hair = DenLook.Rgb(Locker.Of(o, Wear.Dye).Paint), flush = new Color(skin.r, skin.g * 0.8f, skin.b * 0.76f);
            Color Main(Item i) => DenLook.Rgb(i.Paint);
            Color Second(Item i) => DenLook.Rgb(i.Trim);

            Put("Head", Limb.Head, skin, flush);
            Put("Brows", Limb.Head, hair, hair);
            Put("Scowl", Limb.Head, hair, skin);
            Item hat = Locker.Of(o, Wear.Hat), face = Locker.Of(o, Wear.Face), back = Locker.Of(o, Wear.Back), top = Locker.Of(o, Wear.Top), legs = Locker.Of(o, Wear.Legs), shoes = Locker.Of(o, Wear.Shoes), wired = Locker.Of(o, Wear.Pad);
            string style = Locker.Of(o, Wear.Hair).Model;
            if (hat.Model != null && Covers.Contains(hat.Model) && Under.TryGetValue(style, out string less)) style = less;
            if (hat.Model == "SpaceHelmet") style = "Buzz";
            Put("Hair" + style, Limb.Head, hair, hair);
            if (hat.Model != null) Put(Fitted(hat.Model, style), Limb.Head, Main(hat), Second(hat));
            if (face.Model != null) Put(face.Model, Limb.Head, face.Model == "Mustache" ? hair : Main(face), Second(face));
            Stance.Laden = back.Model != null;
            if (back.Model != null)
            {
                Put(back.Model, Limb.Chest, Main(back), Second(back));
                Put(back.Model + "Strap", Limb.Chest, Main(back), Second(back)); // what bends of it
            }

            bool tee = top.Model == "Tee", longLegs = legs.Model != "Short", stub = hidden.Contains(Limb.ArmL);
            Color sleeve = top.Cloth == "Varsity" ? DenLook.Rgb(0xF2EEE4) : Main(top);
            Put("Chest" + top.Model, Limb.Chest, Main(top), Second(top));
            if (top.Print > 0) Put("Print" + top.Model, Limb.Chest, Color.white, Color.white);
            Put("Legs" + legs.Model, Limb.Hips, Main(legs), Second(legs));
            for (int side = 0; side < 2; side++)
            {
                string s = side == 0 ? "L" : "R";
                Limb On(Limb left) => left + side;
                Put("Arm" + top.Model + s, On(Limb.ArmL), stub ? Main(top) : sleeve, stub ? Main(top) : Second(top));
                Put((tee ? "ArmSkin" : "Hand") + s, On(Limb.HandL), skin, skin); // all of a bare arm, or only what a sleeve leaves of it
                if (!longLegs)
                {
                    Put("LegSkin" + s, On(Limb.ShinL), skin, skin);
                    Put("Sock" + s, On(Limb.ShinL), skin, skin);
                }
                Put("Foot" + s, On(Limb.FootL), Main(shoes), Second(shoes));
                if (shoes.Bright) Put("FootLights" + s, On(Limb.FootL), Second(shoes), Second(shoes));
            }
            bright = shoes.Bright;

            Wearing(body, top, legs, shoes);
            Wearing(wear, null, null, null);
            foreach (var (part, made, r) in pad.All)
            {
                if (part == "Plug") continue;
                if (part == "PadLights") { r.gameObject.SetActive(wired.Bright); pad.Paint(r, Main(wired), Second(wired)); continue; }
                pad.Paint(r, Main(wired), Second(wired));
                if (made == "Plastic") r.sharedMaterial = wired.Cloth != null ? DenLook.Cloth(wired.Cloth) : DenLook.Get("Plastic", false);
            }
            blades.gameObject.SetActive(hat.Model == "Propeller");
            Measure();
        }

        /// <summary>What sits on top of hair is there once more for every style that stands up, called after both: see Art/Den/hats.py.</summary>
        string Fitted(string hat, string hair) => wear.All.Exists(p => p.part == hat + hair) ? hat + hair : hat;

        void Wearing(DenModel model, Item top, Item legs, Item shoes)
        {
            foreach (var (part, made, r) in model.All)
            {
                if (part == "Eyes" || part == "Blades" || mouths.ContainsKey(part)) continue;
                bool on = want.TryGetValue(part, out var w), bends = r is SkinnedMeshRenderer;
                r.gameObject.SetActive(on && !(bends && Gone(w.limb)));
                if (!on) continue;
                // What's stiff is modelled with its joint at the origin, so while it hangs straight it can be moved as it is.
                Transform limb = part == "Cape" ? cape : part == "Axe" || part == "Board" ? load : limbs[(int)w.limb], node = r.transform;
                if (!bends && node.parent != limb)
                {
                    Vector3 where = Root.InverseTransformPoint(node.position), big = node.lossyScale / Root.lossyScale.x;
                    Quaternion turned = Quaternion.Inverse(Root.rotation) * node.rotation;
                    node.SetParent(limb, false);
                    node.localPosition = where; node.localRotation = turned; node.localScale = big;
                }
                model.Paint(r, w.main, w.second);
                if (made == "Print") model.Cell(r, top.Print);
                if (made != "Cloth" || top == null) continue;
                Item of = w.limb == Limb.Chest || w.limb == Limb.ArmL || w.limb == Limb.ArmR ? top : w.limb == Limb.Hips ? legs : w.limb == Limb.FootL || w.limb == Limb.FootR ? shoes : null;
                r.sharedMaterial = DenLook.Cloth(of?.Cloth);
            }
        }

        /// <summary>Puts the body where the guest is. t: any clock, a little different for each. look: a spot in the room.</summary>
        public void Show(Guest g, float t, float dt, Vector3 look)
        {
            Shown = g.Here;
            if (!g.Here) return;
            if (t > nextBusy) { nextBusy = t + 0.6f + Mathf.Repeat(t * 7.3f, 1.6f); wantBusy = Mathf.Repeat(t * 3.7f, 1f); }
            busy = Mathf.MoveTowards(busy, wantBusy, dt * 1.5f);
            Stance.Take(g, t, busy, look);
            Root.localPosition = new Vector3(g.At.x, 0f, g.At.y);
            Root.localRotation = Quaternion.Euler(0f, g.Turn, 0f);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, t * (140f + 500f * g.Pace) % 360f, 0f);
            // A cape is as long as they are: it gathers behind whoever sits down.
            float down = g.Now == Doing.Sitting ? Guest.Seated(g.Clock) : g.Now == Doing.Rising ? 1f - Q.Ease(g.Clock / Guest.RiseTime) : g.Down ? 1f : 0f, high = 1f - 0.29f * down;
            bool bag = g.Seat >= 0 && Floor.Seats[g.Seat].Kind == Rest.Beanbag;
            if (bag) high = 1f - 0.45f * down;
            cape.localScale = new Vector3(1f, high, 1f);
            cape.localPosition = new Vector3(0f, 0.32f * (1f - high), 0f);
            cape.localRotation = Quaternion.identity;
            load.localPosition = new Vector3(0f, (bag ? 0.13f : 0.03f) * down, 0f); // and what's stiff rides up
            if (bright) // they light up with every step
                for (int side = 0; side < 2; side++)
                {
                    float step = Mathf.Repeat(g.Steps / 1.02f + side * 0.5f, 1f);
                    body.Glow(side == 0 ? "FootLightsL" : "FootLightsR", g.Pace > 0.2f ? (step < 0.2f ? 4f : 0.5f) : 0.8f + 0.4f * Mathf.Sin(t * 2f + side * 3f));
                }
        }

        /// <summary>Somebody at the table in Cube Rage, standing where Root is.</summary>
        public void Show(in Cuber c)
        {
            Stance.Take(c);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, c.T * 140f % 360f, 0f);
        }

        /// <summary>Somebody in the air in Golden Parachute. at: the middle of them, heading: where they're going, in degrees.</summary>
        public void Show(in Faller f, Vector3 at, float heading)
        {
            Quaternion turn = Quaternion.Euler(0f, heading, 0f) * f.Turn();
            Root.localPosition = f.Now == Faller.Way.Stand ? at : at + Faller.Root(turn);
            Root.localRotation = turn;
            Stance.Take(f);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, f.T * 900f % 360f, 0f);
        }

        /// <summary>Somebody at a desk in Drop Quiz, standing where Root is.</summary>
        public void Show(in Quizzer q)
        {
            Stance.Take(q);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, q.T * 140f % 360f, 0f);
        }

        /// <summary>One of their limbs, to put something on.</summary>
        public Transform On(Limb limb) => limbs[(int)limb];

        /// <summary>Somebody with a briefcase in the Handoff, standing where Root is.</summary>
        public void Show(in Carrier c)
        {
            Stance.Take(c);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, c.T * (140f + 500f * c.Pace) % 360f, 0f);
            for (int side = 0; bright && side < 2; side++) body.Glow(side == 0 ? "FootLightsL" : "FootLightsR", c.Pace > 0.2f ? (Mathf.Repeat(c.Steps / 1.02f + side * 0.5f, 1f) < 0.2f ? 4f : 0.5f) : 0.8f + 0.4f * Mathf.Sin(c.T * 2f + side * 3f));
        }

        static bool OfArm(string part) => part.StartsWith("Arm") || part.StartsWith("Hand");

        /// <summary>
        /// For somebody whose own eyes the camera looks through: everything but their arms goes on this layer, which that camera leaves
        /// out. After Dress. And all of them throws shadows, which nobody needs in the living room.
        /// </summary>
        public void Hide(int layer)
        {
            foreach (var model in new[] { body, wear })
                foreach (var (part, _, r) in model.All)
                {
                    if (!OfArm(part)) r.gameObject.layer = layer;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
        }

        int unseen; // the layer that some of them is on, or 0
        bool armless; // and their arms too
        /// <summary>The layer that at least their head is on, while a camera looks out of it, or 0.</summary>
        public int Unseen => unseen;

        Color shineHead, shineBody;

        /// <summary>Light they give off, all of them and their face: see DenTreats.cs.</summary>
        public void Shine(Color head, Color all)
        {
            if (head == shineHead && all == shineBody) return;
            shineHead = head; shineBody = all;
            foreach (var model in new[] { body, wear })
                foreach (var (part, made, r) in model.All)
                    if (made != "Glow") model.Shine(r, part == "Head" ? head : all);
        }

        /// <summary>
        /// For as long as a camera of the living room looks through their eyes: what it leaves out goes on this layer. That's all but their
        /// arms, or, with a body, no more than the head and what's on it. 0: everybody sees all of them again. arms: those too, since they're only in the way.
        /// </summary>
        public void Behind(int layer, bool body = false, bool arms = false)
        {
            if (unseen == layer && armless == arms && Stance.Own == (layer != 0 && !body)) return;
            unseen = layer;
            armless = arms;
            Stance.Own = layer != 0 && !body;
            foreach (var model in new[] { this.body, wear })
                foreach (var (part, _, r) in model.All)
                    r.gameObject.layer = OfArm(part) ? arms ? layer : 0 : body && !OnHead(part) ? 0 : layer;
            Line(layer != 0 && body);
        }

        /// <summary>Without their head you can see into their collar, so what they wear gets an inside for as long.</summary>
        void Line(bool on)
        {
            foreach (var (part, made, r) in body.All)
            {
                if (made != "Cloth" || !(r is SkinnedMeshRenderer outside)) continue;
                bool shown = on && r.gameObject.activeSelf && !OnHead(part);
                if (!linings.TryGetValue(r, out var inside))
                {
                    if (!shown) continue;
                    soft.Add(linings[r] = inside = DenSkin.Line(outside));
                }
                inside.gameObject.SetActive(shown);
                if (!shown || !want.TryGetValue(part, out var w)) continue;
                inside.sharedMaterial = r.sharedMaterial;
                body.Paint(inside, Color.Lerp(Color.black, w.main, 0.45f), Color.Lerp(Color.black, w.second, 0.45f)); // not much light gets in
            }
        }

        bool OnHead(string part) => part == "Eyes" || part == "Blades" || mouths.ContainsKey(part) || want.TryGetValue(part, out var w) && w.limb == Limb.Head;

        /// <summary>Every limb where the stance has it, and the face that goes with it.</summary>
        void Pose()
        {
            Rig.Solve(Stance, joints, turns, sizes);
            if (hidden.Contains(Limb.ArmL)) Rig.Unarm(joints, turns, sizes);
            for (int i = 0; i < limbs.Length; i++) { limbs[i].localPosition = joints[i]; limbs[i].localRotation = turns[i]; limbs[i].localScale = sizes[i]; }
            var room = new Bounds(joints[(int)Limb.Hips], Vector3.one * (1f + Mathf.Max(1f, Stance.LongL, Stance.LongR)));
            foreach (var skin in soft) skin.localBounds = room;
            eyes.localScale = new Vector3(1f, Mathf.Max(0.05f, Stance.Eyes), 1f);
            foreach (var r in controller) if (r.enabled != Stance.PadShown) r.enabled = Stance.PadShown;
            if (Stance.Mouth != mouth)
            {
                mouth = Stance.Mouth;
                foreach (var m in mouths) foreach (var r in m.Value) r.gameObject.SetActive(m.Key == mouth.ToString());
            }
            if (Stance.Angry == angry) return;
            angry = Stance.Angry;
            foreach (var r in calm) r.enabled = !angry;
            foreach (var r in cross) r.enabled = angry;
        }

        /// <summary>One side of the face-off before a match: see FaceOff.cs. t: its clock. from: where the camera is.</summary>
        public void Show(int side, float t, Taunt taunt, Vector3 from)
        {
            FaceOff.Place(side, t, FaceOff.Front(front), out Vector3 at, out float turn);
            Carry(Prop.None);
            Root.localPosition = at;
            Root.localRotation = Quaternion.Euler(0f, turn, 0f);
            Stance.Take(side, t, taunt, Quaternion.Euler(0f, -turn, 0f) * (from - at - new Vector3(0f, 1.1f, 0f)));
            Pose();
            OnStage(side, t, 1f);
        }

        /// <summary>The same, for whoever comes on in a way of their own: see Entrances.cs. clock: seconds since they did.</summary>
        public void Show(int side, Entrance e, float clock, in Act act)
        {
            Carry(act.Prop);
            Root.localPosition = act.At;
            Root.localRotation = act.Turn;
            Stance.Take(e, side, clock, Quaternion.Inverse(act.Turn) * (act.Eye - act.At - act.Turn * new Vector3(0f, 1.1f, 0f)));
            Pose();
            held.localPosition = act.PropAt;
            held.localRotation = act.PropTurn;
            OnStage(side, clock, act.Wind);
        }

        /// <summary>Puts something in their hands, for as long as an entrance takes. Theirs, if it's what they have on their back anyway.</summary>
        void Carry(Prop prop)
        {
            if (prop == carried) return;
            carried = prop;
            foreach (var r in stowed) r.enabled = true;
            stowed.Clear();
            for (int i = held.childCount - 1; i >= 0; i--) { held.GetChild(i).gameObject.SetActive(false); Object.Destroy(held.GetChild(i).gameObject); }
            string model = Entrances.Model(prop);
            if (model == null) return;

            Item own = Locker.Of(worn, Wear.Back), it = own.Model == model ? own : System.Array.Find(Locker.All(Wear.Back), i => i.Model == model);
            Entrances.Held(prop, out Vector3 at, out Quaternion turn);
            var grip = new GameObject("Grip").transform;
            grip.SetParent(held, false);
            grip.localPosition = at;
            grip.localRotation = turn;
            var block = new MaterialPropertyBlock();
            foreach (var (part, _, r) in wear.All)
            {
                if (own == it && (part == model || part == model + "Strap")) { r.enabled = false; stowed.Add(r); }
                if (part != model) continue;
                // It was made in the place where it hangs, like everything that's stiff: see Wearing.
                Transform node = r.transform, copy = Object.Instantiate(r.gameObject, grip, false).transform;
                bool hung = node.parent == load;
                copy.localPosition = hung ? node.localPosition : Root.InverseTransformPoint(node.position);
                copy.localRotation = hung ? node.localRotation : Quaternion.Inverse(Root.rotation) * node.rotation;
                copy.localScale = hung ? node.localScale : node.lossyScale / Root.lossyScale.x;
                var shown = copy.GetComponent<Renderer>();
                r.GetPropertyBlock(block);
                shown.SetPropertyBlock(block);
                wear.Paint(shown, DenLook.Rgb(it.Paint), DenLook.Rgb(it.Trim));
                shown.enabled = true;
                copy.gameObject.SetActive(true);
            }
        }

        /// <summary>There's a draught on the stage of the face-off, or a good deal more than that. t: any clock.</summary>
        void OnStage(int side, float t, float wind)
        {
            blades.localRotation = Quaternion.Euler(0f, t * 640f % 360f, 0f);
            // A cape blows about, round where it's tied.
            Vector3 neck = new Vector3(0f, 0.29f, -0.06f);
            Quaternion blown = Quaternion.Euler((5f + 2.5f * Mathf.Sin(t * 6.3f + side) + 1.5f * Mathf.Sin(t * 10.7f)) * wind, 0f, 2.5f * Mathf.Sin(t * 4.1f + side * 2f));
            cape.localScale = Vector3.one;
            cape.localRotation = blown;
            cape.localPosition = neck - blown * neck;
            load.localPosition = Vector3.zero;
            for (int foot = 0; bright && foot < 2; foot++) body.Glow(foot == 0 ? "FootLightsL" : "FootLightsR", 1.5f + 2.5f * Mathf.Max(0f, Mathf.Sin(t * 9f + foot * Mathf.PI)));
        }

        /// <summary>Anywhere, in whatever stance was taken before. Dress them first: this can make them any size.</summary>
        public void Show(Vector3 at, Quaternion turn, Vector3 size)
        {
            Root.SetPositionAndRotation(at, turn);
            Root.localScale = size;
            Pose();
        }

        /// <summary>Of an arm that's hidden the sleeve stays: see Rig.Unarm.</summary>
        bool Gone(Limb limb) => hidden.Contains(limb) && limb != Limb.ArmL && limb != Limb.ArmR;

        /// <summary>Before Dress. Arms go both or not at all.</summary>
        public void Hide(params Limb[] all)
        {
            foreach (var l in all) { hidden.Add(l); limbs[(int)l].gameObject.SetActive(false); }
            foreach (var model in new[] { body, wear })
                foreach (var (part, _, r) in model.All)
                    if (r is SkinnedMeshRenderer && want.TryGetValue(part, out var w) && Gone(w.limb)) r.gameObject.SetActive(false);
        }
        public Transform Of(Limb limb) => limbs[(int)limb];
        /// <summary>Where an arm begins, hidden or not: 0 left, 1 right.</summary>
        public Vector3 Shoulder(int side) => Root.TransformPoint(Stance.At[(int)Limb.ArmL + side]);

        /// <summary>With a shopping cart (see Express Lane): whoever calls puts Root where they are.</summary>
        public void Show(in Errand e, float t)
        {
            Stance.Take(e, t);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, t * (140f + 260f * Mathf.Abs(e.Speed)) % 360f, 0f);
            // A cape flies out behind, round where it's tied: the faster, the further.
            Vector3 neck = new Vector3(0f, 0.29f, -0.06f);
            float fast = Mathf.Clamp01(Mathf.Abs(e.Speed) / 5f);
            Quaternion blown = Quaternion.Euler(4f + 46f * fast + (2f + 4f * fast) * Mathf.Sin(t * (4f + 9f * fast)), 0f, 6f * e.Turn * fast);
            cape.localScale = Vector3.one;
            cape.localRotation = blown;
            cape.localPosition = neck - blown * neck;
            load.localPosition = Vector3.zero;
            for (int foot = 0; bright && foot < 2; foot++) body.Glow(foot == 0 ? "FootLightsL" : "FootLightsR", Mathf.Repeat(e.Step + foot * 0.5f, 1f) < 0.2f && Mathf.Abs(e.Speed) > 0.2f ? 4f : 0.5f);
        }

        /// <summary>Without weight, in Loose Ends: from between their feet, and turned any way, in the world.</summary>
        public void Show(in Floater f, Vector3 at, Quaternion turn)
        {
            Root.SetPositionAndRotation(at, turn);
            Stance.Take(f);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, f.T * 140f % 360f, 0f);
            // A cape hangs nowhere in particular.
            Vector3 neck = new Vector3(0f, 0.29f, -0.06f);
            Quaternion blown = Quaternion.Euler(26f + 9f * Mathf.Sin(f.T * 0.8f) - 14f * f.Trail.y, 0f, 7f * Mathf.Sin(f.T * 0.6f + 1f) + 14f * f.Trail.x);
            cape.localScale = Vector3.one;
            cape.localRotation = blown;
            cape.localPosition = neck - blown * neck;
            load.localPosition = Vector3.zero;
            for (int foot = 0; bright && foot < 2; foot++) body.Glow(foot == 0 ? "FootLightsL" : "FootLightsR", 1.4f + 1.2f * Mathf.Sin(f.T * 2f + foot * 3f));
        }

        /// <summary>Puts all of them on one layer.</summary>
        public void Put(int layer) { foreach (var r in Root.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = layer; }

        /// <summary>Up on the balcony in Updraft: where they stand, which way (degrees), and what they do.</summary>
        public void Show(Vector3 at, float turn, float t, float wind, in Balcony b)
        {
            Root.localPosition = at;
            Root.localRotation = Quaternion.Euler(0f, turn, 0f);
            Stance.Take(t, b);
            Pose();
            blades.localRotation = Quaternion.Euler(0f, t * (200f + 160f * wind) % 360f, 0f);
            Vector3 neck = new Vector3(0f, 0.29f, -0.06f);
            Quaternion blown = Quaternion.Euler(3f + 3f * wind + (1f + wind) * Mathf.Sin(t * 5.7f), 0f, 2.5f * Mathf.Sin(t * 3.7f));
            cape.localScale = Vector3.one;
            cape.localRotation = blown;
            cape.localPosition = neck - blown * neck;
            load.localPosition = Vector3.zero;
            for (int foot = 0; bright && foot < 2; foot++) body.Glow(foot == 0 ? "FootLightsL" : "FootLightsR", 1.6f + 1.2f * Mathf.Sin(t * 2f + foot * 3f));
        }

        /// <summary>The middle of their right hand, and of the space between both.</summary>
        public Vector3 HandR => limbs[(int)Limb.HandR].TransformPoint(new Vector3(0f, -0.05f, 0f));
        public Vector3 Hands => (limbs[(int)Limb.HandL].TransformPoint(new Vector3(0f, -0.05f, 0f)) + HandR) * 0.5f;

        /// <summary>Somebody on the run: feet at `at`, turned like `turn`, in whatever the root hangs from.</summary>
        public void Show(in Moves m, Vector3 at, Quaternion turn)
        {
            Shown = true;
            Root.localPosition = at;
            Root.localRotation = turn;
            Stance.Take(m);
            Pose();
            float t = m.Clock, wind = Mathf.Clamp01((m.Speed + Mathf.Abs(m.Rise)) / 6f);
            blades.localRotation = Quaternion.Euler(0f, t * (140f + 900f * wind) % 360f, 0f);
            // A cape streams out behind, round where it's tied, and up when they fall.
            Vector3 neck = new Vector3(0f, 0.29f, -0.06f);
            Quaternion blown = Quaternion.Euler(Mathf.Min(8f + 9f * m.Speed + 7f * Mathf.Max(0f, -m.Rise), 115f) + 4f * wind * Mathf.Sin(t * 13f), 0f, 3f * wind * Mathf.Sin(t * 9.3f));
            cape.localScale = Vector3.one;
            cape.localRotation = blown;
            cape.localPosition = neck - blown * neck;
            load.localPosition = Vector3.zero;
            for (int foot = 0; bright && foot < 2; foot++) body.Glow(foot == 0 ? "FootLightsL" : "FootLightsR", Mathf.Repeat(m.Rounds + foot * 0.5f, 1f) < 0.25f ? 4f : 0.6f);
        }

        /// <summary>Where a hand is, in the world. side: 0 is the left one.</summary>
        public Vector3 Hand(int side) => limbs[(int)Limb.HandL + side].position;
        public Vector3 Seat => limbs[(int)Limb.Hips].TransformPoint(new Vector3(0f, -0.04f, -0.12f));
        public Transform Chest => limbs[(int)Limb.Chest];

        /// <summary>How far their head reaches ahead of its joint, with whatever is on it. And how far that sticks out above an ordinary head.</summary>
        float front;
        public float Tall { get; private set; }

        void Measure()
        {
            front = 0.167f; // the head's own nose
            Tall = 0f;
            var head = limbs[(int)Limb.Head];
            foreach (var model in new[] { body, wear })
                foreach (var (part, _, r) in model.All)
                {
                    if (!r.gameObject.activeSelf || part == "Blades" || !r.transform.IsChildOf(head)) continue;
                    var box = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                        corner = head.InverseTransformPoint(r.transform.TransformPoint(corner));
                        front = Mathf.Max(front, corner.z);
                        Tall = Mathf.Max(Tall, corner.y - 0.40f);
                    }
                }
        }

        /// <summary>What the head sits on, in the room.</summary>
        public Vector3 Neck => limbs[(int)Limb.Head].position;
        /// <summary>The middle of the head, in the room.</summary>
        public Vector3 Face => limbs[(int)Limb.Head].TransformPoint(new Vector3(0f, 0.19f, 0f));
        /// <summary>The controller they own.</summary>
        public Item Held => Locker.Of(worn, Wear.Pad);

        /// <summary>Where the controller's cable comes out, and which way.</summary>
        public Vector3 CableEnd => limbs[(int)Limb.Pad].TransformPoint(new Vector3(0f, 0f, 0.043f));
        public Vector3 CableWay => limbs[(int)Limb.Pad].TransformDirection(Vector3.forward);

        /// <summary>Five balls that stand for this body in the shaders.</summary>
        public void Balls(Vector4[] into, int from)
        {
            void Ball(int i, Limb l, float up, float size)
            {
                Vector3 p = limbs[(int)l].TransformPoint(new Vector3(0f, up, 0f));
                into[from + i] = new Vector4(p.x, p.y, p.z, size);
            }
            Ball(0, Limb.Head, 0.19f, 0.17f); Ball(1, Limb.Chest, 0.14f, 0.15f); Ball(2, Limb.Hips, 0f, 0.14f);
            Ball(3, Limb.ThighL, -0.2f, 0.08f); Ball(4, Limb.ThighR, -0.2f, 0.08f); Ball(5, Limb.FootL, -0.02f, 0.09f); Ball(6, Limb.FootR, -0.02f, 0.09f);
        }
        public const int BallCount = 7;
    }

    /// <summary>A controller's cable, from the hands over the carpet to the console, with a plug at its end.</summary>
    public sealed class DenCable
    {
        const int Plain = 44, Sides = 6, PerLoop = 6;
        const float Thick = 0.0042f;
        readonly GameObject root;
        readonly Mesh mesh;
        readonly DenModel plug;
        readonly List<Vector3> knots = new List<Vector3>();
        Vector3[] points, normals, line;
        Item made;
        int rings;

        public DenCable(Transform parent, int player)
        {
            root = new GameObject("Cable");
            root.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Cable" };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = root.AddComponent<MeshRenderer>();
            look.sharedMaterial = DenLook.Get("Rubber", false);
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            plug = DenLook.Add("Pad", root.transform);
            foreach (var (part, _, r) in plug.All) r.gameObject.SetActive(part == "Plug");
        }

        public void Destroy() => Object.Destroy(mesh);

        /// <summary>The rug lies on the carpet, and cords on the rug.</summary>
        static float Ground(float x, float z)
        {
            Vector2 rug = Floor.Thing("Rug").At;
            float inside = Mathf.Min(1.30f - Mathf.Abs(x - rug.x), 0.90f - Mathf.Abs(z - rug.y));
            return 0.0145f * Mathf.Clamp01(inside / 0.02f + 1f);
        }

        /// <summary>A mesh that's long enough for this controller's cord, in its colour.</summary>
        void Reel(Item pad)
        {
            made = pad;
            rings = Plain + (pad.Loops > 0 ? (pad.Loops * PerLoop + 1) * 4 : 0);
            points = new Vector3[(rings + 1) * Sides];
            normals = new Vector3[points.Length];
            line = new Vector3[rings + 1];
            var tris = new int[rings * Sides * 6];
            for (int r = 0, k = 0; r < rings; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = r * Sides + s, b = r * Sides + (s + 1) % Sides, c = a + Sides, d = b + Sides;
                    tris[k++] = a; tris[k++] = b; tris[k++] = c; tris[k++] = b; tris[k++] = d; tris[k++] = c;
                }
            Color cord = DenLook.Rgb(pad.Cord);
            cord.a = 0f; // its own colour
            var ink = new Color[points.Length];
            for (int i = 0; i < ink.Length; i++) ink[i] = cord;
            mesh.Clear();
            mesh.vertices = points;
            mesh.triangles = tris;
            mesh.colors = ink;
            mesh.uv = new Vector2[points.Length];
        }

        /// <summary>port, face: where it goes in, and which way that looks. out_: how far the plug has got on its way, 0 to 1. side: which way the slack lies. seat: where the rest of a very long cord goes.</summary>
        public void Show(bool on, Vector3 from, Vector3 way, Vector3 port, Vector3 face, float out_, float side, Item pad, int seat)
        {
            if (root.activeSelf != on) root.SetActive(on);
            if (!on) return;
            if (made != pad) Reel(pad);
            float k = out_ * out_ * (3f - 2f * out_);
            Vector3 hand = from + way * 0.03f + Vector3.down * 0.05f, end = Vector3.Lerp(hand, port, k) + Vector3.up * (0.55f * Mathf.Sin(k * Mathf.PI));
            // Hangs down from the hands, lies on the carpet in an idle curve, and comes up to the plug.
            Vector3 level = new Vector3(way.x, 0f, way.z).normalized, across = new Vector3(level.z, 0f, -level.x) * side;
            Vector3 b = from + way * (0.10f * k + 0.02f) + Vector3.down * 0.02f, mid = Vector3.Lerp(from, end, 0.42f), last = end + face * (0.12f * k);
            Vector3 lie1 = new Vector3(Mathf.Lerp(from.x, end.x, 0.25f), Mathf.Lerp(from.y - 0.05f, 0.006f, k), Mathf.Lerp(from.z, end.z, 0.25f)) + across * (0.16f * k);
            Vector3 lie2 = new Vector3(mid.x, Mathf.Lerp(from.y - 0.05f, 0.006f, k), mid.z) - across * (0.20f * k);
            Vector3 lie3 = new Vector3(Mathf.Lerp(from.x, end.x, 0.75f), Mathf.Lerp(from.y - 0.02f, 0.006f, k * k), Mathf.Lerp(from.z, end.z, 0.75f)) + across * (0.10f * k);
            knots.Clear();
            knots.Add(from - way * 0.1f); knots.Add(from); knots.Add(b);
            if (pad.Loops > 0 && seat >= 0 && seat < Floor.Slack.Length)
            {
                // Round and round on the floor, never quite the same way. It drops there while the plug is on its way.
                Vector2 pile = Floor.Slack[seat];
                for (int i = 0; i <= pad.Loops * PerLoop; i++)
                {
                    float loop = i / (float)PerLoop, turn = side * i * 2f * Mathf.PI / PerLoop + seat, wobble = Mathf.PerlinNoise(loop * 1.7f + seat, 3.1f), wide = (0.13f + 0.09f * wobble) * k;
                    Vector3 drift = new Vector3(Mathf.PerlinNoise(loop * 0.9f, 7.7f + seat) - 0.5f, 0f, Mathf.PerlinNoise(8.3f + seat, loop * 0.9f) - 0.5f) * (0.16f * k);
                    Vector3 lies = new Vector3(pile.x, Ground(pile.x, pile.y) + Thick + 0.0045f * loop * (0.7f + 0.6f * wobble), pile.y) + drift + new Vector3(Mathf.Cos(turn) * wide, 0f, Mathf.Sin(turn) * wide * 0.85f);
                    knots.Add(Vector3.Lerp(b, lies, Mathf.Clamp01(k * 1.3f)));
                }
            }
            else { knots.Add(lie1); knots.Add(lie2); }
            knots.Add(lie3); knots.Add(last); knots.Add(end); knots.Add(end + (end - last));
            int spans = knots.Count - 3;
            for (int i = 0; i <= rings; i++)
            {
                float at = i / (float)rings * spans;
                int n = Mathf.Min((int)at, spans - 1);
                float t = at - n;
                Vector3 p0 = knots[n], p1 = knots[n + 1], p2 = knots[n + 2], p3 = knots[n + 3];
                Vector3 p = 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
                p.y = Mathf.Max(p.y, Ground(p.x, p.z) + Thick);
                line[i] = p;
            }
            for (int i = 0; i <= rings; i++)
            {
                Vector3 along = (line[Mathf.Min(i + 1, rings)] - line[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(u, along);
                for (int s = 0; s < Sides; s++)
                {
                    float turn = s * 2f * Mathf.PI / Sides;
                    Vector3 n = u * Mathf.Cos(turn) + v * Mathf.Sin(turn);
                    normals[i * Sides + s] = n;
                    points[i * Sides + s] = line[i] + n * Thick;
                }
            }
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.bounds = new Bounds(Vector3.up, new Vector3(20f, 6f, 20f));
            Vector3 go = k > 0.98f ? -face : (line[rings] - line[rings - 2]).normalized;
            plug.Root.localPosition = end;
            plug.Root.localRotation = Quaternion.LookRotation(go.sqrMagnitude > 0.01f ? -go : Vector3.back); // its metal end is behind it
        }
    }
}
