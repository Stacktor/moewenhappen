using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Collections.Generic;

namespace Moewenhappen.Core;
public sealed record UpdatePackage(string Version,string Url,string Sha256,long Size,string ProductId="moewenhappen",string Channel="alpha");
public sealed record SignedUpdate(string Payload,string Signature);
public static class UpdateProtocol
{
    public const long MaxPackage=300*1024*1024;
    public static UpdatePackage Verify(string envelope,string publicKey,string expectedProduct="moewenhappen",string expectedChannel="alpha")
    {
        if(envelope.Length>20000)throw new InvalidDataException("Manifest zu groß.");
        var signed=JsonSerializer.Deserialize<SignedUpdate>(envelope)??throw new InvalidDataException("Manifest fehlt.");
        byte[] bytes=Convert.FromBase64String(signed.Payload);
        using var key=ECDsa.Create();key.ImportFromPem(publicKey);
        if(!key.VerifyData(bytes,Convert.FromBase64String(signed.Signature),HashAlgorithmName.SHA256))throw new CryptographicException("Ungültige Update-Signatur.");
        var p=JsonSerializer.Deserialize<UpdatePackage>(bytes)??throw new InvalidDataException("Paket fehlt.");
        if(p.ProductId!=expectedProduct||p.Channel!=expectedChannel)throw new InvalidDataException("Dieses Update gehört zu einer anderen Spielausgabe.");
        if(p.Size<=0||p.Size>MaxPackage||p.Sha256.Length!=64||!p.Sha256.All(Uri.IsHexDigit)||!AllowedUrl(p.Url)||!Version.TryParse(p.Version.Split('-')[0],out _))throw new InvalidDataException("Ungültige Paketdaten.");
        return p;
    }
    public static bool AllowedUrl(string url)=>Uri.TryCreate(url,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.IsDefaultPort&&string.IsNullOrEmpty(u.UserInfo)&&(u.Host=="github.com"||u.Host=="api.github.com"||u.Host=="release-assets.githubusercontent.com"||u.Host=="objects.githubusercontent.com");
    public static bool Newer(string candidate,string current){if(!Version.TryParse(candidate.TrimStart('v').Split('-')[0],out var a)||!Version.TryParse(current.TrimStart('v').Split('-')[0],out var b))return false;return a>b;}
    public static void VerifyArchive(string zip,UpdatePackage package)
    {
        using var stream=File.OpenRead(zip);
        if(stream.Length!=package.Size||!Convert.ToHexString(SHA256.HashData(stream)).Equals(package.Sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Download ist unvollständig oder beschädigt.");
    }
    public static string SafePath(string root,string relative)
    {
        if(string.IsNullOrWhiteSpace(relative)||relative.Contains(':')||relative.StartsWith('/')||relative.StartsWith('\\')||relative.Split('/','\\').Any(p=>p is "." or ".."||p.TrimEnd(' ','.')!=p))throw new InvalidDataException("Unsicherer Archivpfad.");
        string fullRoot=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        string path=Path.GetFullPath(Path.Combine(fullRoot,relative));
        if(!path.StartsWith(fullRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Pfad außerhalb des Spielordners.");
        for(string? part=Path.GetDirectoryName(path);part!=null && part.Length>=fullRoot.Length-1;part=Path.GetDirectoryName(part))if(Directory.Exists(part)&&(File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Verknüpfte Verzeichnisse sind nicht erlaubt.");
        if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Verknüpfte Datei ist nicht erlaubt.");
        return path;
    }
    public static void Extract(string zip,string destination,string productId="moewenhappen")
    {
        Directory.CreateDirectory(destination);using var archive=ZipFile.OpenRead(zip);long total=0;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in archive.Entries)
        {
            bool directory=e.FullName.EndsWith('/')||e.FullName.EndsWith('\\');string name=e.FullName.TrimEnd('/','\\');
            if(name==""||!seen.Add(name)||((e.ExternalAttributes>>16)&0xF000)==0xA000)throw new InvalidDataException("Ungültiges Archiv.");
            string target=SafePath(destination,name);total+=e.Length;if(total>900L*1024*1024||archive.Entries.Count>10000)throw new InvalidDataException("Archiv ist zu groß.");
            if(directory){Directory.CreateDirectory(target);continue;}
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);e.ExtractToFile(target,false);
        }
        if(!File.Exists(Path.Combine(destination,"Moewenhappen.exe"))||!File.Exists(Path.Combine(destination,"install.id"))||File.ReadAllText(Path.Combine(destination,"install.id")).Trim()!=productId)throw new InvalidDataException("Kein passendes Möwenhappen-Paket.");
    }
    // All originals are copied before the first replacement. Failed installs restore every changed file.
    public static void Install(string staged,string install,string backup,Action<int>? fault=null,string productId="moewenhappen")
    {
        if(!File.Exists(Path.Combine(install,"install.id"))||File.ReadAllText(Path.Combine(install,"install.id")).Trim()!=productId)throw new InvalidDataException("Unbekannter Installationsordner.");
        var files=Directory.GetFiles(staged,"*",SearchOption.AllDirectories).Select(f=>Path.GetRelativePath(staged,f)).ToArray();
        if(files.Length==0)throw new InvalidDataException("Leeres Update.");
        Directory.CreateDirectory(backup);var existed=new HashSet<string>();var touched=new List<string>();
        foreach(string file in files){string target=SafePath(install,file);SafePath(staged,file);if(File.Exists(target)){string copy=SafePath(backup,file);Directory.CreateDirectory(Path.GetDirectoryName(copy)!);File.Copy(target,copy,false);existed.Add(file);}}
        try {int n=0;foreach(string file in files){string target=SafePath(install,file);Directory.CreateDirectory(Path.GetDirectoryName(target)!);string temporary=target+".update-"+Guid.NewGuid().ToString("N");try{File.Copy(SafePath(staged,file),temporary,false);File.Move(temporary,target,true);touched.Add(file);}finally{if(File.Exists(temporary))File.Delete(temporary);}fault?.Invoke(++n);}}
        catch {foreach(string file in touched.AsEnumerable().Reverse()){string target=SafePath(install,file);if(existed.Contains(file))File.Copy(SafePath(backup,file),target,true);else if(File.Exists(target))File.Delete(target);}throw;}
    }
}
