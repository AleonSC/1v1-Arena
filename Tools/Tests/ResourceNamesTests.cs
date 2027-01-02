using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Resources.Load goes by the name without its ending, and in the editor a .cginc is a TextAsset too. With Hang.bytes next to Hang.cginc,
/// Load&lt;TextAsset&gt;("HangTime/Hang") can hand over the shader's text, and the game then reads its models out of that.
/// </summary>
public class ResourceNamesTests
{
    [Test]
    public void NoFileIsNamedLikeAShaderInclude()
    {
        string root = Path.Combine(Application.dataPath, "Resources");
        string Name(string file) => Path.ChangeExtension(Path.GetRelativePath(root, file), null).Replace('\\', '/');
        bool Ends(string file, params string[] with) => with.Contains(Path.GetExtension(file).ToLowerInvariant());

        var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
        var includes = files.Where(f => Ends(f, ".cginc", ".hlsl", ".glslinc")).Select(Name).ToList();
        Assert.That(includes, Is.Not.Empty);

        // The ones the scripts ask for as well: not every checkout has the files themselves.
        var texts = new HashSet<string>(files.Where(f => Ends(f, ".bytes", ".txt", ".json", ".csv", ".xml", ".html", ".md")).Select(Name), StringComparer.OrdinalIgnoreCase);
        foreach (string script in Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(script), "Load<TextAsset>\\(\"([^\"]+)\"\\)")) texts.Add(m.Groups[1].Value);

        Assert.That(includes.Where(texts.Contains), Is.Empty, "Give the data another name than the .cginc: Unity can load either");
    }
}
