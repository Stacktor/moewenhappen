using Godot;
using Moewenhappen.Core;

namespace Moewenhappen.Data;

[GlobalClass]
public partial class GameRules : Resource
{
    [Export] public int BaseCount { get; set; } = 12;
    [Export] public int CountPerExpansion { get; set; } = 4;
    [Export] public int BasePay { get; set; } = 5;
    [Export] public int BaseSeconds { get; set; } = 120;
    [Export] public int BaseBonus { get; set; } = 15;
    [Export] public int ExtraSeconds { get; set; } = 30;
    [Export] public string[] ShopIds { get; set; } = [];
    [Export] public int[] ShopPrices { get; set; } = [];
    [Export] public Godot.Collections.Array<StationDefinition> Stations { get; set; } = [];

    public GameConfig ToConfig()
    {
        var c = new GameConfig { BaseCount = BaseCount, CountPerExpansion = CountPerExpansion, BasePay = BasePay, BaseSeconds = BaseSeconds, BaseBonus = BaseBonus, ExtraSeconds = ExtraSeconds };
        for (int i = 0; i < ShopIds.Length && i < ShopPrices.Length; i++) c.Prices[ShopIds[i]] = ShopPrices[i];
        c.KindCounts = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(Stations, s => s.Labels.Length));
        c.Mechanics = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(Stations, s => (TaskMechanic)s.Mechanic));
        return c;
    }
}
