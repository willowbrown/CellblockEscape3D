using UnityEditor;

namespace PrisonBreak
{
    /// <summary>Keeps the PlayLauncher project (press F5 in Visual Studio to play) in the .sln that Unity regenerates, as the first, i.e. startup, project.</summary>
    public class SlnPostprocessor : AssetPostprocessor
    {
        const string Guid = "{3D9F0C52-8A41-4E67-B2D5-6C1F7A9E4B80}";

        public static string OnGeneratedSlnSolution(string path, string content)
        {
            if (content.Contains(Guid)) return content;
            string nl = content.Contains("\r\n") ? "\r\n" : "\n";
            string proj = "Project(\"{9A19103F-16F7-4668-BE54-9A1E7A4F7556}\") = \"PlayLauncher\", \"Tools\\PlayLauncher\\PlayLauncher.csproj\", \"" + Guid + "\"" + nl + "EndProject" + nl;
            int first = content.IndexOf("Project(");
            if (first < 0) return content;
            content = content.Insert(first, proj);
            string cfg = "\t\t" + Guid + ".Debug|Any CPU.ActiveCfg = Debug|Any CPU" + nl + "\t\t" + Guid + ".Debug|Any CPU.Build.0 = Debug|Any CPU" + nl
                       + "\t\t" + Guid + ".Release|Any CPU.ActiveCfg = Release|Any CPU" + nl + "\t\t" + Guid + ".Release|Any CPU.Build.0 = Release|Any CPU" + nl;
            int marker = content.IndexOf("GlobalSection(ProjectConfigurationPlatforms)");
            if (marker >= 0)
            {
                int after = content.IndexOf(nl, marker) + nl.Length;
                content = content.Insert(after, cfg);
            }
            return content;
        }
    }
}
