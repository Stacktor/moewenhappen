using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Moewenhappen.Core;

namespace Moewenhappen;
public sealed class UpdateClient(string root,ReleaseIdentity? identity=null)
{
    readonly ReleaseIdentity releaseInfo=identity??new();
    public string Status {get;private set;}="Noch nicht geprüft.";
    public double Progress {get;private set;}
    public bool Busy {get;private set;}
    public string Pending=>Path.Combine(root,"pending.json");
    public async Task Check(CancellationToken token=default)
    {
        if(Busy)return;Busy=true;Progress=0;
        try
        {
            Directory.CreateDirectory(root);Status="Suche neue Küstenpost …";
            using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(120)};http.DefaultRequestHeaders.UserAgent.ParseAdd("Moewenhappen/0.2");
            JsonElement? latest=null;
            for(int page=1;;page++)
            {
                using var releases=JsonDocument.Parse(await Read(http,$"https://api.github.com/repos/Stacktor/moewenhappen/releases?per_page=100&page={page}",token));
                foreach(var release in releases.RootElement.EnumerateArray())
                {
                    string? version=releaseInfo.VersionFromTag(release.GetProperty("tag_name").GetString()!);
                    if(version==null||release.GetProperty("draft").GetBoolean()||!UpdateProtocol.Newer(version,releaseInfo.Version))continue;
                    bool manifestExists=false;foreach(var asset in release.GetProperty("assets").EnumerateArray())if(asset.GetProperty("name").GetString()==releaseInfo.ManifestName)manifestExists=true;
                    if(manifestExists&&(latest==null||UpdateProtocol.Newer(version,releaseInfo.VersionFromTag(latest.Value.GetProperty("tag_name").GetString()!)!)))latest=release.Clone();
                }
                if(releases.RootElement.GetArrayLength()<100)break;
            }
            if(latest==null){Status="Du spielst die aktuelle Version.";return;}
            string? url=null;foreach(var asset in latest.Value.GetProperty("assets").EnumerateArray())if(asset.GetProperty("name").GetString()==releaseInfo.ManifestName)url=asset.GetProperty("browser_download_url").GetString();
            if(url==null)throw new InvalidDataException("Diese Version enthält noch kein Updatepaket.");
            string manifest=await Read(http,url,token);var package=UpdateProtocol.Verify(manifest,UpdateTrust.PublicKey,releaseInfo.ProductId,releaseInfo.Channel);
            if(package.Version!=releaseInfo.VersionFromTag(latest.Value.GetProperty("tag_name").GetString()!)||!UpdateProtocol.Newer(package.Version,releaseInfo.Version))throw new InvalidDataException("Manifest passt nicht zur angekündigten Version.");
            string job=Path.Combine(root,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(job);string partial=Path.Combine(job,"package.partial");
            Status="Neue Version wird heruntergeladen …";
            using(var response=await Get(http,package.Url,token))
            {response.EnsureSuccessStatusCode();using var input=await response.Content.ReadAsStreamAsync(token);await using var output=File.Create(partial);byte[] buffer=new byte[65536];long total=0;int read;while((read=await input.ReadAsync(buffer,token))>0){total+=read;if(total>package.Size)throw new InvalidDataException("Paket größer als angekündigt.");await output.WriteAsync(buffer.AsMemory(0,read),token);Progress=(double)total/package.Size;}}
            UpdateProtocol.VerifyArchive(partial,package);string zip=Path.Combine(job,"package.zip");File.Move(partial,zip);File.WriteAllText(Path.Combine(job,"update.json"),manifest);
            File.WriteAllText(Pending+".tmp",JsonSerializer.Serialize(new[]{zip,Path.Combine(job,"update.json")}));File.Move(Pending+".tmp",Pending,true);
            Status="Heruntergeladen und geprüft. Installation beim nächsten Spielstart.";
        }
        catch(OperationCanceledException){Status="Download abgebrochen. Du kannst erneut prüfen.";}
        catch(Exception e){Status="Update nicht verfügbar: "+e.Message;}
        finally {Busy=false;}
    }
    static async Task<string> Read(HttpClient client,string url,CancellationToken token){using var r=await Get(client,url,token);r.EnsureSuccessStatusCode();var text=await r.Content.ReadAsStringAsync(token);if(text.Length>2000000)throw new InvalidDataException("Antwort zu groß.");return text;}
    static async Task<HttpResponseMessage> Get(HttpClient client,string url,CancellationToken token)
    {
        for(int i=0;i<6;i++){if(!UpdateProtocol.AllowedUrl(url))throw new InvalidDataException("Unsichere Downloadadresse.");var r=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token);if((int)r.StatusCode is >=300 and <400){string next=r.Headers.Location?.ToString()??"";r.Dispose();url=next;continue;}return r;}throw new InvalidDataException("Zu viele Weiterleitungen.");
    }
}
