// Press F5 / Ctrl+F5 on this project in Visual Studio to play Cellblock Escape 3D.
// If the code or scene changed since the last build, it rebuilds the Windows player with Unity first.
using System.Diagnostics;

string? root = AppContext.BaseDirectory;
while (root != null && !File.Exists(Path.Combine(root, "CellblockEscape3D.slnx"))) root = Path.GetDirectoryName(root.TrimEnd('\\', '/'));
if (root == null) { Console.WriteLine("Could not find the CellblockEscape3D folder."); return 1; }

string exe = Path.Combine(root, "Build", "CellblockEscape3D.exe");
string dll = Path.Combine(root, "Build", "CellblockEscape3D_Data", "Managed", "Assembly-CSharp.dll");

DateTime newest = DateTime.MinValue;
foreach (var f in Directory.EnumerateFiles(Path.Combine(root, "Assets"), "*.*", SearchOption.AllDirectories))
{
    string ext = Path.GetExtension(f);
    if (ext == ".cs" || ext == ".unity" || ext == ".png" || ext == ".jpg" || ext == ".fbx") { var t = File.GetLastWriteTimeUtc(f); if (t > newest) newest = t; }
}
bool stale = !File.Exists(exe) || !File.Exists(dll) || File.GetLastWriteTimeUtc(dll) < newest;

if (stale)
{
    string version = "6000.6.12f1";
    foreach (var line in File.ReadAllLines(Path.Combine(root, "ProjectSettings", "ProjectVersion.txt")))
        if (line.StartsWith("m_EditorVersion:")) version = line.Split(':')[1].Trim();
    string[] candidates =
    {
        $@"C:\Program Files\Unity\Hub\Editor\{version}\Editor\Unity.exe",
        $@"{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)}\Unity\Hub\Editor\{version}\Editor\Unity.exe",
    };
    string? unity = candidates.FirstOrDefault(File.Exists);
    bool editorOpen = File.Exists(Path.Combine(root, "Temp", "UnityLockfile")) && Process.GetProcessesByName("Unity").Length > 0;

    if (editorOpen) Console.WriteLine("Unity has this project open, so I can't rebuild from here. In Unity use: Cellblock Escape > Build Windows player. Running the last build.");
    else if (unity == null) Console.WriteLine($"Unity {version} not found, running the last build. Install it with Unity Hub to rebuild automatically.");
    else
    {
        Console.WriteLine("Code changed since the last build. Building with Unity (takes about a minute)...");
        string log = Path.Combine(root, "unity_build.log");
        var psi = new ProcessStartInfo(unity, $"-batchmode -quit -projectPath \"{root}\" -executeMethod PrisonBreak.BuildTools.Build -logFile \"{log}\"") { UseShellExecute = false };
        using var p = Process.Start(psi)!;
        p.WaitForExit();
        foreach (var junk in Directory.GetDirectories(Path.Combine(root, "Build"), "*_DoNotShip").Concat(Directory.GetDirectories(Path.Combine(root, "Build"), "*BurstDebugInformation*")))
            try { Directory.Delete(junk, true); } catch { }
        if (p.ExitCode != 0) { Console.WriteLine($"Unity build failed (exit {p.ExitCode}). See {log}"); return 1; }
        Console.WriteLine("Build finished.");
    }
}

if (!File.Exists(exe)) { Console.WriteLine("Build\\CellblockEscape3D.exe does not exist yet."); return 1; }
Console.WriteLine("Starting Cellblock Escape 3D...");
Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = true });
return 0;
