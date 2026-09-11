using System.Diagnostics;
using System.Text.Json;
using Moewenhappen.Core;

if(args.Length!=3)return;
string install=Path.GetFullPath(args[0]),pending=Path.GetFullPath(args[1]);
string result=Path.Combine(Path.GetDirectoryName(pending)!,"result.txt");
try
{
    if(int.TryParse(args[2],out int pid)){try{using var parent=Process.GetProcessById(pid);if(!parent.WaitForExit(30000))throw new IOException("Das Spiel läuft noch.");}catch(ArgumentException){}}
    var paths=JsonSerializer.Deserialize<string[]>(File.ReadAllText(pending))!;
    if(paths.Length!=2)throw new InvalidDataException("Ungültige Vormerkung.");
    string updateRoot=Path.GetDirectoryName(pending)!;
    foreach(string path in paths)UpdateProtocol.SafePath(updateRoot,Path.GetRelativePath(updateRoot,path));
    var package=UpdateProtocol.Verify(File.ReadAllText(paths[1]),UpdateTrust.PublicKey);UpdateProtocol.VerifyArchive(paths[0],package);
    string job=Path.Combine(updateRoot,"install-"+Guid.NewGuid().ToString("N"));string staged=Path.Combine(job,"staged");
    UpdateProtocol.Extract(paths[0],staged);UpdateProtocol.Install(staged,install,Path.Combine(job,"backup"));
    File.Move(pending,pending+".installed",true);File.WriteAllText(result,"Aktualisiert auf "+package.Version);
}
catch(Exception e){File.WriteAllText(result,"Update fehlgeschlagen: "+e.Message+". Die Sicherungen bleiben im Updateordner erhalten.");if(File.Exists(pending))File.Move(pending,pending+".failed",true);}
Process.Start(new ProcessStartInfo(Path.Combine(install,"Moewenhappen.exe")){UseShellExecute=true,WorkingDirectory=install});
