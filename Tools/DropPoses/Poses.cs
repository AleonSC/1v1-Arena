using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Writes down where every limb is in some poses: Art/GoldenParachute/work/poses.json with the middle of the body at the origin and going along
/// +z, Art/DropQuiz/work/poses.json standing at the origin. Art/GoldenParachute/kids.py puts them into a picture.
/// </summary>
static class Poses
{
    static string List(params float[] v) => "[" + string.Join(",", v.Select(f => f.ToString("R", CultureInfo.InvariantCulture))) + "]";
    static string Spot(Vector3 p, Quaternion q) => List(p.x, p.y, p.z, q.x, q.y, q.z, q.w);

    static string One(Stance s, Vector3 at, Quaternion turn) =>
        "{\"limbs\":[" + string.Join(",", Enumerable.Range(0, Frame.Limbs).Select(i => Spot(at + turn * s.At[i], turn * s.Turn[i]))) + "],\"eyes\":" + s.Eyes.ToString(CultureInfo.InvariantCulture) + ",\"mouth\":\"" + s.Mouth + "\",\"angry\":" + (s.Angry ? "true" : "false") + "}";

    static string Fall(Faller f)
    {
        var s = new Stance();
        s.Take(f);
        var turn = f.Turn();
        return One(s, f.Now == Faller.Way.Stand ? Vector3.zero : Faller.Root(turn), turn);
    }

    static string Quiz(Quizzer q)
    {
        var s = new Stance();
        q.Button = new Vector3(0f, 0.64f, 0.34f);
        s.Take(q);
        return One(s, Vector3.zero, Quaternion.identity);
    }

    static void Write(string game, Dictionary<string, string> all, [CallerFilePath] string here = "")
    {
        string folder = Path.Combine(Path.GetDirectoryName(here), "..", "..", "Art", game, "work");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "poses.json"), "{\n" + string.Join(",\n", all.Select(p => "\"" + p.Key + "\":" + p.Value)) + "\n}\n");
        Console.WriteLine(game + ": " + string.Join(" ", all.Keys));
    }

    static void Main()
    {
        var down = new Vector3(0f, -8f, 6f);
        Write("GoldenParachute", new Dictionary<string, string>
        {
            ["spread"] = Fall(new Faller { T = 0.7f, Eyes = down, Mouth = Mouth.Oh }),
            ["steer"] = Fall(new Faller { T = 1.2f, Eyes = down, Lean = new Vector2(1f, 0.4f), Mouth = Mouth.Grit, Angry = true }),
            ["dive"] = Fall(new Faller { T = 0.9f, Dive = 1f, Eyes = down, Mouth = Mouth.Grit, Angry = true }),
            ["lunge"] = Fall(new Faller { T = 0.9f, Now = Faller.Way.Lunge, Since = 0.2f, Whole = 0.5f, Eyes = new Vector3(0f, 0f, 5f), Mouth = Mouth.Grin, Angry = true }),
            ["reach"] = Fall(new Faller { T = 0.9f, Reach = 1f, Eyes = new Vector3(0f, -1f, 5f), Mouth = Mouth.Grin }),
            ["roll"] = Fall(new Faller { T = 0.9f, Now = Faller.Way.Roll, Since = 0.12f, Whole = 0.55f, Lean = new Vector2(1f, 0f), Eyes = down, Mouth = Mouth.Grit }),
            ["tumble"] = Fall(new Faller { T = 0.9f, Now = Faller.Way.Tumble, Since = 0.2f, Whole = 1.1f, Eyes = down, Mouth = Mouth.Oh }),
            ["tug"] = Fall(new Faller { T = 0.9f, Now = Faller.Way.Tug, Eyes = new Vector3(0f, 0.2f, 1f), Mouth = Mouth.Grit, Angry = true }),
            ["tug2"] = Fall(new Faller { T = 1.3f, Now = Faller.Way.Tug, Pull = 1f, Eyes = new Vector3(0f, 0.2f, 1f), Mouth = Mouth.Grit, Angry = true }),
            ["hang"] = Fall(new Faller { T = 0.9f, Now = Faller.Way.Hang, Since = 0.5f, Eyes = down, Mouth = Mouth.Grin }),
            ["wave"] = Fall(new Faller { T = 0.95f, Now = Faller.Way.Hang, Since = 3f, Eyes = down, Mouth = Mouth.Grin }),
            ["stuck"] = Fall(new Faller { T = 0.95f, Now = Faller.Way.Stuck, Mouth = Mouth.Oh }),
            ["stand"] = Fall(new Faller { T = 0.95f, Now = Faller.Way.Stand, Eyes = down, Mouth = Mouth.Grin }),
        });
        var out_ = new Vector3(0f, 1f, 5f);
        Write("DropQuiz", new Dictionary<string, string>
        {
            ["stand"] = Quiz(new Quizzer { T = 0.7f, Eyes = out_ }),
            ["ready"] = Quiz(new Quizzer { T = 0.7f, Hover = 1f, Eyes = out_, Mouth = Mouth.Grit, Angry = true }),
            ["press"] = Quiz(new Quizzer { T = 0.7f, Press = 1f, Eyes = out_, Mouth = Mouth.Grin }),
            ["think"] = Quiz(new Quizzer { T = 0.7f, Think = 1f, Eyes = new Vector3(1f, 3f, 4f), Mouth = Mouth.Smile }),
            ["point"] = Quiz(new Quizzer { T = 0.7f, Point = 1f, Side = 1f, Eyes = new Vector3(4f, 1f, 0.6f), Mouth = Mouth.Grin, Angry = true }),
            ["point2"] = Quiz(new Quizzer { T = 0.7f, Point = 1f, Side = -1f, Eyes = new Vector3(-4f, 1f, 0.6f), Mouth = Mouth.Grin, Angry = true }),
            ["cheer"] = Quiz(new Quizzer { T = 0.2f, Cheer = 1f, Eyes = out_, Mouth = Mouth.Grin }),
            ["sulk"] = Quiz(new Quizzer { T = 0.7f, Sulk = 1f, Eyes = new Vector3(0f, 0.3f, 2f), Mouth = Mouth.Oh }),
            ["panic"] = Quiz(new Quizzer { T = 0.7f, Panic = 1f, Eyes = new Vector3(0f, -1f, 1f), Mouth = Mouth.Oh }),
        });
    }
}
