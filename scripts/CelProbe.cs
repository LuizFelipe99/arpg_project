using ArpgBase.Items; using ArpgBase.World; using ArpgBase.Enemies; using System.Reflection; using ArpgBase.Core; using ArpgBase.Persistence; using ArpgBase.Players; using ArpgBase.Interface; using Godot;
namespace ArpgBase;
public partial class CelProbe : Node
{
    static readonly System.Net.Http.HttpClient Http=new();
    static object F(object o,string n){ for(var t=o.GetType();t!=null;t=t.BaseType){ var f=t.GetField(n,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance); if(f!=null) return f.GetValue(o)!; } throw new Exception(n); }
    void P(string s)=>GD.Print("[probe] "+s);
    async Task W(double s)=>await ToSignal(GetTree().CreateTimer(s,true),"timeout");
    async Task<bool> Until(Func<bool> f,double max=15){ for(double t=0;t<max;t+=0.1){ if(f()) return true; await W(0.1);} return false; }
    async Task Shot(string n){ await W(0.4); P("tela "+n+" fps "+Engine.GetFramesPerSecond()); }
    async Task Ctl(string m){ await Http.GetAsync("http://127.0.0.1:5080/ctl/"+m); }
    Node Scene=>GetTree().CurrentScene;
    static object? M(object o,string n,params object?[] a){ for(var t=o.GetType();t!=null;t=t.BaseType){ var f=t.GetMethod(n,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly); if(f!=null) return f.Invoke(o,a);} throw new Exception(n); }
    async Task<string> Stats()=>await Http.GetStringAsync("http://127.0.0.1:5080/ctl/stats");
    async Task KillAll(Player pl){ var horde=(Enemies.EnemyHorde)F(Scene,"_horde"); pl.Vitals.RestoreAll(); foreach(var e in horde.Enemies.ToList()){ if(!GodotObject.IsInstanceValid(e)||!e.IsAlive) continue; for(var k=0;k<40&&GodotObject.IsInstanceValid(e)&&e.IsAlive;k++) e.TakeDamage(new Combat.DamageHit(1e9f,false,Vector2.Right,pl,Combat.Element.Fire)); } await W(0.2); }
    async Task CollectAll(Player pl){ var sp=(Items.LootSpawner)F(Scene,"_lootSpawner"); foreach(var n in sp.GetChildren().ToList()){ if(!GodotObject.IsInstanceValid(n)||n.IsQueuedForDeletion()) continue; if(n is Items.LootDrop d) M(sp,"CollectItem",d,pl); else if(n is Items.Pickup p){ var ev=n.GetType(); var fld=(Delegate?)null; for(var t=n.GetType();t!=null&&fld==null;t=t.BaseType) fld=t.GetField("PlayerTouched",BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(n) as Delegate; fld?.DynamicInvoke(pl);} } await W(0.1); }
    int Drops()=>((Items.LootSpawner)F(Scene,"_lootSpawner")).GetChildCount();

    string Status=>((Label)F(Scene,"_statusLabel")).Text;
    void Click(string n)=>((Button)F(Scene,n)).EmitSignal("pressed");
    IEnumerable<Node> All(Node n)=>n.GetChildren().SelectMany(c=>new[]{c}.Concat(All(c)));
    string Labels()=>string.Join(" | ",All(GetTree().Root).OfType<Label>().Where(l=>l.IsVisibleInTree()&&l.Text.Contains("servidor",StringComparison.OrdinalIgnoreCase)).Select(l=>l.Text.Replace("\n"," ")).Take(30));
    public override async void _Ready(){ ProcessMode=ProcessModeEnum.Always; try{ await W(1); P("cultura "+(1234.5f).ToString("N1")+" android "+OS.HasFeature("mobile")+" pasta "+OS.GetUserDataDir()+" recorte "+DisplayServer.GetDisplaySafeArea()+" tela "+DisplayServer.WindowGetSize()); await Run("cel"); P("save "+string.Join(",",System.IO.Directory.GetFiles(OS.GetUserDataDir()).Select(System.IO.Path.GetFileName))); P("FIM"); }catch(Exception e){ P("FALHOU "+e); GetTree().Quit(1);} }
    async Task Enter(string name,string pass,string button){ ((LineEdit)F(Scene,"_nameField")).Text=name; ((LineEdit)F(Scene,"_passwordField")).Text=pass; Click(button); await Until(()=>Scene is not null and (not LoginScreen) || Scene is LoginScreen && !(bool)F(Scene,"_isBusy")); await W(0.5); }
    void Touch(){ ((Player)F(Scene,"_player")).Character.SortInventory(); ((CharacterAutosave)F(Scene,"_autosave")).SaveEverything(); }
    string Feed(){ var f=(RichTextLabel)F(Chat,"_feed"); return f.GetParsedText().Replace("\n"," / "); }
    ChatPanel Chat=>All(Scene).OfType<ChatPanel>().First();
    void Key1(Key k,long uni=0){ foreach(var d in new[]{true,false}) Input.ParseInputEvent(new InputEventKey{Keycode=k,PhysicalKeycode=k,Unicode=d?uni:0,Pressed=d}); }
    async Task Type(string s){ foreach(var c in s){ Key1(c==' '?Key.Space:(Key)char.ToUpper(c),c); await W(0.03);} }
    async Task Say(string s,bool tab=false){ Key1(Key.Enter); await W(0.2); if(tab){ Key1(Key.Tab); await W(0.1);} await Type(s); await W(0.1); Key1(Key.Enter); await W(0.3); }
    float Sc=>GetViewport().GetFinalTransform().Scale.X;
    async Task Mouse(string acts){ var o=new Godot.Collections.Array(); OS.Execute("python3",["/home/claude/sim/xmouse.py",..acts.Split(' ')],o,true); if(o[0].ToString().Trim()!="") P("mouse: "+o[0]); await W(0.25); }
    async Task Go(string a,Vector2 p){ p*=Sc; await Mouse($"{a} {(int)p.X} {(int)p.Y}"); }
    string R=>Chat.GetRect().ToString();
    async Task Drag(Vector2 a,Vector2 b){ await Go("move",a); await Mouse("down"); await Go("move",(a+b)/2); await Go("move",b); await Mouse("up"); await W(0.2);} 
    ChatFeed Fd=>(ChatFeed)F(Chat,"_feed"); string Inp=>((LineEdit)F(Chat,"_input")).Text;
    string Tabs=>string.Join("|",((IEnumerable<Button>)F(F(Chat,"_tabs"),"_tabButtons")).Select(b=>b.Text+(b.Disabled?"*":"")));
    async Task Send(string s){ await Type(s); await W(0.1); Key1(Key.Enter); await W(0.4); }
    void T(int i,Vector2 p,bool d)=>Input.ParseInputEvent(new InputEventScreenTouch{Index=i,Position=p*Sc,Pressed=d});
    void Dg(int i,Vector2 p)=>Input.ParseInputEvent(new InputEventScreenDrag{Index=i,Position=p*Sc});
    async Task Tap(Vector2 p,double hold=0.06){ T(0,p,true); await W(hold); T(0,p,false); await W(0.25); }
    Control Ct(object o)=>(Control)o; Vector2 Mid(Control c)=>c.GetGlobalRect().GetCenter();
    IEnumerable<Button> Btns(Node r,string s)=>All(r).OfType<Button>().Where(x=>x.IsVisibleInTree()&&x.Text==s);
    async Task Run(string mode){ await W(1.5); await Shot("cel_login"); ((Button)F(Scene,"_offlineButton")).EmitSignal("pressed"); await Until(()=>Scene is CharacterSelection); await W(0.8); await Shot("cel_selecao"); ((LineEdit)F(Scene,"_nameField")).Text="Heroi"; M(Scene,"CreateCharacter"); await Until(()=>Scene is Game); await W(3);
        if(!Mobile.MobilePlatform.IsActive){ P("PC: controles de toque "+All(Scene).Count(x=>x.GetType().Namespace=="ArpgBase.Mobile")+" barra "+((Control)F(F(Scene,"_hud"),"_actionBar")).Visible+" clima "+GameSettings.ShowsWeather+" fps "+Engine.MaxFps+" interface "+GameSettings.InterfaceSize+" pontos "+((Label)F(F(Scene,"_hud"),"_pointsHintLabel")).Text); await Shot("pc_cidade"); Mobile.MobilePlatform.Press("toggle_inventory"); await W(0.6); P("PC inventario: nos de toque "+All(Scene).Count(x=>x.GetType().Namespace=="ArpgBase.Mobile")); await Shot("pc_inv"); GetTree().Quit(); return; } var pl=(Player)F(Scene,"_player"); var hud=(Hud)F(Scene,"_hud"); var ch=pl.Character; var tc=All(Scene).OfType<Mobile.TouchControls>().First(); var bs=(List<Mobile.TouchButton>)F(tc,"_buttons");
        P("ativo "+Mobile.MobilePlatform.IsActive+" area "+tc.Size+" fps "+Engine.MaxFps+" clima "+GameSettings.ShowsWeather); await Shot("cel_cidade");
        var o=pl.GlobalPosition; T(0,new(200,520),true); await W(0.05); Dg(0,new(270,520)); await W(1); P("andou "+(pl.GlobalPosition-o)); T(0,new(270,520),false); await W(0.3); var q=pl.GlobalPosition; await W(0.5); P("parou "+q.DistanceTo(pl.GlobalPosition));
        await Tap(Mid(bs[^2])); await W(0.3); P("menu visivel "+All(Scene).OfType<Mobile.TouchShortcutMenu>().First().Visible+" controles "+tc.Visible); await Shot("cel_menu"); await Tap(new(60,400)); P("fechou menu "+All(Scene).OfType<Mobile.TouchShortcutMenu>().First().Visible);
        var cat=(GameCatalog)F(Scene,"_catalog"); var gen=new LootGenerator(cat,new Random(2)); var w=gen.Create(cat.Items.First(x=>x.Slot==EquipmentSlot.Helmet&&x.ClassId is null),cat.GetRarity("rare"),1); ch.TryCollect(w); var u=LootGenerator.CreateUnidentified(cat.Items.First(x=>x.IsUnique),cat.UniqueRarity,8); ch.TryCollect(u); await W(0.3);
        await Tap(Mid(bs[^1])); await W(0.8); var inv=(InventoryPanel)F(hud,"_inventoryPanel"); P("bolsa "+inv.Visible+" controles "+tc.Visible);
        ItemSlotButton Sl(Guid id)=>((List<ItemSlotButton>)F(inv,"_inventoryButtons")).First(x=>x.Item?.Id==id); 
        await Tap(Mid(Sl(w.Id))); await W(0.4); P("1o toque: equipado "+ch.Equipment.Values.Contains(w)+" descricao "+All(Scene).OfType<ItemTooltip>().Any(x=>x.Visible)); await Shot("cel_item"); await Tap(Mid(Sl(w.Id))); await W(0.5); P("2o toque: equipado "+ch.Equipment.Values.Contains(w)+" descricao "+All(Scene).OfType<ItemTooltip>().Any(x=>x.Visible));
        T(0,Mid(Sl(u.Id)),true); await W(0.8); await Shot("cel_longo"); T(0,Mid(Sl(u.Id)),false); await W(0.3); var pm=All(Sl(u.Id)).OfType<PopupMenu>().First(); P("menu do item "+pm.Visible+" "+pm.ItemCount+" pos "+pm.Position); 
        { var pp=((Vector2)pm.Position)+new Vector2(40,20); T(0,pp/1f,true); await W(0.1); T(0,pp,false); await W(1); P("identificou "+(!ch.Inventory.First(x=>x.Id==u.Id).IsUnidentified)+" menu "+pm.Visible); }
        await Tap(Mid(Btns(inv,"X").First())); P("fechou bolsa "+inv.Visible);
        ch.GainExperience(4000); await W(1); await Tap(Mid(bs[^2])); await Tap(Mid(Btns(Scene,"Personagem").First())); await W(0.8); await Shot("cel_personagem"); P("personagem "+((Control)F(hud,"_characterWindow")).Visible);
        Mobile.MobilePlatform.Press("close_windows"); await W(0.3); Mobile.MobilePlatform.Press("toggle_skills"); await W(0.5); var tab=All(Scene).OfType<Button>().FirstOrDefault(x=>x.IsVisibleInTree()&&x.Text.StartsWith("Magias")); if(tab is not null) await Tap(Mid(tab)); await W(0.6);
        var tv=All(Scene).OfType<SkillTreeView>().Where(x=>x.IsVisibleInTree()).ToList(); P("arvores "+tv.Count); if(tv.Count>0){ var v=tv[0]; var nd=((Dictionary<Skills.SkillTreeNode,RankButton>)F(v,"_buttonsByNode")).First(x=>cat.FindSkill(x.Key.Id) is not null); var r0=ch.Skills.AvailableSkillPoints; await Tap(Mid(nd.Value)); await W(0.4); P("1o toque magia: pontos "+r0+"->"+ch.Skills.AvailableSkillPoints+" dica "+((Control)F(hud,"_skillTooltip")).Visible); await Shot("cel_magias"); await Tap(Mid(nd.Value)); P("2o toque: "+ch.Skills.AvailableSkillPoints); await Tap(Mid(Btns(Scene,"3").Last())); P("no botao 3: "+ch.Skills.FindInSlot(2)?.Skill.Id+" esperado "+nd.Key.Id); }
        Mobile.MobilePlatform.Press("close_windows"); await W(0.4);
        var nav=(ZoneNavigator)F(Scene,"_navigator"); nav.Enter(cat.GetZone("act1_map1"),false); await W(2); var horde=(EnemyHorde)F(Scene,"_horde"); var e=horde.Enemies.OrderBy(x=>x.GlobalPosition.DistanceTo(pl.GlobalPosition)).First(); pl.GlobalPosition=e.GlobalPosition+new Vector2(-220,0); await W(0.8);
        var hp=horde.Enemies.Sum(x=>x.Health); var n=horde.Enemies.Count; T(0,new(200,520),true); T(1,Mid(bs[0]),true); await W(0.1); Dg(0,new(160,520)); await W(0.7); await Shot("cel_luta"); await W(1); P("dois dedos: movendo "+pl.Velocity.Length()+" inimigos "+n+"->"+horde.Enemies.Count+" vida "+hp+"->"+horde.Enemies.Sum(x=>x.Health)); T(0,new(160,520),false); T(1,Mid(bs[0]),false); await W(0.2);
        var mana=pl.Vitals.Mana; await Tap(Mid(bs[3])); P("magia 3 gastou mana "+(mana-pl.Vitals.Mana>0)); var a0=pl.GlobalPosition; await Tap(Mid(bs[10])); await W(0.3); P("esquiva moveu "+a0.DistanceTo(pl.GlobalPosition));
        await Tap(Mid(bs[^2])); await Tap(Mid(Btns(Scene,"Portal").First())); await W(0.6); await Shot("cel_portal"); await W(3); P("portal "+All(Scene).OfType<Interactable>().Count(x=>x.GetType().Name.Contains("Portal")));
        await Tap(Mid(bs[^2])); await Tap(Mid(Btns(Scene,"Opções e sair").First())); await W(0.6); P("opcoes "+((Control)F(hud,"_gameMenu")).Visible+" controles "+tc.Visible); await Shot("cel_opcoes"); await Tap(Mid(Btns(Scene,"Configurações").First())); await W(0.4); await Shot("cel_config");
        ((CharacterAutosave)F(Scene,"_autosave")).SaveEverything(); }
}
