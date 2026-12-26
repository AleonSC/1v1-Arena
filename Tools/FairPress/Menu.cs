// The picture on the menu, in five layers: press.py menu makes them, and Core/GameArt.cs moves them.
using System.IO;
using Fair;
using UnityEngine;

public static class Menu
{
    static Matrix4x4 M(Vector3 at, float yaw, float size = 1f, bool mirror = false, float roll = 0f) => Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, roll), new Vector3(mirror ? -size : size, size, size));

    /// <summary>One of the two, with the gun on whoever is at that spot.</summary>
    static void Shooter(FairStage s, bool blue, Vector3 at, float yaw, Vector3 mark)
    {
        const float size = 1.14f;
        var pose = Pose.Stand(blue ? 0.8f : 0f);
        var set = M(at, yaw, size, blue);
        var hips = set * Matrix4x4.TRS(new Vector3(0f, pose.Hip, 0f), Quaternion.Euler(pose.Lean, 0f, -pose.Side), Vector3.one);
        var shoulder = new Vector3(0.16f, 0.42f, 0f);
        var to = (hips.inverse.MultiplyPoint3x4(mark) - shoulder).normalized;
        pose.ElbowR = shoulder + to * 0.24f + new Vector3(0.10f, -0.13f, 0f); pose.HandR = shoulder + to * 0.46f + new Vector3(0.04f, 0f, 0f); pose.FingersR = to;
        pose.Head = new Vector3(4f, -8f, 5f);
        var rig = new Vector4[Pose.Rig];
        pose.Fill(rig, true, 1f);
        s.Toon(blue ? "Blue" : "Red", set, rig, (blue ? Face.Grin : Face.Grit) | Face.Armed | Face.Hat);
        if (!blue) s.Draw("Propeller", set * Matrix4x4.TRS(new Vector3(0f, pose.Hip, 0f), Quaternion.Euler(pose.Lean, 0f, -pose.Side), Vector3.one) * Matrix4x4.TRS(new Vector3(0f, 0.79f, 0f), Quaternion.Euler(pose.Head.x, pose.Head.y, -pose.Head.z), Vector3.one) * M(new Vector3(0f, 0.40f, 0.01f), 70f));
    }

    public static void Write(string folder, FairStage s)
    {
        Vector3 eye = new Vector3(0f, 1.18f, 3.3f), balloon = new Vector3(0f, 0.95f, 1.6f);
        for (int k = 0; k < 5; k++)
        {
            s.Out = new StreamWriter(Path.Combine(folder, "menu" + k + ".txt"));
            s.Out.WriteLine($"{eye.x} {eye.y} {eye.z} -1 0 0 0 1 0 0 0 -1 40 0 0 0 0");
            s.Out.WriteLine("menu");
            switch (k)
            {
                case 0:
                    s.Sky();
                    s.Draw("Far", M(new Vector3(0f, 0f, -1f), 180f));
                    s.Draw("GroundA", M(new Vector3(0f, 0f, 40f), 180f));
                    var rig = new Vector4[Pose.Rig];
                    for (int i = 0; i < 9; i++)
                    {
                        // Away, all of them
                        float side = i % 2 == 0 ? 1f : -1f;
                        Pose.Scared(Pose.Run(i * 0.37f, 1f), i).Fill(rig, false, 1f);
                        s.Toon("Folk" + i % 5, M(new Vector3(side * (1.2f + 0.55f * (i / 2)) + (i == 8 ? -1.2f : 0f), 0f, -4.5f - i % 3 * 1.3f), side * 62f), rig, Face.Scream | Face.Hands | Face.Hat, 0.4f + 0.12f * (i % 4), 0, 0f, i);
                    }
                    break;
                case 1:
                    Shooter(s, false, new Vector3(0.68f, 0f, 0.1f), -17f, balloon + new Vector3(0.05f, 0.1f, 0f));
                    Shooter(s, true, new Vector3(-0.68f, 0f, 0.1f), 17f, balloon + new Vector3(-0.05f, 0.1f, 0f));
                    break;
                case 2: s.Draw("Balloon1", M(balloon, 180f, 1.2f), 0.86f); break;
                case 3: s.Draw("WordPop", M(balloon + new Vector3(0f, 0.05f, 0f), 180f, 1.05f, false, 6f)); break;
                default: s.Draw("Soul", M(balloon, 180f, 1.25f)); break;
            }
            s.Out.Dispose();
        }
    }
}
