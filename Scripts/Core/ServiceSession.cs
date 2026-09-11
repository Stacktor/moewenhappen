using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Moewenhappen.Core;

public sealed class Recipe
{
    public string Name { get; set; } = "";
    public string[] Ingredients { get; set; } = [];
    public int Level { get; set; } = 1;
}
public sealed class ServiceCatalog
{
    public Recipe[] Recipes { get; set; } = [];
    public string[] Guests { get; set; } = [];
}
public sealed class OrderState
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int Guest { get; set; }
    public int Recipe { get; set; }
    public int Fries { get; set; } = -1;
    public int Drink { get; set; } = -1;
    public int Salad { get; set; } = -1;
    public bool Accepted { get; set; }
    public bool Served { get; set; }
    public bool Left { get; set; }
    public double Patience { get; set; } = 240;
    public double MaxPatience { get; set; } = 240;
    public Dictionary<string,int> Steps { get; set; } = [];
    public Dictionary<string,double> WorkProgress { get; set; } = [];
    public int Mistakes { get; set; }
    public double Rating { get; set; }
    public bool Cooking { get; set; }
}
public sealed class ServiceShift
{
    public bool Classic { get; set; }
    public bool Tutorial { get; set; }
    public int Total { get; set; } = 6;
    public int Spawned { get; set; }
    public int Earned { get; set; }
    public double Arrival { get; set; }
    public bool Finished { get; set; }
    public List<OrderState> Orders { get; set; } = [];
}
public sealed class ServiceSession(GameState state, ServiceCatalog catalog)
{
    public event Action? Changed;
    public event Action<int>? Reward;
    public GameState State => state;
    public ServiceCatalog Catalog => catalog;
    public IEnumerable<OrderState> Active => state.Service?.Orders.Where(o => !o.Served && !o.Left) ?? [];
    public void Start(bool classic)
    {
        if (state.Service is {Finished:false}) return;
        bool tutorial = state.TutorialOrders < 3;
        state.Service = new ServiceShift { Classic=classic, Tutorial=tutorial, Total=tutorial ? 3-state.TutorialOrders : Math.Min(12, 6 + state.Level-1) };
        Spawn(); Changed?.Invoke();
    }
    void Spawn()
    {
        var s=state.Service!;
        int n=s.Spawned++;
        var unlocked=catalog.Recipes.Select((r,i)=>(r,i)).Where(x=>x.r.Level<=state.Level).Select(x=>x.i).ToArray();
        double patience=240+(state.Owned.Contains("time")?60:0)+(state.Owned.Contains("time2")?60:0);
        s.Orders.Add(new OrderState { Guest=(state.Served+n)%catalog.Guests.Length, Recipe=unlocked[n%unlocked.Length], Fries=!s.Tutorial && state.Level>=2?n%3:-1, Drink=!s.Tutorial?n%Math.Min(3,state.Level):-1, Salad=!s.Tutorial && state.Level>=3?n%3:-1, Patience=patience,MaxPatience=patience });
        s.Arrival=20;
    }
    public void Tick(double dt,bool paused)
    {
        if(paused || !double.IsFinite(dt) || dt<=0 || state.Service is not {Finished:false} s) return;
        foreach(var order in Active.Where(o=>o.Cooking).ToArray())Advance(order.Id,"burger","Belag braten",dt/2.5,false);
        if(s.Classic && !s.Tutorial) foreach(var o in Active.ToArray()) { o.Patience=Math.Max(0,o.Patience-dt); if(o.Patience==0) { o.Left=true; Changed?.Invoke(); } }
        s.Arrival-=dt;
        if(s.Spawned<s.Total && Active.Count()<(s.Tutorial?1:3) && (s.Arrival<=0 || !Active.Any())) { Spawn(); Changed?.Invoke(); }
        Finish();
    }
    public bool Accept(string id) { var o=Active.FirstOrDefault(o=>o.Id==id); if(o==null||o.Accepted)return false; o.Accepted=true; Changed?.Invoke(); return true; }
    public bool Sear(string id){var o=Active.FirstOrDefault(o=>o.Id==id&&o.Accepted);if(o==null||o.Cooking||o.Steps.GetValueOrDefault("burger")!=0)return false;o.Cooking=true;Changed?.Invoke();return true;}
    public string[] Actions(OrderState o,string component) => component switch
    {
        "burger" => new[]{"Belag braten","Belag wenden"}.Concat(catalog.Recipes[o.Recipe].Ingredients).Concat(new[]{"Sauce verteilen","Deckel"}).ToArray(),
        "fries" when o.Fries>=0 => ["Korb absenken","Korb anheben","Portion abfüllen"],
        "drink" when o.Drink>=0 => ["Becher einsetzen","Zapfhebel halten"],
        "salad" when o.Salad>=0 => ["Gemüse schneiden","In Schale geben"], _=>[]
    };
    public bool Act(string id,string component,string action)
    {
        var o=Active.FirstOrDefault(o=>o.Id==id && o.Accepted); if(o==null)return false;
        var actions=Actions(o,component); int step=o.Steps.GetValueOrDefault(component);
        if(step>=actions.Length)return false;
        if(actions[step]!=action) { o.Mistakes++; Changed?.Invoke();return false; }
        o.Steps[component]=step+1; o.WorkProgress[component]=0;if(component=="burger")o.Cooking=false; Changed?.Invoke();return true;
    }
    public bool Advance(string id,string component,string action,double amount,bool notify=true)
    {
        var o=Active.FirstOrDefault(o=>o.Id==id&&o.Accepted);
        if(o==null||!double.IsFinite(amount)||amount<=0)return false;
        var seq=Actions(o,component);int step=o.Steps.GetValueOrDefault(component);
        if(step>=seq.Length||seq[step]!=action)return false;
        o.WorkProgress[component]=Math.Min(1,o.WorkProgress.GetValueOrDefault(component)+amount);
        if(o.WorkProgress[component]>=.999999)return Act(id,component,action);
        if(notify)Changed?.Invoke();return false;
    }
    public bool Redo(string id,string component) { var o=Active.FirstOrDefault(o=>o.Id==id && o.Accepted); if(o==null || Actions(o,component).Length==0)return false; o.Steps[component]=0; o.WorkProgress[component]=0; Changed?.Invoke();return true; }
    public bool Ready(OrderState o) => o.Accepted && new[]{"burger","fries","drink","salad"}.All(c=>o.Steps.GetValueOrDefault(c)>=Actions(o,c).Length);
    public bool Serve(string id,int guest)
    {
        var o=Active.FirstOrDefault(o=>o.Id==id); if(o==null||o.Guest!=guest||!Ready(o)||state.PaidOrders.Contains(id))return false;
        o.Served=true; state.PaidOrders.Add(id);
        o.Rating=Math.Clamp(1-o.Mistakes*.12,0,1)*(state.Service!.Classic ? .7+.3*o.Patience/o.MaxPatience:1);
        int pay=25+(int)Math.Round(15*o.Rating)+(state.Owned.Contains("pay3")?3:state.Owned.Contains("pay2")?2:state.Owned.Contains("pay1")?1:0);
        state.Coins+=pay;state.Service.Earned+=pay;state.Served++;
        if(state.Service.Tutorial)state.TutorialOrders++;
        Award("first_order");if(state.Served>=10)Award("ten_orders");if(state.Served>=50)Award("fifty_orders");if(o.Rating>=.99)Award("perfect");if(state.TutorialOrders>=3)Award("tutorial");if(o.Salad>=0)Award("green");
        Reward?.Invoke(pay);Finish();Changed?.Invoke();return true;
    }
    void Finish()
    {
        if(state.Service is not {Finished:false} s || s.Spawned<s.Total||Active.Any())return;
        s.Finished=true;state.TotalShifts++;
        double rating=s.Orders.Average(o=>o.Rating)*5; string key=s.Classic?"classic":"relaxed";
        state.Records[key]=Math.Max(state.Records.GetValueOrDefault(key),rating);
        Award(s.Classic?"classic_day":"relaxed_day");
        Changed?.Invoke();
    }
    void Award(string id) { if(state.Achievements.Add(id)) state.AchievementDates[id]=DateTime.UtcNow; }
    public static void Validate(GameState state)
    {
        if(state.PaidOrders==null||state.AchievementDates==null||state.Records==null||state.Served<0||state.TutorialOrders is <0 or >3)throw new InvalidDataException("Invalid service progress");
        if(state.Service is not {} s)return;
        if(s.Orders==null||s.Total is <1 or >12||s.Spawned!=s.Orders.Count||s.Spawned>s.Total||s.Orders.Select(o=>o.Id).Distinct().Count()!=s.Orders.Count||!double.IsFinite(s.Arrival))throw new InvalidDataException("Invalid orders");
        foreach(var o in s.Orders) if(string.IsNullOrEmpty(o.Id)||o.Guest is <0 or >7||o.Recipe is <0 or >5||o.Fries is < -1 or >2||o.Drink is < -1 or >2||o.Salad is < -1 or >2||!double.IsFinite(o.Patience)||o.Patience<0||!double.IsFinite(o.MaxPatience)||o.MaxPatience<=0||o.Patience>o.MaxPatience||o.Steps==null||o.Steps.Any(e=>e.Key is not ("burger" or "fries" or "drink" or "salad")||e.Value is <0 or >20)||o.Served!=state.PaidOrders.Contains(o.Id)||o.Served&&o.Left)throw new InvalidDataException("Invalid order state");
    }
}
