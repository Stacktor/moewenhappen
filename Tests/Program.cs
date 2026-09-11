using Moewenhappen.Core;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

int checks=0;
void Check(bool condition,string message){checks++;if(!condition)throw new Exception("FAILED: "+message);}
void Reject(Action action,string message){bool rejected=false;try{action();}catch{rejected=true;}Check(rejected,message);}
string root=Path.Combine(Path.GetTempPath(),"moewenhappen-tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
var config=new GameConfig();var state=new GameState();var game=new GameSession(state,config);
Check(!game.StartShift(-1)&&!game.StartShift(8),"station bounds");Check(!game.Buy("wing"),"no debt");
for(int station=0;station<8;station++)
{
    Check(game.StartShift(station),"unlock sequential station "+station);
    var shift=state.Shift!;
    foreach(var item in shift.Items)
    {
        if(station==0){Check(!game.CanPick(item.Id)||shift.OpenBoxes.Contains(item.Id/4),"sealed boxes");game.OpenBox(item.Id/4);}
        Check(game.Pick(item.Id),"pick");Check(!game.Place(item.Id,(item.Kind+1)%config.KindCounts[station]),"reject incorrect sort");
        Check(game.Place(item.Id,item.Kind),"place correct");
        if(station==4){Check(!game.Assemble(item.Id,2),"steps cannot skip");game.Assemble(item.Id,0);game.Assemble(item.Id,1);game.Assemble(item.Id,2);}
        else if(station!=0){Check(!game.Work(item.Id,double.NaN),"invalid progress");game.Work(item.Id,.4);Check(!item.Done,"partial work");game.Work(item.Id,.6);for(int extra=0;extra<3&&!item.Done;extra++)game.Work(item.Id,1);}
        int before=state.Coins;Check(item.Done,"task complete");Check(!game.Place(item.Id,item.Kind)&&!game.Work(item.Id,1)&&!game.Assemble(item.Id,0),"no repeated task event");Check(state.Coins==before,"idempotent reward");
    }
    Check(shift.Finished&&shift.Earned==60,"cozy pays 5 each, no timed bonus");
}
Check(state.CompletedStations.Count==8,"all areas playable");
Check(game.Buy("pay1")&&game.Buy("pay2"),"income prerequisites");Check(!game.Buy("pay2"),"no duplicate upgrade");state.Coins=2000;Check(game.Buy("pay3"),"third income");
for(int i=0;i<3;i++)Check(game.Buy("expand",0),"expansion tier");Check(!game.Buy("expand",0),"expansion cap");game.StartShift(0);Check(state.Shift!.Items.Count==24&&state.Shift.Pay==8,"next shift upgrade snapshot");game.OpenBox(0);game.Place(0,state.Shift.Items[0].Kind);game.StartShift(1);game.StartShift(0);Check(state.Shift.Completed==1,"travel preserves progress");
var saves=new SaveSlots(root);Check(saves.Save(1,state,false),"manual save");state.Coins=432;saves.Save(1,state,true);Check(saves.Load(1)!.Coins==432,"latest autosave");Check(saves.Load(1,true)!.Coins!=432,"separate manual save");state.Coins=433;saves.Save(1,state,true);File.WriteAllText(saves.PathFor(1,true),"broken");Check(saves.Load(1)!.Coins==432&&saves.Error!=null,"recover corrupt newest from backup");Check(File.ReadAllText(saves.PathFor(1,true))=="broken","preserve corrupt file");
var legacy=new GameState{Version=1,Coins=123,Expansions=new int[3],Achievements=["first_item","all_stations"],CompletedStations=[0,1,2],UnlockedStation=2};string old=Path.Combine(root,"legacy.json");File.WriteAllText(old,JsonSerializer.Serialize(legacy));string oldContents=File.ReadAllText(old);var migrated=SaveStore.Read(old);Check(migrated.Coins==123&&migrated.Achievements.Contains("all_stations")&&migrated.Expansions.Length==8,"migration retains achievements and money");Check(File.ReadAllText(old)==oldContents,"migration original unchanged");
var catalog=new ServiceCatalog{Guests=["Mila","Ben","Hanna","Oskar","Lea","Emil","Nora","Finn"],Recipes=[new Recipe{Name="Klassik",Ingredients=["Boden","Belag","Salat"]},new Recipe{Name="Cheese",Level=2,Ingredients=["Boden","Belag","Käse"]}]};
state=new();var service=new ServiceSession(state,catalog);service.Start(false);
for(int i=0;i<3;i++){
    var order=service.Active.Single();Check(service.Accept(order.Id)&&!service.Accept(order.Id),"accept once");Check(!service.Serve(order.Id,order.Guest),"can't serve incomplete");
    string action=service.Actions(order,"burger")[0];Check(!service.Advance(order.Id,"burger",action,.3),"partial grill");saves.Save(2,state,false);var loaded=saves.Load(2)!;Check(loaded.Service!.Orders.Single(o=>o.Id==order.Id).WorkProgress["burger"]==.3,"save partial preparation");
    foreach(string component in new[]{"burger","fries","drink","salad"})foreach(string a in service.Actions(order,component))service.Act(order.Id,component,a);
    Check(state.Coins==i*40,"components never pay");Check(service.Ready(order),"ready tray");Check(!service.Serve(order.Id,(order.Guest+1)%8),"correct guest required");Check(service.Serve(order.Id,order.Guest),"serve");Check(!service.Serve(order.Id,order.Guest),"serve replay rejected");
    saves.Save(2,state,false);loaded=saves.Load(2)!;var reloaded=new ServiceSession(loaded,catalog);Check(!reloaded.Serve(order.Id,order.Guest)&&loaded.Coins==state.Coins,"reload cannot duplicate payout");service.Tick(21,false);
}
Check(state.TutorialOrders==3&&state.Service!.Finished&&state.Served==3,"tutorial complete");service.Start(true);var first=service.Active.Single();double patience=first.Patience;service.Tick(20,true);Check(first.Patience==patience,"pause freezes classic");service.Tick(20,false);Check(first.Patience<patience&&service.Active.Count()==2,"classic patience and stagger");service.Tick(500,false);Check(first.Left&&state.Coins==120,"guests leave without debt");
state.Service=null;service.Start(false);first=service.Active.First();patience=first.Patience;service.Tick(500,false);Check(first.Patience==patience,"relaxed unlimited patience");service.Tick(21,false);service.Tick(21,false);Check(service.Active.Count()<=3,"max 3 orders");
state.Service!.Orders[0].Patience=double.NaN;Reject(()=>ServiceSession.Validate(state),"reject corrupt service");
using var signer=ECDsa.Create(ECCurve.NamedCurves.nistP256);string publicKey=signer.ExportSubjectPublicKeyInfoPem();string zip=Path.Combine(root,"good.zip");
using(var archive=ZipFile.Open(zip,ZipArchiveMode.Create)){using(var w=new StreamWriter(archive.CreateEntry("Moewenhappen.exe").Open()))w.Write("new game");using(var w=new StreamWriter(archive.CreateEntry("install.id").Open()))w.Write("moewenhappen");using(var w=new StreamWriter(archive.CreateEntry("new.txt").Open()))w.Write("hello");}
var package=new UpdatePackage("0.2.1-alpha","https://github.com/Stacktor/moewenhappen/releases/download/v0.2.1-alpha/game.zip",Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip))),new FileInfo(zip).Length);
byte[] payload=JsonSerializer.SerializeToUtf8Bytes(package);string manifest=JsonSerializer.Serialize(new SignedUpdate(Convert.ToBase64String(payload),Convert.ToBase64String(signer.SignData(payload,HashAlgorithmName.SHA256))));Check(UpdateProtocol.Verify(manifest,publicKey)==package,"signed manifest");UpdateProtocol.VerifyArchive(zip,package);checks++;
using var attacker=ECDsa.Create();Reject(()=>UpdateProtocol.Verify(manifest,attacker.ExportSubjectPublicKeyInfoPem()),"wrong signer");Reject(()=>UpdateProtocol.VerifyArchive(zip,package with{Sha256=new string('0',64)}),"hash mismatch");Reject(()=>UpdateProtocol.VerifyArchive(zip,package with{Size=package.Size+1}),"incomplete download");
Check(UpdateProtocol.Newer("v0.2.1-alpha","0.2.0-alpha"),"alpha release channel");Check(!UpdateProtocol.AllowedUrl("http://github.com/x")&&!UpdateProtocol.AllowedUrl("https://github.com.evil.test/x"),"https and host validation");
foreach(string bad in new[]{"../outside","/absolute","C:\\escape","a/../../escape","folder/file:stream","a./file"})Reject(()=>UpdateProtocol.SafePath(root,bad),"archive escape "+bad);
string evil=Path.Combine(root,"evil.zip");using(var archive=ZipFile.Open(evil,ZipArchiveMode.Create)){using var w=new StreamWriter(archive.CreateEntry("../escape.txt").Open());w.Write("bad");}Reject(()=>UpdateProtocol.Extract(evil,Path.Combine(root,"evil")),"zip slip refused");
string staged=Path.Combine(root,"staged");UpdateProtocol.Extract(zip,staged);string install=Path.Combine(root,"game");Directory.CreateDirectory(install);File.WriteAllText(Path.Combine(install,"install.id"),"moewenhappen");File.WriteAllText(Path.Combine(install,"Moewenhappen.exe"),"old game");File.WriteAllText(Path.Combine(install,"unrelated.txt"),"keep");Reject(()=>UpdateProtocol.Install(staged,install,Path.Combine(root,"backup-fail"),n=>{if(n==2)throw new IOException("simulated install failure");}),"injected installation failure");Check(File.ReadAllText(Path.Combine(install,"Moewenhappen.exe"))=="old game","rollback restores old game");Check(File.ReadAllText(Path.Combine(install,"unrelated.txt"))=="keep","unrelated files preserved");UpdateProtocol.Install(staged,install,Path.Combine(root,"backup-ok"));Check(File.ReadAllText(Path.Combine(install,"Moewenhappen.exe"))=="new game","successful update");
checks+=SortingTests.Run(root);
Console.WriteLine($"PASS: {checks} assertions (stations, service, sorting, saves, migration, economy, signed updater and rollback).");Console.WriteLine("Fixtures: "+root);


