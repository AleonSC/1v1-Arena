using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>The giant Easter egg behind the bathroom's door (Art/Den/egg.py), and that door, which it pulls shut after it. When it shows itself, and to whom: see Peeker.cs.</summary>
    public sealed class DenEgg
    {
        readonly Peeker peeker = new Peeker();
        readonly Transform root, door;

        /// <summary>Where the door hangs: hall.py, Bathroom.</summary>
        static readonly Vector3 Hinge = new Vector3(Floor.BathLeft + 0.024f, 0f, Floor.BathWayFar - 0.012f);

        /// <summary>The door fell shut in this very frame.</summary>
        public bool Slammed => peeker.Slammed;

        public DenEgg(Transform house, DenModel room)
        {
            door = room.Joint("NearDoor", Hinge);
            root = DenLook.Add("Egg", house).Root;
            root.gameObject.SetActive(false);
        }

        /// <summary>One frame, once the camera is where it's going to be. eye: that one.</summary>
        public void Step(Transform eye, float dt)
        {
            peeker.Step(eye.position, eye.forward, dt);
            // It's made the way it is when it's ajar. Shut, it sits in its frame, or you'd see past it where it hangs.
            float shut = peeker.Shut * peeker.Shut;
            door.localPosition = Hinge + Vector3.left * (0.045f * shut);
            door.localRotation = Quaternion.Euler(0f, Floor.BathTurn * shut, 0f);
            if (root.gameObject.activeSelf != peeker.Here) root.gameObject.SetActive(peeker.Here);
            if (!peeker.Here) return;
            float way = peeker.Way;
            root.localPosition = Peeker.At(way);
            root.localRotation = Quaternion.Euler(-Peeker.Lean(way), 0f, 0f);
        }
    }
}
