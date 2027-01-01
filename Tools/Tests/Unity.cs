// The few things the simulations use from Unity, so that their tests run without it. Only for Tools/Tests: the game has the real ones.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using NUnit.Framework;

[assembly: Parallelizable(ParallelScope.Fixtures)] // the games know nothing of each other

/// <summary>Unity runs them from the project's folder too.</summary>
[SetUpFixture]
public class ProjectFolder
{
    [OneTimeSetUp]
    public void GoThere() => Directory.SetCurrentDirectory(Path.GetDirectoryName(UnityEngine.Application.dataPath));
}

namespace UnityEngine
{
    /// <summary>Only here so that a test whose [Range] could be either Unity's or NUnit's fails to compile here too, not just in Unity.</summary>
    public class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }

    public static partial class Application
    {
        public static string dataPath => Path.GetFullPath(Path.Combine(Here(), "..", "..", "Assets"));
        public static string persistentDataPath = Path.Combine(Path.GetTempPath(), "UnityData");
        public static bool isEditor => true;
        static string Here([CallerFilePath] string file = "") => Path.GetDirectoryName(file);
    }

    public static partial class Debug
    {
        public static void Log(object what) => TestContext.Progress.WriteLine(what);
        public static void LogError(object what) => Log(what);
        public static void LogWarning(object what) => Log(what);
    }

    /// <summary>In memory: every project's name would have its own.</summary>
    public static class PlayerPrefs
    {
        public static Dictionary<string, object> All = new Dictionary<string, object>();
        public static bool HasKey(string key) => All.ContainsKey(key);
        static T Get<T>(string key, T or) => All.TryGetValue(key, out var v) && v is T t ? t : or;
        public static string GetString(string key, string or = "") => Get(key, or);
        public static int GetInt(string key, int or = 0) => Get(key, or);
        public static float GetFloat(string key, float or = 0f) => Get(key, or);
        public static void SetString(string key, string v) => All[key] = v;
        public static void SetInt(string key, int v) => All[key] = v;
        public static void SetFloat(string key, float v) => All[key] = v;
        public static void Save() { }
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI * 2f / 360f, Rad2Deg = 1f / Deg2Rad;

        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        public static float Tan(float v) => (float)Math.Tan(v);
        public static float Asin(float v) => (float)Math.Asin(v);
        public static float Acos(float v) => (float)Math.Acos(v);
        public static float Atan(float v) => (float)Math.Atan(v);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static float Pow(float v, float to) => (float)Math.Pow(v, to);
        public static float Exp(float v) => (float)Math.Exp(v);
        public static float Log(float v) => (float)Math.Log(v);
        public static float Log(float v, float by) => (float)Math.Log(v, by);
        public static float Floor(float v) => (float)Math.Floor(v);
        public static float Ceil(float v) => (float)Math.Ceiling(v);
        public static float Round(float v) => (float)Math.Round(v);
        public static int FloorToInt(float v) => (int)Math.Floor(v);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static ushort FloatToHalf(float v) => BitConverter.HalfToUInt16Bits((Half)v);
        public static int RoundToInt(float v) => (int)Math.Round(v);
        public static float Sign(float v) => v >= 0f ? 1f : -1f;

        public static float Abs(float v) => Math.Abs(v);
        public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(params float[] all) { float least = all.Length > 0 ? all[0] : 0f; foreach (float v in all) least = Min(least, v); return least; }
        public static float Max(params float[] all) { float most = all.Length > 0 ? all[0] : 0f; foreach (float v in all) most = Max(most, v); return most; }
        public static int Min(params int[] all) { int least = all.Length > 0 ? all[0] : 0; foreach (int v in all) least = Min(least, v); return least; }
        public static int Max(params int[] all) { int most = all.Length > 0 ? all[0] : 0; foreach (int v in all) most = Max(most, v); return most; }
        public static float Clamp(float v, float low, float high) => v < low ? low : v > high ? high : v;
        public static int Clamp(int v, int low, int high) => v < low ? low : v > high ? high : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);

        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a != b ? Clamp01((v - a) / (b - a)) : 0f;
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return b * t + a * (1f - t); }
        public static float MoveTowards(float from, float to, float step) => Abs(to - from) <= step ? to : from + Sign(to - from) * step;
        public static float Repeat(float v, float length) => Clamp(v - Floor(v / length) * length, 0f, length);
        public static float PingPong(float v, float length) => length - Abs(Repeat(v, length * 2f) - length);
        public static float DeltaAngle(float from, float to) { float d = Repeat(to - from, 360f); return d > 180f ? d - 360f : d; }
        /// <summary>Not Unity's own numbers, but as smooth, and in the same range.</summary>
        public static float PerlinNoise(float x, float y)
        {
            float Corner(float cx, float cy, float dx, float dy) { double a = Math.Sin(cx * 127.1 + cy * 311.7) * 43758.5453; a = (a - Math.Floor(a)) * Math.PI * 2; return (float)(Math.Cos(a) * dx + Math.Sin(a) * dy); }
            float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
            float fx = Floor(x), fy = Floor(y), u = x - fx, v = y - fy, a = Fade(u), b = Fade(v);
            float low = Lerp(Corner(fx, fy, u, v), Corner(fx + 1f, fy, u - 1f, v), a), high = Lerp(Corner(fx, fy + 1f, u, v - 1f), Corner(fx + 1f, fy + 1f, u - 1f, v - 1f), a);
            return Clamp01(0.5f + 0.7f * Lerp(low, high, b));
        }
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        public static float MoveTowardsAngle(float from, float to, float step)
        {
            float d = DeltaAngle(from, to);
            return -step < d && d < step ? to : MoveTowards(from, from + d, step);
        }
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(0.000001f * Max(Abs(a), Abs(b)), float.Epsilon * 8f);
    }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }

        public float this[int i]
        {
            get => i == 0 ? x : i == 1 ? y : throw new IndexOutOfRangeException();
            set { if (i == 0) x = value; else if (i == 1) y = value; else throw new IndexOutOfRangeException(); }
        }
        public static Vector2 zero => new Vector2(0f, 0f);
        public static Vector2 one => new Vector2(1f, 1f);
        public static Vector2 up => new Vector2(0f, 1f);
        public static Vector2 down => new Vector2(0f, -1f);
        public static Vector2 left => new Vector2(-1f, 0f);
        public static Vector2 right => new Vector2(1f, 0f);

        public float sqrMagnitude => x * x + y * y;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { float m = magnitude; return m > 0.00001f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public void Set(float x, float y) { this.x = x; this.y = y; }

        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static Vector2 operator *(Vector2 a, float by) => new Vector2(a.x * by, a.y * by);
        public static Vector2 operator *(float by, Vector2 a) => a * by;
        public static Vector2 operator /(Vector2 a, float by) => new Vector2(a.x / by, a.y / by);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);

        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static float Angle(Vector2 a, Vector2 b) => Vector3.Angle(a, b);
        public static float SignedAngle(Vector2 a, Vector2 b) => Angle(a, b) * Mathf.Sign(a.x * b.y - a.y * b.x);
        public static Vector2 Perpendicular(Vector2 a) => new Vector2(-a.y, a.x);
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => a + (b - a) * t;
        public static Vector2 MoveTowards(Vector2 from, Vector2 to, float step) => Vector3.MoveTowards(from, to, step);
        public static Vector2 ClampMagnitude(Vector2 a, float most) => Vector3.ClampMagnitude(a, most);

        public bool Equals(Vector2 o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Vector2 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y);
        public override string ToString() => $"({x:F2}, {y:F2})";
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) : this(x, y, 0f) { }

        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);

        public float this[int i]
        {
            get => i == 0 ? x : i == 1 ? y : i == 2 ? z : throw new IndexOutOfRangeException();
            set { if (i == 0) x = value; else if (i == 1) y = value; else if (i == 2) z = value; else throw new IndexOutOfRangeException(); }
        }
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 0.00001f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public void Set(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }

        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float by) => new Vector3(a.x * by, a.y * by, a.z * by);
        public static Vector3 operator *(float by, Vector3 a) => a * by;
        public static Vector3 operator /(Vector3 a, float by) => new Vector3(a.x / by, a.y / by, a.z / by);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);

        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
        public static Vector3 Normalize(Vector3 a) => a.normalized;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b)
        {
            float lengths = Mathf.Sqrt(a.sqrMagnitude * b.sqrMagnitude);
            return lengths < 1e-15f ? 0f : Mathf.Acos(Mathf.Clamp(Dot(a, b) / lengths, -1f, 1f)) * Mathf.Rad2Deg;
        }
        public static float SignedAngle(Vector3 a, Vector3 b, Vector3 round) => Angle(a, b) * Mathf.Sign(Dot(round, Cross(a, b)));
        public static Vector3 Reflect(Vector3 a, Vector3 off) => a - 2f * Dot(a, off) * off;
        public static Vector3 Project(Vector3 a, Vector3 on) { float l = Dot(on, on); return l < float.Epsilon ? zero : on * (Dot(a, on) / l); }
        public static Vector3 ProjectOnPlane(Vector3 a, Vector3 off) => a - Project(a, off);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        /// <summary>Round the corner from one to the other, instead of straight across.</summary>
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t)
        {
            t = Mathf.Clamp01(t);
            float apart = Angle(a, b) * Mathf.Deg2Rad;
            return apart < 0.0001f || a.magnitude < 0.00001f || b.magnitude < 0.00001f ? Lerp(a, b, t)
                : RotateTowards(a.normalized, b.normalized, apart * t, 0f) * Mathf.Lerp(a.magnitude, b.magnitude, t);
        }
        public static Vector3 MoveTowards(Vector3 from, Vector3 to, float step)
        {
            var way = to - from;
            float far = way.magnitude;
            return far == 0f || step >= 0f && far <= step ? to : from + way / far * step;
        }
        public static Vector3 ClampMagnitude(Vector3 a, float most) => a.sqrMagnitude > most * most ? a / a.magnitude * most : a;
        public static Vector3 RotateTowards(Vector3 from, Vector3 to, float turn, float grow)
        {
            float a = from.magnitude, b = to.magnitude;
            if (a < 0.00001f || b < 0.00001f) return MoveTowards(from, to, grow);
            Vector3 one = from / a, two = to / b;
            float apart = Mathf.Acos(Mathf.Clamp(Dot(one, two), -1f, 1f)), length = Mathf.MoveTowards(a, b, grow);
            if (apart <= turn) return two * length;
            var round = Cross(one, two);
            if (round.sqrMagnitude < 1e-10f) round = Cross(one, Mathf.Abs(one.x) < 0.9f ? right : up); // straight behind: any way round will do
            return Quaternion.AngleAxis(turn * Mathf.Rad2Deg, round) * one * length;
        }

        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => $"({x:F2}, {y:F2}, {z:F2})";
    }

    public struct Vector4
    {
        public static Vector4 zero => new Vector4(0f, 0f, 0f, 0f);
        public static Vector4 one => new Vector4(1f, 1f, 1f, 1f);
        public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static Vector4 operator *(Vector4 a, float by) => new Vector4(a.x * by, a.y * by, a.z * by, a.w * by);
        public static Vector4 operator /(Vector4 a, float by) => a * (1f / by);
        public static Vector4 Lerp(Vector4 a, Vector4 b, float t) => a * (1f - Mathf.Clamp01(t)) + b * Mathf.Clamp01(t);
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public Vector4(float x, float y) : this(x, y, 0f, 0f) { }
        public Vector4(float x, float y, float z) : this(x, y, z, 0f) { }
        public float this[int i]
        {
            get => i == 0 ? x : i == 1 ? y : i == 2 ? z : i == 3 ? w : throw new IndexOutOfRangeException();
            set { if (i == 0) x = value; else if (i == 1) y = value; else if (i == 2) z = value; else if (i == 3) w = value; else throw new IndexOutOfRangeException(); }
        }
        public static bool operator ==(Vector4 a, Vector4 b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
        public static bool operator !=(Vector4 a, Vector4 b) => !(a == b);
        public override bool Equals(object o) => o is Vector4 v && this == v;
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
        public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0f);
    }

    public struct Vector2Int
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
        public override bool Equals(object o) => o is Vector2Int v && this == v;
        public override int GetHashCode() => x * 397 ^ y;
    }

    public struct Vector3Int
    {
        public int x, y, z;
        public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3Int right => new Vector3Int(1, 0, 0);
        public static Vector3Int left => new Vector3Int(-1, 0, 0);
        public static Vector3Int up => new Vector3Int(0, 1, 0);
        public static Vector3Int down => new Vector3Int(0, -1, 0);
        public static Vector3Int operator +(Vector3Int a, Vector3Int b) => new Vector3Int(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3Int operator -(Vector3Int a) => new Vector3Int(-a.x, -a.y, -a.z);
        public static implicit operator Vector3(Vector3Int v) => new Vector3(v.x, v.y, v.z);
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Rect(Vector2 at, Vector2 size) : this(at.x, at.y, size.x, size.y) { }
        public float xMin => x;
        public float yMin => y;
        public float xMax => x + width;
        public float yMax => y + height;
        public Vector2 center => new Vector2(x + width / 2f, y + height / 2f);
        public static Rect MinMaxRect(float x0, float y0, float x1, float y1) => new Rect(x0, y0, x1 - x0, y1 - y0);
        public static bool operator ==(Rect a, Rect b) => a.x == b.x && a.y == b.y && a.width == b.width && a.height == b.height;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
        public override bool Equals(object o) => o is Rect r && this == r;
        public override int GetHashCode() => HashCode.Combine(x, y, width, height);
        public bool Contains(Vector2 at) => at.x >= xMin && at.x < xMax && at.y >= yMin && at.y < yMax;
        public bool Overlaps(Rect r) => r.xMax > xMin && r.xMin < xMax && r.yMax > yMin && r.yMin < yMax;
    }

    public struct Quaternion
    {
        public static bool operator ==(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w > 0.999999f;
        public static bool operator !=(Quaternion a, Quaternion b) => !(a == b);
        public override bool Equals(object o) => o is Quaternion q && this == q;
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }

        public float this[int i] => i == 0 ? x : i == 1 ? y : i == 2 ? z : i == 3 ? w : throw new IndexOutOfRangeException();

        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);
        public static Quaternion AngleAxis(float degrees, Vector3 round)
        {
            round = round.normalized;
            if (round == Vector3.zero) return identity;
            float half = degrees * Mathf.Deg2Rad / 2f, s = Mathf.Sin(half);
            return new Quaternion(round.x * s, round.y * s, round.z * s, Mathf.Cos(half));
        }
        /// <summary>Round z first, then x, then y.</summary>
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 v) => Euler(v.x, v.y, v.z);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public Quaternion normalized { get { float n = Mathf.Sqrt(x * x + y * y + z * z + w * w); return n < 1e-6f ? identity : new Quaternion(x / n, y / n, z / n, w / n); } }
        /// <summary>The other way round, each from 0 to 360.</summary>
        public Vector3 eulerAngles
        {
            get
            {
                Vector3 ahead = this * Vector3.forward, right = this * Vector3.right, up = this * Vector3.up;
                float x = -Mathf.Asin(Mathf.Clamp(ahead.y, -1f, 1f)), y = Mathf.Atan2(ahead.x, ahead.z), z = Mathf.Atan2(right.y, up.y);
                return new Vector3(Mathf.Repeat(x * Mathf.Rad2Deg, 360f), Mathf.Repeat(y * Mathf.Rad2Deg, 360f), Mathf.Repeat(z * Mathf.Rad2Deg, 360f));
            }
        }
        public static Quaternion LookRotation(Vector3 ahead) => LookRotation(ahead, Vector3.up);
        /// <summary>Up may not point the same way as ahead.</summary>
        public static Quaternion LookRotation(Vector3 ahead, Vector3 up)
        {
            ahead = ahead.normalized;
            var flat = Euler(-Mathf.Asin(Mathf.Clamp(ahead.y, -1f, 1f)) * Mathf.Rad2Deg, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg, 0f);
            var over = Inverse(flat) * up; // how far it still has to roll
            return flat * AngleAxis(Mathf.Atan2(-over.x, over.y) * Mathf.Rad2Deg, Vector3.forward);
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, from = 1f - t, to = t;
            if (Mathf.Abs(dot) < 0.9995f)
            {
                float angle = Mathf.Acos(Mathf.Abs(dot)), s = Mathf.Sin(angle);
                from = Mathf.Sin(from * angle) / s; to = Mathf.Sin(to * angle) / s;
            }
            if (dot < 0f) to = -to; // the short way round
            var q = new Quaternion(a.x * from + b.x * to, a.y * from + b.y * to, a.z * from + b.z * to, a.w * from + b.w * to);
            float n = 1f / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x * n, q.y * n, q.z * n, q.w * n);
        }

        public static float Angle(Quaternion a, Quaternion b) => 2f * Mathf.Acos(Mathf.Min(1f, Mathf.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * Mathf.Rad2Deg;
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float step) { float d = Angle(a, b); return d < 0.0001f ? b : Slerp(a, b, step / d); }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            var round = Vector3.Cross(a, b);
            return AngleAxis(Vector3.Angle(a, b), round.sqrMagnitude > 1e-10f ? round : Vector3.Cross(a, Mathf.Abs(a.x) < 0.9f ? Vector3.right : Vector3.up));
        }

        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            var t = 2f * Vector3.Cross(u, v);
            return v + q.w * t + Vector3.Cross(u, t);
        }
    }

    /// <summary>Turns, stretches and moves. Everything in here takes the bottom row for 0 0 0 1: a projection can only be written down and read.</summary>
    public struct Matrix4x4
    {
        /// <summary>What it makes of the three axes, and of the origin.</summary>
        public Vector3 X, Y, Z, At;

        public float m00 { get => X.x; set => X.x = value; }
        public float m10 { get => X.y; set => X.y = value; }
        public float m20 { get => X.z; set => X.z = value; }
        public float m01 { get => Y.x; set => Y.x = value; }
        public float m11 { get => Y.y; set => Y.y = value; }
        public float m21 { get => Y.z; set => Y.z = value; }
        public float m02 { get => Z.x; set => Z.x = value; }
        public float m12 { get => Z.y; set => Z.y = value; }
        public float m22 { get => Z.z; set => Z.z = value; }
        public float m03 { get => At.x; set => At.x = value; }
        public float m13 { get => At.y; set => At.y = value; }
        public float m23 { get => At.z; set => At.z = value; }
        public float m30, m31, m32, m33;

        public static Matrix4x4 zero => default;

        public static Matrix4x4 identity => new Matrix4x4 { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward, m33 = 1f };
        public static Matrix4x4 TRS(Vector3 at, Quaternion turn, Vector3 size) => new Matrix4x4 { X = turn * Vector3.right * size.x, Y = turn * Vector3.up * size.y, Z = turn * Vector3.forward * size.z, At = at, m33 = 1f };

        public float this[int row, int column]
        {
            get { var r = GetRow(row); return column == 0 ? r.x : column == 1 ? r.y : column == 2 ? r.z : r.w; }
            set { var r = GetRow(row); if (column == 0) r.x = value; else if (column == 1) r.y = value; else if (column == 2) r.z = value; else r.w = value; SetRow(row, r); }
        }
        public Vector4 GetRow(int i) => i == 0 ? new Vector4(X.x, Y.x, Z.x, At.x) : i == 1 ? new Vector4(X.y, Y.y, Z.y, At.y) : i == 2 ? new Vector4(X.z, Y.z, Z.z, At.z) : new Vector4(m30, m31, m32, m33);
        public void SetRow(int i, Vector4 v)
        {
            if (i == 3) { m30 = v.x; m31 = v.y; m32 = v.z; m33 = v.w; }
            else if (i == 0) { X.x = v.x; Y.x = v.y; Z.x = v.z; At.x = v.w; }
            else if (i == 1) { X.y = v.x; Y.y = v.y; Z.y = v.z; At.y = v.w; }
            else { X.z = v.x; Y.z = v.y; Z.z = v.z; At.z = v.w; }
        }
        /// <summary>From its columns.</summary>
        public Matrix4x4(Vector4 a, Vector4 b, Vector4 c, Vector4 d) { X = new Vector3(a.x, a.y, a.z); Y = new Vector3(b.x, b.y, b.z); Z = new Vector3(c.x, c.y, c.z); At = new Vector3(d.x, d.y, d.z); m30 = a.w; m31 = b.w; m32 = c.w; m33 = d.w; }
        public static Matrix4x4 Ortho(float left, float right, float bottom, float top, float near, float far) => new Matrix4x4
        {
            X = Vector3.right * (2f / (right - left)), Y = Vector3.up * (2f / (top - bottom)), Z = Vector3.forward * (-2f / (far - near)),
            At = new Vector3(-(right + left) / (right - left), -(top + bottom) / (top - bottom), -(far + near) / (far - near)), m33 = 1f,
        };
        public static Matrix4x4 Perspective(float high, float aspect, float near, float far)
        {
            float t = Mathf.Tan(high * 0.5f * Mathf.Deg2Rad);
            return new Matrix4x4 { X = Vector3.right / (t * aspect), Y = Vector3.up / t, Z = Vector3.forward * (-(far + near) / (far - near)), At = new Vector3(0f, 0f, -2f * far * near / (far - near)), m32 = -1f };
        }

        public static Matrix4x4 Scale(Vector3 by) => TRS(Vector3.zero, Quaternion.identity, by);
        public static Matrix4x4 Translate(Vector3 by) => TRS(by, Quaternion.identity, Vector3.one);

        public Vector3 MultiplyVector(Vector3 v) => X * v.x + Y * v.y + Z * v.z;
        public Vector3 MultiplyPoint3x4(Vector3 p) => MultiplyVector(p) + At;
        public static Vector4 operator *(Matrix4x4 m, Vector4 v)
        {
            var p = m.X * v.x + m.Y * v.y + m.Z * v.z + m.At * v.w;
            return new Vector4(p.x, p.y, p.z, m.m30 * v.x + m.m31 * v.y + m.m32 * v.z + m.m33 * v.w);
        }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(a * new Vector4(b.X.x, b.X.y, b.X.z, b.m30), a * new Vector4(b.Y.x, b.Y.y, b.Y.z, b.m31), a * new Vector4(b.Z.x, b.Z.y, b.Z.z, b.m32), a * new Vector4(b.At.x, b.At.y, b.At.z, b.m33));

        public Matrix4x4 inverse
        {
            get
            {
                float d = 1f / Vector3.Dot(X, Vector3.Cross(Y, Z));
                Vector3 a = Vector3.Cross(Y, Z) * d, b = Vector3.Cross(Z, X) * d, c = Vector3.Cross(X, Y) * d; // its rows
                var m = new Matrix4x4 { X = new Vector3(a.x, b.x, c.x), Y = new Vector3(a.y, b.y, c.y), Z = new Vector3(a.z, b.z, c.z) };
                m.At = m.MultiplyVector(At) * -1f;
                m.m33 = 1f;
                return m;
            }
        }
    }
}
