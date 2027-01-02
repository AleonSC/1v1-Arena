using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>What moves about the house, where Sim/Things.cs has it.</summary>
    sealed class HouseMoves
    {
        static readonly string[] trains = { "Engine", "Coal", "Gifts", "Bears" }, baubles = { "BaubleRed", "BaubleGold", "BaubleBlue" };

        readonly BuzzLook.Mover[] cars = new BuzzLook.Mover[Things.Cars], toast = new BuzzLook.Mover[2], balls = new BuzzLook.Mover[Things.Baubles];
        readonly BuzzLook.Mover pendulum, wheel, fan;
        readonly float clockU, toastU, fanU;
        readonly float[] ballU = new float[Things.Baubles];

        public HouseMoves(Transform root)
        {
            for (int i = 0; i < cars.Length; i++) cars[i] = new BuzzLook.Mover(trains[i], root);
            pendulum = new BuzzLook.Mover("Pendulum", root); wheel = new BuzzLook.Mover("Wheel", root);
            for (int i = 0; i < 2; i++) toast[i] = new BuzzLook.Mover("Toast", root);
            fan = new BuzzLook.Mover("Fan", root);
            for (int i = 0; i < balls.Length; i++) { balls[i] = new BuzzLook.Mover(baubles[i], root); ballU[i] = U(Things.BaubleAt(i, 0f), Area.Tree, 45f); }
            pendulum.At.localPosition = Things.PendulumFrom; wheel.At.localPosition = Things.WheelAt; fan.At.localPosition = Things.Fan;
            clockU = BuzzLook.Along(House.Way.Start((int)Area.Clock) + 12f); toastU = BuzzLook.Along(House.Way.Start((int)Area.Counter) + 3f);
            fanU = U(Things.Fan, Area.Duct, 30f);
        }

        /// <summary>The place in the light of the air that is nearest to something, somewhere in an area.</summary>
        static float U(Vector3 p, Area area, float reach) => BuzzLook.Along(House.Way.Near(p, House.Way.Start((int)area) + reach / 2f, reach / 2f + 2f));

        /// <param name="shades">Round things that keep the light off others: 2 to 9 are for this, but for the paw's, 7.</param>
        public void Move(float t, float dt, BuzzFx fx, Vector4[] shades)
        {
            for (int i = 0; i < cars.Length; i++)
            {
                var at = Things.Car(i, t, out var way);
                cars[i].At.localPosition = at;
                cars[i].At.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, 0.8f * Mathf.Sin(t * 7f + i));
                cars[i].Light(BuzzLook.Railway(8f + t * Things.TrainSpeed - i * Things.TrainApart));
                shades[2 + i] = new Vector4(at.x, 0.45f, at.z, 0.62f);
                if (i == 0) fx.Puff(at + way * 0.42f + Vector3.up * 1.45f, way * Things.TrainSpeed, dt);
            }

            var swing = Quaternion.Euler(0f, 0f, Things.PendulumAngle(t));
            pendulum.At.localRotation = swing;
            pendulum.Light(clockU);
            wheel.At.localRotation = Quaternion.Euler(0f, 0f, Things.WheelAngle(t));
            wheel.Light(clockU);
            var bob = Things.PendulumFrom + swing * Vector3.down * Things.PendulumLong;
            shades[6] = new Vector4(bob.x, bob.y, bob.z, 0.6f);

            float up = Things.Toast(t);
            for (int i = 0; i < 2; i++)
            {
                toast[i].At.localPosition = Things.Toaster + new Vector3(0f, up - Things.ToastSize, (i - 0.5f) * Things.ToastApart);
                toast[i].Light(toastU);
            }
            fan.At.localRotation = Quaternion.Euler(Things.FanAngle(t), 0f, 0f);
            fan.Light(fanU);
            for (int i = 0; i < balls.Length; i++)
            {
                Vector3 hook = Things.Hook(i, out _), at = Things.BaubleAt(i, t);
                balls[i].At.localPosition = at;
                balls[i].At.localRotation = Quaternion.FromToRotation(Vector3.up, hook - at) * Quaternion.Euler(0f, 40f * Mathf.Sin(t * 0.7f + i), 0f);
                balls[i].Light(ballU[i]);
                if (i < 2) shades[8 + i] = new Vector4(at.x, at.y, at.z, Things.BaubleBig);
            }
            if (Things.Drip(t, out var drop)) fx.Glow(drop, 0.09f, new Color(0.5f, 0.24f, 0.09f), 0.9f);
        }
    }
}
