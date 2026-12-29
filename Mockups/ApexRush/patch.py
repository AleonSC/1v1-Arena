"""Writes work/Track.cs: the game's Track.cs, but with its shape taken from Layouts.cs. The game itself is left alone."""
import pathlib, re, sys
here = pathlib.Path(__file__).parent
src = (here / "../../Assets/Scripts/Scenarios/Racing/Sim/Track.cs").read_text()

def sub(pattern, to, text):
    text, n = re.subn(pattern, lambda _: to, text, flags=re.S)
    if n != 1: sys.exit("Track.cs has changed: nothing (or too much) matches " + pattern)
    return text

src = sub(r"static readonly Vector3\[\] ControlPoints =\s*\{.*?\};", "static Vector3[] ControlPoints => Layout.Now.points;", src)
src = sub(r"static readonly Vector3\[\] Crests =\s*\{.*?\};", "static Vector3[] Crests => Layout.Now.crests;", src)
src = sub(r"AddPad\(0\.035f, 0f\);.*?AddPad\(0\.524f, 0f, 2\);",
          """foreach (var s in Layout.Now.sides) AddFork(s.name, s.side, s.from, s.to, s.easing, s.extra, s.rise, s.jump);
            foreach (var p in Layout.Now.pads) AddPad(p.x, p.y, (int)p.z);
            for (int i = 0; i < Forks.Count; i++) AddPad((Forks[i].Nose * 0.62f + Forks[i].Rejoin * 0.38f) / Length, 0, i + 1);""", src)
(here / "work").mkdir(exist_ok=True)
(here / "work/Track.cs").write_text(src)

(here / "work/Tracks.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <NoWarn>$(NoWarn);CS0169;CS0649;CS8632</NoWarn>
    <GenerateProgramFile>false</GenerateProgramFile>
    <Assets>$(MSBuildThisFileDirectory)../../../Assets/Scripts/</Assets>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="Track.cs;../*.cs;../../../Tools/Tests/Unity.cs" />
    <Compile Include="$(Assets)Scenarios/Racing/Sim/*.cs" Exclude="$(Assets)Scenarios/Racing/Sim/Track.cs" />
    <Compile Include="$(Assets)Core/Net/Sim/*.cs" />
    <Compile Include="$(Assets)Scenarios/Racing/Procedural/*Mesh.cs;$(Assets)Scenarios/Racing/Procedural/MeshData.cs;$(Assets)Scenarios/Racing/Procedural/NeonText.cs;$(Assets)Scenarios/Racing/Procedural/Pixels.cs" />
    <PackageReference Include="NUnit" Version="3.14.0" />
  </ItemGroup>
</Project>
""")

# TrackMesh.cs in the colours of Themes.cs, without the city's alley, and standing on whatever ground there is.
src = (here / "../../Assets/Scripts/Scenarios/Racing/Procedural/TrackMesh.cs").read_text()
src = sub(r"static readonly Color Cyan = .*?;\s*static readonly Color Dark = .*?;\s*static readonly Color Lamp = .*?;",
          """static Color Cyan => Theme.Now.left; static Color Pink => Theme.Now.right; static Color Amber => Theme.Now.amber;
        static Color Dark => Theme.Now.dark; static Color Steel => Theme.Now.steel; static Color Concrete => Theme.Now.concrete; static Color Lamp => Theme.Now.lamp;""", src)
src = sub(r"else Alley\(track, fork, s => On\(3, s\)\);", "else if (Theme.Now.key == \"city\") Alley(track, fork, s => On(3, s)); else Entrance(track, fork, On(3, fork.Nose + 12), Amber);", src)
src = sub(r"for \(float s = 20; s < track\.Length; s \+= 42f\) Lamps", "if (Theme.Now.lamps) for (float s = 20; s < track.Length; s += 42f) Lamps", src)
src = sub(r"0\.285f \* track\.Length; s < 0\.345f \* track\.Length", "Theme.Now.hoopFrom * track.Length; s < Theme.Now.hoopTo * track.Length", src)
src = sub(r"for \(float s = 420; s < track\.Length - 200", "if (Theme.Now.screens) for (float s = 420; s < track.Length - 200", src)
src = sub(r"static void Pillar\(MeshData mesh, in Frame f, float half\)\s*\{", "static void Pillar(MeshData mesh, in Frame f, float half)\n        {\n            if (!Theme.Now.Pillar(f.pos)) return;", src)
src = sub(r"new Vector3\(f\.pos\.x, 0, f\.pos\.z\) - f\.right", "new Vector3(f.pos.x, Theme.Now.Foot(f.pos), f.pos.z) - f.right", src)
src = sub(r"new Vector3\(c\.x, 0, c\.z\)", "new Vector3(c.x, Theme.Now.Foot(c), c.z)", src)
(here / "work/TrackMesh.cs").write_text(src)
proj = (here / "work/Tracks.csproj").read_text()
proj = proj.replace('Include="Track.cs;', 'Include="Track.cs;TrackMesh.cs;').replace('Procedural/*Mesh.cs;', 'Procedural/C*Mesh.cs;$(Assets)Scenarios/Racing/Procedural/ItemMesh.cs;')
(here / "work/Tracks.csproj").write_text(proj)
