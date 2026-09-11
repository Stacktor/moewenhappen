using Moewenhappen.Core;
using System.Text.Json;
using System.Security.Cryptography;

static class SortingTests
{
    public static int Run(string root)
    {
        int checks=0;
        void Check(bool ok,string why){checks++;if(!ok)throw new Exception("Sortierdemo: "+why);}
        void Reject(Action action,string why){bool threw=false;try{action();}catch{threw=true;}Check(threw,why);}
        var puzzle=JsonSerializer.Deserialize<SortPuzzle>(File.ReadAllText("Data/sorting-fixture.json"))!;
        foreach(bool exact in new[]{false,true})
        {
            var game=new GameState();var session=new SortingSession(game,puzzle);session.Start(exact);
            foreach(var item in puzzle.Items)
            {
                Check(!session.Place(item.Id,new((item.Family+1)%6,0,0,item.TargetRotation)),"falsche Gruppe");
                Check(!session.Place(item.Id,new(item.Family,-1,0,item.TargetRotation)),"außerhalb Fach");
                var target=new SortPlacement(item.Family,item.TargetX,item.TargetY,item.TargetRotation);
                Check(session.Place(item.Id,target),"kanonische Lösung "+item.Name);
                int coins=game.Coins;Check(!session.Place(item.Id,target)&&game.Coins==coins,"doppeltes Ereignis");
                session.Undo();Check(game.Coins==coins&&!session.IsCorrect(item.Id),"Undo trennt Ledger");
                Check(session.Place(item.Id,target)&&game.Coins==coins,"erneute Ablage ohne Zahlung");
            }
            Check(session.Finished&&game.Coins==90&&game.TotalShifts==1,"vollständige Lieferung");
            SortingSession.Validate(game.Sorting,puzzle);checks++;
            string save=Path.Combine(root,"sorting-"+exact+".json");new SaveStore(save).Write(game);
            var reloaded=SaveStore.Read(save);Check(reloaded.Version==3&&reloaded.Sorting!.PaidItems.Count==18,"laden/migration");
            var resumed=new SortingSession(reloaded,puzzle);resumed.Start(!exact);resumed.Reset();
            Check(reloaded.Sorting!.PaidItems.Count==18&&reloaded.Coins==90,"Moduswechsel und Reset behalten Ledger");
            foreach(var item in puzzle.Items)resumed.Place(item.Id,new(item.Family,item.TargetX,item.TargetY,item.TargetRotation));
            Check(reloaded.Coins==90&&reloaded.TotalShifts==1,"kein Reset-Geld");
            resumed.NewDelivery();Check(!resumed.Finished&&reloaded.Sorting.PaidItems.Count==0,"neue Lieferung nach Abschluss");
            string id=reloaded.Sorting.DeliveryId;resumed.NewDelivery();Check(reloaded.Sorting.DeliveryId==id,"kein Neustart während offener Lieferung");
        }
        var flexibleGame=new GameState();var flexible=new SortingSession(flexibleGame,puzzle);flexible.Start(false);
        Check(flexible.Place(0,new(0,0,2,0)),"alternative Anordnung");
        Check(!flexible.Place(2,new(0,0,2,0)),"Überlappung verhindert");
        flexible.Start(true);Check(!flexible.IsCorrect(0),"Regelwechsel bewertet tatsächliche Lage");
        Check(flexible.Place(0,new(0,0,0,0))&&flexibleGame.Coins==5,"Korrektur bleibt bezahlt");
        flexibleGame.Sorting!.Placements[1]=new(0,0,0,0);Reject(()=>SortingSession.Validate(flexibleGame.Sorting,puzzle),"beschädigte Belegung");
        var identity=new ReleaseIdentity{TagPrefix="demo-v",Version="0.1.0",ProductId="moewenhappen-sorting-demo",Channel="sorting-demo",ManifestName="demo-update.json"};
        Check(identity.VersionFromTag("v0.2.0-alpha")==null&&identity.VersionFromTag("demo-v0.1.1")=="0.1.1","getrennte Tags");
        Check(!UpdateProtocol.Newer("demo-v0.1.0","0.2.0-alpha"),"alte Alpha ignoriert Demo-Tag");
        using var key=ECDsa.Create();var package=new UpdatePackage("0.1.1","https://github.com/Stacktor/moewenhappen/releases/download/demo-v0.1.1/demo.zip",new string('a',64),100,"moewenhappen-sorting-demo","sorting-demo");
        byte[] bytes=JsonSerializer.SerializeToUtf8Bytes(package);string signed=JsonSerializer.Serialize(new SignedUpdate(Convert.ToBase64String(bytes),Convert.ToBase64String(key.SignData(bytes,HashAlgorithmName.SHA256))));
        Check(UpdateProtocol.Verify(signed,key.ExportSubjectPublicKeyInfoPem(),identity.ProductId,identity.Channel)==package,"signiertes Demomanifest");
        Reject(()=>UpdateProtocol.Verify(signed,key.ExportSubjectPublicKeyInfoPem()),"Demo-Paket in Hauptspiel verweigert");
        Reject(()=>UpdateProtocol.Verify(signed,key.ExportSubjectPublicKeyInfoPem(),identity.ProductId,"alpha"),"falscher Kanal verweigert");
        return checks;
    }
}
