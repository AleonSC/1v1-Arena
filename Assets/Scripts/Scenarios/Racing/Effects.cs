using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>Sparks and tyre smoke for every car, and speed streaks for each player's view.</summary>
    public sealed class Effects
    {
        readonly ParticleSystem sparks, smoke;
        readonly ParticleSystem[] streaks = new ParticleSystem[Race.Players];
        readonly float[] streakDebt = new float[Race.Players], smokeDebt = new float[Race.CarCount], sparkDebt = new float[Race.CarCount];

        public Effects(Look look, Transform parent, ChaseCamera[] cameras)
        {
            sparks = Create("Sparks", parent, look.Glow(new Color(4f, 1.9f, 0.6f, 1f)), ParticleSystemSimulationSpace.World, 600, 1.2f);
            smoke = Create("Smoke", parent, look.Glow(new Color(0.55f, 0.5f, 0.6f, 1f), look.Dot), ParticleSystemSimulationSpace.World, 1200, 0f);
            var growth = smoke.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.3f, 1, 1f));
            Material streak = look.Glow(new Color(0.7f, 0.85f, 1f, 1f));
            for (int i = 0; i < streaks.Length; i++)
            {
                streaks[i] = Create("Streaks", cameras[i].Camera.transform, streak, ParticleSystemSimulationSpace.Local, 200, 0f);
                streaks[i].gameObject.layer = Make.PrivateLayer(i);
                var r = streaks[i].GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.035f;
                r.lengthScale = 1f;
            }
        }

        static ParticleSystem Create(string name, Transform parent, Material material, ParticleSystemSimulationSpace space, int max, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = space;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (gravity > 0)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.02f;
                r.lengthScale = 1f;
            }
            return ps;
        }

        public void Clear()
        {
            sparks.Clear();
            smoke.Clear();
            foreach (var s in streaks) s.Clear();
        }

        /// <summary>A burst where the car touches the wall on the given side (-1 or 1).</summary>
        public void Sparks(CarView view, float side, int count)
        {
            for (int i = 0; i < count; i++)
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = view.Root.TransformPoint(new Vector3(side * 1.05f, Random.Range(0.2f, 0.7f), Random.Range(-1.8f, 2f))),
                    velocity = view.Velocity * Random.Range(0.55f, 0.95f)
                        + view.Root.TransformDirection(new Vector3(-side * Random.Range(0.5f, 6f), Random.Range(0.5f, 7f), 0)),
                    startLifetime = Random.Range(0.2f, 0.55f),
                    startSize = Random.Range(0.02f, 0.05f),
                    startColor = Color.white,
                }, 1);
        }

        /// <summary>Tyres smoke as they slide, each axle by how far it has let go, and scraping a wall throws sparks.</summary>
        public void Update(CarView view, in CarState car, int index, float dt)
        {
            if (car.scraping && car.Speed > 15f)
            {
                sparkDebt[index] += dt * 90f;
                int n = (int)sparkDebt[index];
                sparkDebt[index] -= n;
                Sparks(view, Mathf.Sign(car.pose.x), n);
            }

            if (car.airborne) return;
            float heat = Mathf.Clamp01(car.Speed / 30f), rear = Mathf.Max(car.rearSlide, car.drifting ? 0.4f : 0f);
            float front = car.frontSlide > 0.25f ? car.frontSlide : 0f;
            if (rear < 0.25f) rear = 0;
            if (rear + front <= 0) return;
            smokeDebt[index] += dt * heat * (130f * rear + 60f * front);
            for (; smokeDebt[index] >= 1; smokeDebt[index]--)
                smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = view.Root.TransformPoint(new Vector3(Random.value < 0.5f ? -0.9f : 0.9f, 0.15f, Random.value * (rear + front) < rear ? -1.5f : 1.5f)),
                    velocity = view.Velocity * 0.35f + Vector3.up * Random.Range(0.3f, 1.8f),
                    startLifetime = Random.Range(0.35f, 0.8f),
                    startSize = Random.Range(1.2f, 2.4f),
                    startColor = new Color(1, 1, 1, 0.10f),
                }, 1);
        }

        /// <summary>Air rushing past one player's camera.</summary>
        public void Streak(int player, float along, float dt)
        {
            float rush = Mathf.Clamp01((along - 72f) / 50f);
            if (rush <= 0) return;
            ref float debt = ref streakDebt[player];
            debt += dt * rush * 85f;
            for (; debt >= 1; debt--)
            {
                float angle = Random.Range(0, Mathf.PI * 2), radius = Random.Range(3.5f, 8f);
                streaks[player].Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.7f, 42f),
                    velocity = new Vector3(0, 0, -along * 1.25f),
                    startLifetime = 0.36f,
                    startSize = Random.Range(0.012f, 0.03f),
                    startColor = new Color(1, 1, 1, 0.45f * rush),
                }, 1);
            }
        }
    }
}
