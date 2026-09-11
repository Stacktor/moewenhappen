using Godot;
using Moewenhappen.Core;
using Moewenhappen.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Moewenhappen;

public partial class SortingBoard : Node3D
{
    public const float Cell = .46f;
    public SortingRules Rules { get; set; } = null!;
    public SortingSession? Session { get; private set; }
    public Camera3D Camera { get; private set; } = null!;
    public bool Enabled { get; set; }
    public bool ReducedMotion { get; set; }
    public bool SnapAssist { get; set; }
    public bool ShowHints { get; set; } = true;
    public event Action<string>? Sound;
    public event Action<string>? Message;
    readonly Dictionary<int, Node3D> actors = [];
    readonly Dictionary<int, Tween> animations = [];
    MeshInstance3D ghost = null!;
    StandardMaterial3D ghostMaterial = null!;
    Label3D hoverLabel = null!;
    Node3D? drawer;
    readonly List<(Node3D Leaf,Vector3 Initial)> leaves=[];
    Vector2 pointer, press;
    int held = -1, rotation;
    bool dropOnRelease, dragged, leftDown;
    double elapsed, hintUntil;
    public bool IsHolding => held >= 0;
    public static Vector3 BinCenter(int family) => new(.05f + family % 3 * 2.30f, .23f, -1.27f + family / 3 * 2.60f);
    static readonly int[] sourceOrder = [0,13,4,9,2,16,6,11,1,15,8,12,5,17,3,10,7,14];
    public static Vector3 Source(int id) { int slot=Array.IndexOf(sourceOrder,id);return new(-6.35f + slot % 3 * 1.55f, .00f, -3.03f + slot / 3 * 1.22f); }
    public override void _Ready()
    {
        var table = GD.Load<PackedScene>("res://Assets/Sorting/coastal_table.glb").Instantiate<Node3D>();AddChild(table);
        drawer = table.FindChild("Schublade",true,false) as Node3D;
        foreach(var n in table.FindChildren("Blatt*","MeshInstance3D",true,false))if(n is Node3D leaf)leaves.Add((leaf,leaf.Rotation));
        Camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 10.25f, Position = new(-.5f, 14, 11), Current = true, Near = .1f, Far = 80 };
        AddChild(Camera); Camera.LookAt(new(-.5f, 0, 0), Vector3.Up);
        var environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("aec5be"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("f7e8ca"), AmbientLightEnergy = .30f, TonemapMode = Godot.Environment.ToneMapper.Linear };
        AddChild(new WorldEnvironment { Environment = environment });
        var sun = new DirectionalLight3D { RotationDegrees = new(-62, -28, 0), LightColor = new("fff1d1"), LightEnergy = .32f, ShadowEnabled = true, DirectionalShadowMaxDistance = 35 };
        AddChild(sun);
        AddChild(new OmniLight3D { Position = new(-5, 6, -3), OmniRange = 16, LightEnergy = .08f, LightColor = new("d2ebe4") });
        ghostMaterial = new() { AlbedoColor = new(.9f, 1, .83f, .50f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        ghost = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = ghostMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
        AddChild(ghost);
        hoverLabel = new Label3D { FontSize = 40, PixelSize = .004f, Modulate = new("fff2d6"), OutlineModulate = new("355855"), OutlineSize = 8, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true };
        AddChild(hoverLabel);
        foreach (var item in Rules.Items)
        {
            var actor = new Node3D { Name = "Ware" + item.Id, Position = Source(item.Id), Scale = Vector3.One * .73f };
            AddChild(actor); actor.AddChild(item.Model.Instantiate<Node3D>());
            var area = new Area3D { CollisionLayer = 1, CollisionMask = 0 };
            area.SetMeta("sort_id", item.Id); actor.AddChild(area);
            area.AddChild(new CollisionShape3D { Position = new(0, .18f, 0), Shape = new BoxShape3D { Size = new(item.Footprint.X * Cell, .4f, item.Footprint.Y * Cell) } });
            actors[item.Id] = actor;
        }
    }
    public void Bind(SortingSession session)
    {
        Cancel(); Session = session;
        foreach (var i in Rules.Items) Settle(i.Id, false);
    }
    public void OpenDrawer()
    {
        if(drawer==null||ReducedMotion)return;
        drawer.Position=new(0,0,-.18f);
        CreateTween().TweenProperty(drawer,"position",Vector3.Zero,.35).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }
    public void Pointer(Vector2 position) => pointer = position;
    public Vector3 PositionFor(int id, SortPlacement p)
    {
        if (p.Compartment < 0) return Source(id);
        var bin = Session!.Puzzle.Compartments[p.Compartment];
        var (w, h) = Session.Size(id, p.Rotation);
        return BinCenter(bin.Id) + new Vector3((p.X + w / 2f - bin.Width / 2f) * Cell, 0, (p.Y + h / 2f - bin.Height / 2f) * Cell);
    }
    void KillAnimation(int id)
    {
        if (animations.Remove(id, out var t) && t.IsValid()) t.Kill();
    }
    public void Settle(int id, bool animate = true)
    {
        KillAnimation(id); var actor = actors[id]; var p = Session?.At(id) ?? new();
        Vector3 target = PositionFor(id, p), scale = Vector3.One * (p.Compartment < 0 ? .73f : 1);
        float angle = p.Rotation * Mathf.Pi / 2;
        // Choose the nearest equivalent angle, avoiding a 270-degree return spin.
        angle = actor.Rotation.Y + Mathf.AngleDifference(actor.Rotation.Y, angle);
        if (!animate || ReducedMotion) { actor.Position = target; actor.Scale = scale; actor.Rotation = new(0, angle, 0); return; }
        var tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(actor, "position", target, .25); tween.TweenProperty(actor, "scale", scale, .22);
        tween.TweenProperty(actor, "rotation", new Vector3(0, angle, 0), .22); animations[id] = tween;
    }
    public void Refresh()
    {
        foreach (var i in Rules.Items) if (i.Id != held) Settle(i.Id);
    }
    Vector3 MousePlane(float height = .23f)
    {
        Vector3 origin = Camera.ProjectRayOrigin(pointer), direction = Camera.ProjectRayNormal(pointer);
        float t = (height - origin.Y) / direction.Y; return origin + direction * t;
    }
    int Pick()
    {
        var from = Camera.ProjectRayOrigin(pointer);
        var ray = PhysicsRayQueryParameters3D.Create(from, from + Camera.ProjectRayNormal(pointer) * 60, 1);
        ray.CollideWithAreas = true; ray.CollideWithBodies = false;
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(ray);
        return hit.Count > 0 && hit["collider"].AsGodotObject() is Area3D a ? a.GetMeta("sort_id").AsInt32() : -1;
    }
    public void Handle(InputEvent e)
    {
        if (!Enabled || Session == null) return;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.Q) Rotate(-1);
            if (key.Keycode == Key.E) Rotate(1);
            if (key.Keycode == Key.Z && key.CtrlPressed) { Cancel(); Session.Undo(); Refresh(); }
            return;
        }
        if (e is InputEventMouseMotion && leftDown && pointer.DistanceTo(press) > 8) dragged = true;
        if (e is not InputEventMouseButton mb) return;
        if (mb.ButtonIndex == MouseButton.Right && mb.Pressed) { Cancel(); return; }
        if (mb.Pressed && mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { Rotate(mb.ButtonIndex == MouseButton.WheelUp ? 1 : -1); return; }
        if (mb.ButtonIndex != MouseButton.Left) return;
        leftDown = mb.Pressed;
        if (mb.Pressed)
        {
            press = pointer; dragged = false; dropOnRelease = held >= 0;
            if (held >= 0) return;
            int id = Pick(); if (id < 0) return;
            held = id; rotation = Session.At(id).Rotation; KillAnimation(id); Sound?.Invoke("pick");
            Message?.Invoke(Rules.Items[id].Title + " · Q/E oder Mausrad zum Drehen");
        }
        else if (held >= 0 && (dropOnRelease || dragged || pointer.DistanceTo(press) > 8)) Drop();
    }
    public void Rotate(int direction)
    {
        if (held < 0) return; rotation = (rotation + direction + 4) % 4; Sound?.Invoke("click");
    }
    SortPlacement? Candidate()
    {
        if (Session == null || held < 0) return null;
        var pos = MousePlane();
        if (pos.X < -1.35f && pos.X > -7.6f && Math.Abs(pos.Z) < 4.1f) return new(-1, 0, 0, rotation);
        var (w, h) = Session.Size(held, rotation);
        foreach (var bin in Session.Puzzle.Compartments)
        {
            var center = BinCenter(bin.Id); float margin = SnapAssist ? .23f : .08f;
            if (Math.Abs(pos.X - center.X) > bin.Width * Cell / 2 + margin || Math.Abs(pos.Z - center.Z) > bin.Height * Cell / 2 + margin) continue;
            int x = Mathf.RoundToInt((pos.X - center.X) / Cell + bin.Width / 2f - w / 2f);
            int y = Mathf.RoundToInt((pos.Z - center.Z) / Cell + bin.Height / 2f - h / 2f);
            if (SnapAssist) { x = Math.Clamp(x, 0, Math.Max(0, bin.Width - w)); y = Math.Clamp(y, 0, Math.Max(0, bin.Height - h)); }
            return new(bin.Id, x, y, rotation);
        }
        return null;
    }
    void Drop()
    {
        if (Session == null || held < 0) return;
        int id = held; var p = Candidate(); bool valid = p != null && Session.CanPlace(id, p);
        held = -1; ghost.Visible = false;
        if (valid)
        {
            Session.Place(id, p!); Sound?.Invoke(Rules.Items[id].MaterialSound);
            Message?.Invoke(Session.Finished ? "Alles hat seinen Platz. Lass den Blick einen Moment ruhen." : Rules.Items[id].Title + " · ordentlich verstaut");
        }
        else { Sound?.Invoke("return"); Message?.Invoke("Hier passt es noch nicht. Drehe die Ware oder räume etwas um."); }
        Settle(id);
    }
    public void Cancel()
    {
        if (held >= 0) { int id = held; held = -1; Settle(id); }
        leftDown = false; ghost?.Hide();
    }
    public void Hint()
    {
        if (Session == null) return;
        int id = held >= 0 ? held : Rules.Items.FirstOrDefault(i => !Session.IsCorrect(i.Id))?.Id ?? -1;
        if (id < 0) return;
        var i = Rules.Items[id]; var p = new SortPlacement(i.Family, i.Target.X, i.Target.Y, i.TargetRotation);
        ShowGhost(id, p, true); hintUntil = elapsed + 3;
        Message?.Invoke(i.Title + " · eine passende Stelle leuchtet kurz auf");
    }
    void ShowGhost(int id, SortPlacement p, bool valid)
    {
        var (w, h) = Session!.Size(id, p.Rotation);
        ((BoxMesh)ghost.Mesh).Size = new(w * Cell - .03f, .012f, h * Cell - .03f);
        ghost.Position = PositionFor(id, p) + new Vector3(0, .015f, 0);
        ghostMaterial.AlbedoColor = valid ? new(.76f, .97f, .72f, .62f) : new(.94f, .58f, .43f, .55f);
        ghost.Visible = true;
    }
    public override void _Process(double delta)
    {
        elapsed += delta;
        for(int i=0;i<leaves.Count;i++)leaves[i].Leaf.Rotation=leaves[i].Initial+new Vector3(ReducedMotion?0:.025f*Mathf.Sin((float)elapsed*.8f+i),0,0);
        if (!Enabled || Session == null) { hoverLabel.Visible = false; ghost.Visible = false; return; }
        if (held >= 0)
        {
            var actor = actors[held]; var target = MousePlane(.64f);
            actor.Position = actor.Position.Lerp(target, 1 - Mathf.Exp(-(float)delta * 24));
            actor.Scale = actor.Scale.Lerp(Vector3.One * 1.035f, 1 - Mathf.Exp(-(float)delta * 18));
            actor.Rotation = new(ReducedMotion ? 0 : .035f, Mathf.LerpAngle(actor.Rotation.Y, rotation * Mathf.Pi / 2, 1 - Mathf.Exp(-(float)delta * 18)), 0);
            var p = Candidate(); if (p is { Compartment: >= 0 }) ShowGhost(held, p, Session.CanPlace(held, p)); else ghost.Visible = false;
            hoverLabel.Visible = false;
        }
        else
        {
            if (elapsed > hintUntil) ghost.Visible = false;
            int id = Pick(); hoverLabel.Visible = id >= 0 && ShowHints;
            if (id >= 0) { hoverLabel.Text = Rules.Items[id].Title; hoverLabel.Position = actors[id].Position + new Vector3(0, .7f, 0); }
        }
    }
}
