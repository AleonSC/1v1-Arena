using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Den.Sim;
using UnityEngine;

/// <summary>Every picture of the film: work/film.json. The same as Tools/KidPoses writes for one pose, and what they carry.</summary>
static class Program
{
    const int Rate = 30;
    static string N(float v) => v.ToString("R", CultureInfo.InvariantCulture);
    static string List(params float[] v) => "[" + string.Join(",", v.Select(N)) + "]";
    static string Spot(Vector3 p, Quaternion q) => List(p.x, p.y, p.z, q.x, q.y, q.z, q.w);

    static void Main()
    {
        var s = new Stance();
        var all = new List<string>();
        for (int i = 0; i <= Mathf.RoundToInt((Stance.Ends + 0.25f) * Rate); i++)
        {
            float t = i / (float)Rate;
            s.Worm(t);
            Stance.Way(t, out var at, out float turn, out _, out _);
            Quaternion round = Q.Euler(0f, turn, 0f);
            Vector3 root = new Vector3(at.x, 0f, at.y);
            string Out(Vector3 p, Quaternion q) => Spot(root + round * p, round * q);
            // In their hand, and flat as it goes in: DenShop.Carry.
            Vector3 hand = s.At[(int)Limb.HandR];
            Quaternion held = s.Turn[(int)Limb.HandR];
            float clock = t - Stance.MailFrom, flat = Q.Ease(0.12f, 0.5f, clock), push = Q.Ease(0.55f, Guest.MailedAt, clock);
            Vector3 ahead = hand + new Vector3(0f, 0f, 0.075f + 0.05f * push);
            ahead.y = Mathf.Lerp(ahead.y, Floor.MailSlot.y, flat);
            Vector3 letter = Vector3.Lerp(hand + held * new Vector3(-0.014f, -0.10f, 0.02f), ahead, flat);
            Quaternion lies = Q.Mix(held * Q.Euler(0f, 90f, 0f), Q.Look(Vector3.up, Vector3.right), flat); // the short side first
            float open = t - Stance.Unboxes, gone = Q.Ease(Guest.UnboxTime - 0.4f, Guest.UnboxTime - 0.05f, open);
            all.Add("{\"limbs\":{" + string.Join(",", Enumerable.Range(0, Frame.Limbs).Select(k => "\"" + (Limb)k + "\":" + Spot(s.At[k], s.Turn[k]))) + "},\"long\":" + List(s.ArmL, s.ArmR) + ",\"slim\":" + N(s.Slim) + ",\"eyes\":" + N(s.Eyes)
                + ",\"mouth\":\"" + s.Mouth + "\",\"pad\":false,\"at\":" + List(at.x, at.y, turn) + ",\"letter\":" + Out(letter, lies) + ",\"box\":" + Out(s.Box, s.BoxTurn) + ",\"boxed\":" + (s.BoxShown ? "true" : "false")
                + ",\"lid\":" + N(s.Lid) + ",\"size\":" + N(Mathf.Max(0.001f, 1f - gone)) + ",\"pop\":" + N(open > 0f ? open - Guest.OpenedAt : -1f) + "}");
        }
        string work = Path.Combine(Folder(), "..", "work");
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, "film.json"), "{\"rate\":" + Rate + ",\"letgo\":" + N(Stance.LetGo) + ",\"caught\":" + N(Stance.Caught) + ",\"opened\":" + N(Stance.Unboxes + Guest.OpenedAt) + ",\"frames\":[\n" + string.Join(",\n", all) + "]}");
        System.Console.WriteLine(all.Count + " pictures");
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
