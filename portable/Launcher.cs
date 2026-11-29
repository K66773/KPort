// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 66773
using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using Microsoft.Win32;
[assembly:System.Reflection.AssemblyTitle("KPort")]
[assembly:System.Reflection.AssemblyProduct("KPort")]
[assembly:System.Reflection.AssemblyVersion("0.3.0.0")]
[assembly:System.Reflection.AssemblyCopyright("Copyright (C) 2026 66773. GPL-3.0-or-later.")]

class KPort {
    static string Root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    static JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=16*1024*1024};
    static Application App; static bool Preview;static string PreviewKind;
    // Set only when setup's shader preparation exited successfully; the launcher then starts the game once.
    static bool AutoStart;
    static T Find<T>(Window w,string n)where T:class{return w.FindName(n)as T;}
    static Dictionary<string,object> Read(string file){return Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(Root,file)));}
    static void Write(string file,object value){File.WriteAllText(Path.Combine(Root,file),Json.Serialize(value));}
    static string Q(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
    static string Sha(string file){using(var h=SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
    static string PackageRoot(){
        if(File.Exists(Path.Combine(Root,"KPort.Backend.exe")))return Root;
        string local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","KPort");
        if(File.Exists(Path.Combine(local,"KPort.Backend.exe")))return local;
        return Root;
    }
    static Process Worker(string action){
        string home=PackageRoot();
        var psi=new ProcessStartInfo(Path.Combine(home,"KPort.Backend.exe"),action){WorkingDirectory=home,UseShellExecute=false,CreateNoWindow=true};
        try{
            var s=Read("selection.json");int multi=Convert.ToInt32(s["multiplier"]);
            bool exp=s.ContainsKey("experimental_mfg")&&Convert.ToBoolean(s["experimental_mfg"]);
            if(multi>2&&exp){
                string cfg=Path.Combine(home,"optional","RTXMFG-Universal.json");
                Directory.CreateDirectory(Path.GetDirectoryName(cfg));
                File.WriteAllText(cfg,"{\"followGame\":false,\"mode\":\"fixed\",\"multiplier\":"+multi+"}");
                psi.EnvironmentVariables["RTX_MFG_CONFIG_PATH"]=cfg;
            }
        }catch(Exception){}
        return Process.Start(psi);
    }
    static bool ActiveWorker(){
        try{var job=Read("worker.json");using(var p=Process.GetProcessById(Convert.ToInt32(job["pid"]))){
            double started=(p.StartTime.ToUniversalTime()-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;
            return !p.HasExited&&Math.Abs(started-Convert.ToDouble(job["started"]))<0.2&&String.Equals(p.MainModule.FileName,Convert.ToString(job["exe"]),StringComparison.OrdinalIgnoreCase);
        }}catch(Exception){return false;}
    }
    static void OpenFolder(string path){Directory.CreateDirectory(path);Process.Start("explorer.exe",Q(path));}
    static Window Window(string file){
        var w=(Window)XamlReader.Parse(File.ReadAllText(Path.Combine(UiDir(),file)));
        Find<Button>(w,"Close").Click+=(s,e)=>w.Close();
        Find<Border>(w,"DragArea").MouseLeftButtonDown+=(s,e)=>{if(!(e.OriginalSource is Button))try{w.DragMove();}catch(InvalidOperationException){}};
        if(File.Exists(Path.Combine(Root,"KPort.ico")))w.Icon=BitmapFrame.Create(new Uri(Path.Combine(Root,"KPort.ico")));
        Present(w);
        return w;
    }
    // Normal start: fade in. --preview: render off screen once to preview-<kind>.png and close.
    static void Present(Window w){
        if(!Preview){FadeIn(w);return;}
        w.Left=-30000;w.Top=-30000;w.WindowStartupLocation=WindowStartupLocation.Manual;w.ShowActivated=false;w.ShowInTaskbar=false;
        w.Loaded+=(s,e)=>w.Dispatcher.BeginInvoke(new Action(()=>{
            w.UpdateLayout();var b=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);b.Render(w);
            var p=new PngBitmapEncoder();p.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(Path.Combine(Root,"preview-"+PreviewKind+".png")))p.Save(f);w.Close();
        }),DispatcherPriority.ApplicationIdle);
    }
    static void FadeIn(Window w){
        var slide=new TranslateTransform(0,16);
        w.Opacity=0;
        w.Loaded+=(s,e)=>{
            var content=w.Content as UIElement;if(content!=null)content.RenderTransform=slide;
            var ease=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
            w.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,1,TimeSpan.FromMilliseconds(260)));
            slide.BeginAnimation(TranslateTransform.YProperty,new System.Windows.Media.Animation.DoubleAnimation(16,0,TimeSpan.FromMilliseconds(380)){EasingFunction=ease});
        };
    }
    // The launcher's look (brushes and control styles) for windows built in code.
    static ResourceDictionary Theme(){
        try{return ((Window)XamlReader.Parse(File.ReadAllText(Path.Combine(UiDir(),"Launcher.xaml")))).Resources;}catch(Exception){return new ResourceDictionary();}
    }
    // UI files come with the package being installed, so an older installation never shows stale windows.
    static string UiDir(){
        string source=PackageSource();
        return source!=null&&File.Exists(Path.Combine(source,"Launcher.xaml"))&&File.Exists(Path.Combine(source,"Setup.xaml"))?source:Root;
    }
    // A package folder that has the launcher's UI files, for a KPort.exe copied somewhere on its own.
    static string UiRoot(){
        if(File.Exists(Path.Combine(Root,"Launcher.xaml")))return Root;
        string home=PackageRoot();
        return File.Exists(Path.Combine(home,"Launcher.xaml"))?home:null;
    }
    static void ValidateGame(string exe){
        using(var f=new BinaryReader(File.OpenRead(exe))){
            if(f.ReadUInt16()!=0x5a4d)throw new Exception("Keine gueltige Spiel-EXE.");f.BaseStream.Position=0x3c;uint pe=f.ReadUInt32();f.BaseStream.Position=pe;
            if(f.ReadUInt32()!=0x4550||f.ReadUInt16()!=0x8664)throw new Exception("Dieses Paket benoetigt die x64-Spielversion.");f.ReadUInt16();
            if(f.ReadUInt32()!=1794606036u)throw new Exception("Dieses Paket benoetigt Spiel-Build 1.0.2.1 (1794606036).");
        }
        string game=Path.GetDirectoryName(exe);
        foreach(string name in new[]{"shaders.rpf","common.rpf","script.rpf","levels.rpf","textures.rpf"})if(!File.Exists(Path.Combine(game,name)))throw new Exception("Spielarchiv fehlt: "+name);
    }
    static bool ValidGame(string exe){try{ValidateGame(exe);return true;}catch(Exception){return false;}}
    // Breadth-first over the usual places, then every fixed drive. Bounded in depth, folder count
    // and time so a huge drive cannot stall setup; the first copy that passes ValidateGame wins.
    static string FindGame(){
        const string exe="game_scarlett_master.exe";
        var known=new List<string>();
        foreach(string home in new[]{Root,PackageRoot(),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","KPort")}){
            try{known.Add(Path.Combine(Convert.ToString(Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(home,"install.json")))["game_dir"]),exe));}catch(Exception){}
        }
        foreach(string k in known)if(ValidGame(k))return k;
        string user=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var roots=new List<string>{Path.Combine(user,"Downloads"),Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Path.Combine(user,"Documents"),Path.Combine(user,"Games")};
        foreach(var d in DriveInfo.GetDrives()){try{if(d.DriveType==DriveType.Fixed&&d.IsReady)roots.Add(d.RootDirectory.FullName);}catch(Exception){}}
        var skip=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"Windows","$Recycle.Bin","System Volume Information","ProgramData","AppData","WindowsApps","node_modules",".git","Recovery","PerfLogs"};
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var deadline=DateTime.UtcNow.AddSeconds(25);int visited=0;
        foreach(string start in roots){
            if(!Directory.Exists(start))continue;
            var queue=new Queue<KeyValuePair<string,int>>();queue.Enqueue(new KeyValuePair<string,int>(start,0));
            while(queue.Count>0&&visited<60000&&DateTime.UtcNow<deadline){
                var item=queue.Dequeue();string dir=item.Key;
                if(!seen.Add(dir.TrimEnd('\\')))continue;visited++;
                string candidate=Path.Combine(dir,exe);
                if(File.Exists(candidate)&&ValidGame(candidate))return candidate;
                if(item.Value>=4)continue;
                try{foreach(string sub in Directory.EnumerateDirectories(dir)){
                    var info=new DirectoryInfo(sub);
                    if(skip.Contains(info.Name)||(info.Attributes&FileAttributes.ReparsePoint)!=0)continue;
                    queue.Enqueue(new KeyValuePair<string,int>(sub,item.Value+1));
                }}catch(Exception){}
            }
        }
        return null;
    }
    static void CopyPackage(string source,string target){
        source=Path.GetFullPath(source).TrimEnd('\\');target=Path.GetFullPath(target).TrimEnd('\\');
        if(String.Equals(source,target,StringComparison.OrdinalIgnoreCase))return;
        if(target.StartsWith(source+"\\",StringComparison.OrdinalIgnoreCase)||source.StartsWith(target+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("Installationsordner darf den Paketordner nicht enthalten oder darin liegen.");
        var manifest=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(source,"manifest.json")));
        var files=(System.Collections.IEnumerable)manifest["files"];
        // Preflight every source before touching an existing installation.
        foreach(Dictionary<string,object> item in files){
            string rel=Convert.ToString(item["path"]);string from=Path.GetFullPath(Path.Combine(source,rel));string to=Path.GetFullPath(Path.Combine(target,rel));
            if(Path.IsPathRooted(rel)||!from.StartsWith(source+"\\",StringComparison.OrdinalIgnoreCase)||!to.StartsWith(target+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("Ungueltiger Paketpfad.");
            if(Sha(from)!=Convert.ToString(item["sha256"]))throw new Exception("Beschaedigte Paketdatei: "+rel);
        }
        Directory.CreateDirectory(target);
        foreach(Dictionary<string,object> item in files){
            string rel=Convert.ToString(item["path"]),from=Path.Combine(source,rel),to=Path.Combine(target,rel);Directory.CreateDirectory(Path.GetDirectoryName(to));
            if(File.Exists(to)&&Sha(to)==Convert.ToString(item["sha256"]))continue;
            File.Copy(from,to+".next",true);if(File.Exists(to))File.Delete(to);File.Move(to+".next",to);
        }
        File.Copy(Path.Combine(source,"manifest.json"),Path.Combine(target,"manifest.json"),true);
    }
    // Where setup copies from: the folder this exe runs in when it is a full package,
    // else the build output. Null when neither exists (a lone copy of an installed launcher).
    static string PackageSource(){
        string here=AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        if(File.Exists(Path.Combine(here,"KPort.Backend.exe"))&&File.Exists(Path.Combine(here,"manifest.json")))return here;
        return null;
    }
    static bool NeedsSetup(){
        if(!File.Exists(Path.Combine(Root,"install.json"))||!File.Exists(Path.Combine(Root,"shader-ready.json")))return true;
        string source=PackageSource();
        if(source==null||String.Equals(Path.GetFullPath(source).TrimEnd('\\'),Path.GetFullPath(Root).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))return false;
        try{return Sha(Path.Combine(source,"manifest.json"))!=Sha(Path.Combine(Root,"manifest.json"));}catch(Exception){return true;}
    }
    static void Shortcut(){
        Type t=Type.GetTypeFromProgID("WScript.Shell");object shell=Activator.CreateInstance(t);
        object shortcut=t.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"KPort.lnk")});
        Type st=shortcut.GetType();st.InvokeMember("TargetPath",System.Reflection.BindingFlags.SetProperty,null,shortcut,new object[]{Path.Combine(Root,"KPort.exe")});
        st.InvokeMember("WorkingDirectory",System.Reflection.BindingFlags.SetProperty,null,shortcut,new object[]{Root});st.InvokeMember("IconLocation",System.Reflection.BindingFlags.SetProperty,null,shortcut,new object[]{Path.Combine(Root,"KPort.ico")});
        st.InvokeMember("Save",System.Reflection.BindingFlags.InvokeMethod,null,shortcut,null);
    }
    static bool Setup(){
        var w=Window("Setup.xaml");bool ready=false,closed=false;Process worker=null;var status=Find<TextBlock>(w,"Status");var install=Find<Button>(w,"Install");var next=Find<Button>(w,"Continue");
        var game=Find<TextBox>(w,"Game");var dest=Find<TextBox>(w,"Destination");
        dest.Text=File.Exists(Path.Combine(Root,"install.json"))?Root:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","KPort");
        try{game.Text=Path.Combine(Convert.ToString(Read("install.json")["game_dir"]),"game_scarlett_master.exe");}catch(Exception){}
        Find<Button>(w,"Browse").Click+=(s,e)=>{var d=new OpenFileDialog{Title="Eigene Spiel-EXE auswaehlen",Filter="Spiel-EXE|game_scarlett_master.exe"};if(d.ShowDialog(w)==true)game.Text=d.FileName;};
        if(!Preview&&!ValidGame(game.Text)){
            status.Text="Spiel wird gesucht ...";install.IsEnabled=false;
            Task.Run(()=>{
                string found=null;try{found=FindGame();}catch(Exception){}
                w.Dispatcher.BeginInvoke(new Action(()=>{
                    if(closed)return;install.IsEnabled=true;
                    if(found!=null){game.Text=found;status.Text="Spiel gefunden. Ein Klick richtet alles ein und startet das Spiel.";}
                    else status.Text="Spiel nicht automatisch gefunden. Bitte die Spiel-EXE selbst auswaehlen.";
                }));
            });
        }else if(!Preview)status.Text="Spiel gefunden. Ein Klick richtet alles ein und startet das Spiel.";
        Find<Button>(w,"Licenses").Click+=(s,e)=>OpenFolder(Path.Combine(Root,"licenses"));
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
        timer.Tick+=(s,e)=>{
            if(worker==null)return;
            try{var state=Read("state.json");status.Text=Convert.ToString(state["message"]);}catch(Exception){}
            if(worker.HasExited){
                Find<ProgressBar>(w,"Progress").IsIndeterminate=false;ready=worker.ExitCode==0;next.IsEnabled=ready;install.IsEnabled=true;
                if(!ready)status.Text+=" / Details: last-error.log";
                worker.Dispose();worker=null;
                if(ready){AutoStart=true;w.Close();}
            }
        };timer.Start();
        install.Click+=async(s,e)=>{
            install.IsEnabled=false;next.IsEnabled=false;ready=false;
            try{
                if(String.IsNullOrWhiteSpace(game.Text))throw new Exception("Bitte zuerst die Spiel-EXE auswaehlen.");
                ValidateGame(game.Text);string source=PackageSource()??Root,target=Path.GetFullPath(dest.Text);bool shortcut=Find<CheckBox>(w,"Shortcut").IsChecked==true;
                status.Text="Paket wird geprueft und installiert ...";Find<ProgressBar>(w,"Progress").IsIndeterminate=true;
                await Task.Run(()=>CopyPackage(source,target));if(closed)return;Root=target;
                Write("install.json",new Dictionary<string,object>{{"game_dir",Path.GetDirectoryName(Path.GetFullPath(game.Text))},{"package_version","0.3.0"}});
                if(shortcut)Shortcut();File.Delete(Path.Combine(Root,"cancel-preparation.flag"));worker=Worker("--prepare");status.Text="Shader werden auf diesem PC vorbereitet ...";
            }catch(Exception ex){status.Text=ex.Message;install.IsEnabled=true;Find<ProgressBar>(w,"Progress").IsIndeterminate=false;}
        };
        next.Click+=(s,e)=>w.Close();w.Closed+=(s,e)=>{closed=true;timer.Stop();if(worker!=null&&!worker.HasExited)try{Worker("--cancel-prepare");}catch(Exception){}};
        w.ShowDialog();return ready;
    }
    static readonly string[] BindActions=new string[]{"MoveUp","MoveDown","MoveLeft","MoveRight","RT","LT","A","B","X","Y","LB","RB","LS","RS","Menu","View","DpadUp","DpadDown","DpadLeft","DpadRight","VehicleRT","VehicleLT","VehicleMoveUp","VehicleMoveDown","VehicleA","VehicleB","VehicleX","VehicleLS","VehicleDpadRight","VehicleRB","VehicleLB"};
    static readonly string[] BindLabels=new string[]{"Zu Fuss: vorwaerts","Zu Fuss: zurueck","Zu Fuss: links","Zu Fuss: rechts","Schiessen","Zielen","Springen / Bestaetigen","Ducken / Zurueck","Nachladen","Ein- und Aussteigen","Waffenrad","Deckung","Sprint","Rueckblick","Pause","Kamera","Telefon","Charakter","Links","Interaktion","Auto: Gas","Auto: Bremse","Auto: Stick vor","Auto: Stick zurueck","Auto: Handbremse","Auto: Zurueck","Auto: X","Auto: Hupe","Auto: Licht","Auto: RB","Auto: LB"};
    static readonly string[][] KeyRows=new string[][]{new[]{"Esc","1","2","3","4","5","6","7","8","9","0"},new[]{"Q","W","E","R","T","Y","U","I","O","P"},new[]{"A","S","D","F","G","H","J","K","L"},new[]{"Shift","Z","X","C","V","B","N","M"},new[]{"Ctrl","Alt","Space","Enter","Tab","Backspace"},new[]{"Up","Down","Left","Right","Mouse1","Mouse2","Mouse3"}};
    static List<string> BindingFiles(){
        var files=new List<string>();
        Action<string> add=p=>{if(!String.IsNullOrEmpty(p)){p=Path.GetFullPath(p);if(!files.Exists(x=>String.Equals(x,p,StringComparison.OrdinalIgnoreCase)))files.Add(p);}};
        add(Path.Combine(PackageRoot(),"pc-controls-v2.ini"));
        add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KPort","pc-controls-v2.ini"));
        add(Path.Combine(Root,"pc-controls-v2.ini"));
        return files;
    }
    static Dictionary<string,string> ReadBindings(){
        var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(string key in BindActions)map[key]="";
        map["Enabled"]="1";map["Sensitivity"]="0.135";
        string source=null;
        foreach(string file in BindingFiles())if(File.Exists(file)){source=file;break;}
        if(source==null){
            string fallback=Path.Combine(PackageRoot(),"pc-controls-default-v2.ini");
            if(!File.Exists(fallback))fallback=Path.Combine(Root,"pc-controls-default-v2.ini");
            if(File.Exists(fallback))source=fallback;
        }
        if(source!=null)foreach(string raw in File.ReadAllLines(source)){
            string line=raw;int hash=line.IndexOf('#');if(hash>=0)line=line.Substring(0,hash);
            int at=line.IndexOf('=');if(at<0)continue;
            map[line.Substring(0,at).Trim()]=line.Substring(at+1).Trim();
        }
        return map;
    }
    static string Bound(Dictionary<string,string> map,string key){return map.ContainsKey(key)?map[key]:"";}
    static bool BrokenSprintMap(Dictionary<string,string> map){
        return Bound(map,"Sprint")=="Shift"&&Bound(map,"LS")=="Ctrl"&&Bound(map,"A")=="Enter"&&Bound(map,"X")=="Space"&&Bound(map,"B")=="R, Backspace";
    }
    static void RepairSprintMap(Dictionary<string,string> map){
        if(!BrokenSprintMap(map))return;
        map["A"]="Space, Enter";map["B"]="Ctrl, Backspace";map["X"]="R";map["LS"]="Shift";
        map["VehicleRB"]="";map["VehicleLB"]="";map["VehicleX"]="";map["VehicleA"]="Space";
        map.Remove("Sprint");
    }
    static void WriteBindings(Dictionary<string,string> map){
        var lines=new List<string>();
        lines.Add("# Live reload. The launcher keyboard layout writes this file; a running game reads it again.");
        lines.Add("Enabled = "+(map.ContainsKey("Enabled")?map["Enabled"]:"1"));
        lines.Add("Sensitivity = "+(map.ContainsKey("Sensitivity")?map["Sensitivity"]:"0.135"));
        foreach(string key in BindActions)lines.Add(key+" = "+(map.ContainsKey(key)?map[key]:""));
        foreach(var pair in map)if(pair.Key!="Enabled"&&pair.Key!="Sensitivity"&&pair.Key!="Sprint"&&Array.IndexOf(BindActions,pair.Key)<0)lines.Add(pair.Key+" = "+pair.Value);
        string text=String.Join(Environment.NewLine,lines.ToArray())+Environment.NewLine;
        foreach(string file in BindingFiles()){
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp=file+".next";File.WriteAllText(tmp,text);if(File.Exists(file))File.Delete(file);File.Move(tmp,file);
        }
    }
    static void Keys(){
        var map=ReadBindings();bool repair=BrokenSprintMap(map);RepairSprintMap(map);map["Enabled"]="1";WriteBindings(map);
        int selected=0;bool filling=false;
        Func<byte,byte,byte,SolidColorBrush> rgb=(r,g,b)=>new SolidColorBrush(Color.FromRgb(r,g,b));
        var w=new Window{Title="KPort / Tastatur-Layout",Width=1004,Height=724,WindowStartupLocation=WindowStartupLocation.CenterScreen,WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,Foreground=rgb(255,243,230),FontFamily=new FontFamily("Segoe UI")};
        w.Resources=Theme();
        if(File.Exists(Path.Combine(Root,"KPort.ico")))w.Icon=BitmapFrame.Create(new Uri(Path.Combine(Root,"KPort.ico")));
        var frame=new Border{Margin=new Thickness(12),CornerRadius=new CornerRadius(16),Background=rgb(16,15,25),BorderBrush=rgb(64,53,79),BorderThickness=new Thickness(1),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=24,ShadowDepth=0,Opacity=0.55}};
        var root=new Grid();root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(58)});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(52)});
        var bar=new Border{Background=rgb(20,17,29),CornerRadius=new CornerRadius(16,16,0,0),Padding=new Thickness(26,0,12,0)};
        var barDock=new DockPanel();
        var close=new Button{Content="✕",Width=40,Height=34,Padding=new Thickness(0),FontSize=14};close.SetResourceReference(FrameworkElement.StyleProperty,"Ghost");close.Click+=(s,e)=>w.Close();
        DockPanel.SetDock(close,Dock.Right);barDock.Children.Add(close);
        var title=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        title.Children.Add(new TextBlock{Text="KPORT",FontWeight=FontWeights.Bold,FontSize=18});
        title.Children.Add(new TextBlock{Text="TASTATUR-LAYOUT",FontWeight=FontWeights.SemiBold,FontSize=11,Foreground=rgb(143,131,153),Margin=new Thickness(12,3,0,0),VerticalAlignment=VerticalAlignment.Center});
        barDock.Children.Add(title);bar.Child=barDock;
        bar.MouseLeftButtonDown+=(s,e)=>{if(!(e.OriginalSource is Button))try{w.DragMove();}catch(InvalidOperationException){}};
        Grid.SetRow(bar,0);root.Children.Add(bar);
        var head=new TextBlock{Text="Aktion links wählen, dann rechts die Tasten an- oder abwählen. Ein laufendes Spiel liest die Datei sofort neu. Sprint liegt auf der linken Stick-Taste.",Margin=new Thickness(26,16,26,12),TextWrapping=TextWrapping.Wrap,Foreground=rgb(184,170,189),FontSize=12};
        Grid.SetRow(head,1);root.Children.Add(head);
        var body=new Grid{Margin=new Thickness(26,0,26,10)};body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(330)});body.ColumnDefinitions.Add(new ColumnDefinition());
        var list=new ListBox{Background=rgb(26,23,38),Foreground=rgb(255,243,230),BorderThickness=new Thickness(0),Padding=new Thickness(6)};
        list.ItemContainerStyle=(Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ListBoxItem'><Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='#F4E8EE'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'><Border x:Name='B' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Background='Transparent' CornerRadius='8' Padding='12,8' Margin='0,1'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#22FFFFFF'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='B' Property='Background' Value='#55E58BB4'/><Setter Property='Foreground' Value='#FFFFFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        var listFrame=new Border{CornerRadius=new CornerRadius(12),Background=rgb(26,23,38),Padding=new Thickness(4),Child=list};
        var keyButtons=new List<Button>();
        Action paintKeys=()=>{
            var bound=new List<string>();
            foreach(string part in (map.ContainsKey(BindActions[selected])?map[BindActions[selected]]:"").Split(',')){string t=part.Trim();if(t.Length>0)bound.Add(t);}
            foreach(Button k in keyButtons){bool on=bound.Exists(x=>String.Equals(x,(string)k.Tag,StringComparison.OrdinalIgnoreCase));k.Background=on?rgb(229,139,180):rgb(38,34,54);k.Foreground=on?rgb(33,20,37):rgb(255,243,230);}
        };
        Action refresh=()=>{
            filling=true;list.Items.Clear();
            for(int i=0;i<BindActions.Length;i++){
                string value=map.ContainsKey(BindActions[i])?map[BindActions[i]]:"";
                var row=new DockPanel{LastChildFill=true};
                var val=new TextBlock{Text=value.Length==0?"–":value,Foreground=rgb(244,160,198),FontWeight=FontWeights.SemiBold,Margin=new Thickness(12,0,0,0)};DockPanel.SetDock(val,Dock.Right);
                row.Children.Add(val);row.Children.Add(new TextBlock{Text=BindLabels[i],TextTrimming=TextTrimming.CharacterEllipsis});
                list.Items.Add(new ListBoxItem{Content=row,HorizontalContentAlignment=HorizontalAlignment.Stretch});
            }
            list.SelectedIndex=selected;filling=false;paintKeys();
        };
        list.SelectionChanged+=(s,e)=>{if(!filling&&list.SelectedIndex>=0){selected=list.SelectedIndex;paintKeys();}};
        Grid.SetColumn(listFrame,0);body.Children.Add(listFrame);
        var keys=new StackPanel{Margin=new Thickness(18,4,0,0)};
        Action<string> toggle=token=>{
            var parts=new List<string>();
            foreach(string part in (map.ContainsKey(BindActions[selected])?map[BindActions[selected]]:"").Split(',')){string t=part.Trim();if(t.Length>0&&!parts.Exists(x=>String.Equals(x,t,StringComparison.OrdinalIgnoreCase)))parts.Add(t);}
            if(parts.Exists(x=>String.Equals(x,token,StringComparison.OrdinalIgnoreCase)))parts.RemoveAll(x=>String.Equals(x,token,StringComparison.OrdinalIgnoreCase));
            else parts.Add(token);
            map[BindActions[selected]]=String.Join(", ",parts.ToArray());
            WriteBindings(map);refresh();
        };
        foreach(string[] row in KeyRows){
            var line=new WrapPanel{Margin=new Thickness(0,0,0,6)};
            foreach(string token in row){
                var key=new Button{Content=token,Tag=token,MinWidth=token.Length>2?74:44,Height=42,Margin=new Thickness(0,0,6,0),Padding=new Thickness(10,0,10,0)};
                string captured=token;key.Click+=(s,e)=>toggle(captured);line.Children.Add(key);keyButtons.Add(key);
            }
            keys.Children.Add(line);
        }
        var sens=new Slider{Minimum=0.02,Maximum=0.60,Value=0.135,TickFrequency=0.01,IsSnapToTickEnabled=true,Margin=new Thickness(0,12,0,0)};
        double parsed;if(Double.TryParse((map.ContainsKey("Sensitivity")?map["Sensitivity"]:"0.135").Replace(',','.'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out parsed))sens.Value=Math.Min(0.60,Math.Max(0.02,parsed));
        var sensLabel=new TextBlock{Margin=new Thickness(0,8,0,0)};
        Action showSens=()=>{sensLabel.Text="Maus-Empfindlichkeit  "+sens.Value.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture);};
        showSens();
        sens.ValueChanged+=(s,e)=>{map["Sensitivity"]=sens.Value.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture);showSens();WriteBindings(map);};
        var clear=new Button{Content="Tasten der Aktion löschen",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,14,0,0)};
        clear.Click+=(s,e)=>{map[BindActions[selected]]="";WriteBindings(map);refresh();};
        var sensBox=new Border{CornerRadius=new CornerRadius(12),Background=rgb(26,23,38),Padding=new Thickness(16,12,16,14),Margin=new Thickness(0,10,0,0)};
        var sensStack=new StackPanel();sensStack.Children.Add(sensLabel);sensStack.Children.Add(sens);sensBox.Child=sensStack;
        sens.Margin=new Thickness(0,8,0,0);sensLabel.Margin=new Thickness(0);sensLabel.FontWeight=FontWeights.SemiBold;
        keys.Children.Add(sensBox);keys.Children.Add(clear);
        var scroller=new ScrollViewer{Content=keys,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Grid.SetColumn(scroller,1);body.Children.Add(scroller);
        Grid.SetRow(body,2);root.Children.Add(body);
        var footBar=new Border{Background=rgb(20,17,29),CornerRadius=new CornerRadius(0,0,16,16),Padding=new Thickness(26,0,26,0)};
        var foot=new TextBlock{Foreground=rgb(205,191,210),TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,FontSize=12};
        foot.Text=repair?"Die alte Sprint-Zeile war wirkungslos. Shift ist jetzt Sprint, Leertaste ist Springen, R ist Nachladen.":"Gespeichert unter pc-controls-v2.ini. Im Spiel gilt die Datei sofort.";
        footBar.Child=foot;Grid.SetRow(footBar,3);root.Children.Add(footBar);
        refresh();
        frame.Child=root;w.Content=frame;Present(w);w.ShowDialog();
    }
    class SaveSlot { public string Id, Name; public int Percent; }
    static string SaveIndexPath(){return Path.Combine(Root,"userdata","saves.txt");}
    static string StoryDir(){return Path.Combine(Root,"userdata","story");}
    static string SlotDir(string id){return Path.Combine(Root,"userdata","slots",id);}
    static List<SaveSlot> ReadSaves(out string selected){
        var list=new List<SaveSlot>();selected="aktuell";
        if(!File.Exists(SaveIndexPath()))return list;
        foreach(string raw in File.ReadAllLines(SaveIndexPath())){
            if(raw.StartsWith("selected=")){selected=raw.Substring(9).Trim();continue;}
            string[] p=raw.Split('\t');if(p.Length<3)continue;
            int pct;if(!Int32.TryParse(p[2],out pct))pct=0;
            list.Add(new SaveSlot{Id=p[0],Name=p[1],Percent=Math.Max(0,Math.Min(100,pct))});
        }
        return list;
    }
    static void WriteSaves(List<SaveSlot> list,string selected){
        Directory.CreateDirectory(Path.Combine(Root,"userdata"));
        var lines=new List<string>();lines.Add("selected="+selected);
        foreach(SaveSlot s in list)lines.Add(s.Id+"\t"+s.Name+"\t"+s.Percent);
        string path=SaveIndexPath(),tmp=path+".next";
        File.WriteAllText(tmp,String.Join(Environment.NewLine,lines.ToArray())+Environment.NewLine);
        if(File.Exists(path))File.Delete(path);File.Move(tmp,path);
    }
    static void EnsureSaves(){
        Directory.CreateDirectory(StoryDir());
        if(File.Exists(SaveIndexPath()))return;
        var list=new List<SaveSlot>();
        list.Add(new SaveSlot{Id="aktuell",Name="Aktueller Stand",Percent=0});
        WriteSaves(list,"aktuell");
    }
    static bool GameRunning(){return System.Diagnostics.Process.GetProcessesByName("KPort-NVIDIA").Length>0;}
    static bool SwitchSave(string id){
        EnsureSaves();string selected;var list=ReadSaves(out selected);
        if(String.Equals(id,selected,StringComparison.OrdinalIgnoreCase))return true;
        if(!list.Exists(s=>String.Equals(s.Id,id,StringComparison.OrdinalIgnoreCase)))return false;
        if(GameRunning())return false;
        string story=StoryDir(),park=SlotDir(selected),next=SlotDir(id);
        Directory.CreateDirectory(Path.GetDirectoryName(park));
        if(Directory.Exists(park))Directory.Delete(park,true);
        if(Directory.Exists(story))Directory.Move(story,park);
        if(Directory.Exists(next))Directory.Move(next,story);else Directory.CreateDirectory(story);
        WriteSaves(list,id);
        return true;
    }
    static void Saves(){
        EnsureSaves();string selected;var list=ReadSaves(out selected);int index=0;
        for(int i=0;i<list.Count;i++)if(String.Equals(list[i].Id,selected,StringComparison.OrdinalIgnoreCase))index=i;
        bool filling=false;
        Func<byte,byte,byte,SolidColorBrush> rgb=(r,g,b)=>new SolidColorBrush(Color.FromRgb(r,g,b));
        var w=new Window{Title="KPort / Spielstände",Width=860,Height=620,WindowStartupLocation=WindowStartupLocation.CenterScreen,WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,Foreground=rgb(255,243,230),FontFamily=new FontFamily("Segoe UI")};
        w.Resources=Theme();
        if(File.Exists(Path.Combine(Root,"KPort.ico")))w.Icon=BitmapFrame.Create(new Uri(Path.Combine(Root,"KPort.ico")));
        var frame=new Border{Margin=new Thickness(12),CornerRadius=new CornerRadius(16),Background=rgb(16,15,25),BorderBrush=rgb(64,53,79),BorderThickness=new Thickness(1),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=24,ShadowDepth=0,Opacity=0.55}};
        var root=new Grid();root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(58)});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(52)});
        var bar=new Border{Background=rgb(20,17,29),CornerRadius=new CornerRadius(16,16,0,0),Padding=new Thickness(26,0,12,0)};
        var barDock=new DockPanel();
        var close=new Button{Content="✕",Width=40,Height=34,Padding=new Thickness(0),FontSize=14};close.SetResourceReference(FrameworkElement.StyleProperty,"Ghost");close.Click+=(s,e)=>w.Close();
        DockPanel.SetDock(close,Dock.Right);barDock.Children.Add(close);
        var title=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        title.Children.Add(new TextBlock{Text="KPORT",FontWeight=FontWeights.Bold,FontSize=18});
        title.Children.Add(new TextBlock{Text="SPIELSTÄNDE",FontWeight=FontWeights.SemiBold,FontSize=11,Foreground=rgb(143,131,153),Margin=new Thickness(12,3,0,0),VerticalAlignment=VerticalAlignment.Center});
        barDock.Children.Add(title);bar.Child=barDock;
        bar.MouseLeftButtonDown+=(s,e)=>{if(!(e.OriginalSource is Button))try{w.DragMove();}catch(InvalidOperationException){}};
        Grid.SetRow(bar,0);root.Children.Add(bar);
        var head=new TextBlock{Text="Links den Stand wählen. Der markierte Stand ist der, den der nächste Start lädt. Plus legt ein leeres Spiel an: Ersteinrichtung, Logo und Sprache.",Margin=new Thickness(26,16,26,12),TextWrapping=TextWrapping.Wrap,Foreground=rgb(184,170,189),FontSize=12};
        Grid.SetRow(head,1);root.Children.Add(head);
        var body=new Grid{Margin=new Thickness(26,0,26,10)};body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(420)});body.ColumnDefinitions.Add(new ColumnDefinition());
        var box=new ListBox{Background=rgb(26,23,38),Foreground=rgb(255,243,230),BorderThickness=new Thickness(0),Padding=new Thickness(6)};
        box.ItemContainerStyle=(Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ListBoxItem'><Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='#F4E8EE'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'><Border x:Name='B' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Background='Transparent' CornerRadius='8' Padding='12,8' Margin='0,1'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#22FFFFFF'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='B' Property='Background' Value='#55E58BB4'/><Setter Property='Foreground' Value='#FFFFFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        var listFrame=new Border{CornerRadius=new CornerRadius(12),Background=rgb(26,23,38),Padding=new Thickness(4),Child=box};
        var detail=new TextBlock{FontSize=28,FontWeight=FontWeights.Bold,Margin=new Thickness(28,8,0,0)};
        var detailSub=new TextBlock{Foreground=rgb(184,170,189),FontSize=13,Margin=new Thickness(28,8,0,0),TextWrapping=TextWrapping.Wrap};
        Action refresh=()=>{
            filling=true;list=ReadSaves(out selected);box.Items.Clear();index=0;
            for(int i=0;i<list.Count;i++){
                if(String.Equals(list[i].Id,selected,StringComparison.OrdinalIgnoreCase))index=i;
                var row=new DockPanel{LastChildFill=true};
                var pct=new TextBlock{Text=list[i].Percent+" %",Foreground=rgb(244,160,198),FontWeight=FontWeights.SemiBold,Margin=new Thickness(12,0,0,0)};DockPanel.SetDock(pct,Dock.Right);
                string mark=String.Equals(list[i].Id,selected,StringComparison.OrdinalIgnoreCase)?"ausgewählt":"";
                var name=new StackPanel();
                name.Children.Add(new TextBlock{Text=list[i].Name,FontWeight=FontWeights.SemiBold});
                if(mark.Length>0)name.Children.Add(new TextBlock{Text=mark,Foreground=rgb(244,160,198),FontSize=11});
                row.Children.Add(pct);row.Children.Add(name);
                box.Items.Add(new ListBoxItem{Content=row,HorizontalContentAlignment=HorizontalAlignment.Stretch,Tag=list[i].Id});
            }
            box.SelectedIndex=index;filling=false;
            if(list.Count>0){detail.Text=list[index].Percent+" %";detailSub.Text=list[index].Name+(String.Equals(list[index].Id,selected,StringComparison.OrdinalIgnoreCase)?"  ·  wird beim nächsten Start geladen":"");}
        };
        box.SelectionChanged+=(s,e)=>{
            if(filling||box.SelectedIndex<0)return;
            var item=box.SelectedItem as ListBoxItem;if(item==null)return;
            try{if(!SwitchSave((string)item.Tag))detailSub.Text="Spiel läuft. Der Stand bleibt liegen und wird erst nach dem Beenden gewechselt.";else refresh();}catch(Exception ex){detailSub.Text=ex.Message;}
        };
        var plus=new Button{Content="+  Neues Spiel",Height=52,Margin=new Thickness(28,28,0,0),FontWeight=FontWeights.Bold,FontSize=14,HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(18,0,18,0)};
        plus.Click+=(s,e)=>{
            try{
                EnsureSaves();string cur;var now=ReadSaves(out cur);
                string id="neu-"+DateTime.Now.ToString("yyyyMMddHHmmss");
                Directory.CreateDirectory(SlotDir(id));
                now.Add(new SaveSlot{Id=id,Name="Neues Spiel",Percent=0});
                WriteSaves(now,cur);SwitchSave(id);refresh();
            }catch(Exception ex){detailSub.Text=ex.Message;}
        };
        var side=new StackPanel();side.Children.Add(detail);side.Children.Add(detailSub);side.Children.Add(plus);
        Grid.SetColumn(listFrame,0);body.Children.Add(listFrame);Grid.SetColumn(side,1);body.Children.Add(side);
        Grid.SetRow(body,2);root.Children.Add(body);
        var footBar=new Border{Background=rgb(20,17,29),CornerRadius=new CornerRadius(0,0,16,16),Padding=new Thickness(26,0,26,0)};
        var foot=new TextBlock{Foreground=rgb(205,191,210),TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,FontSize=12,Text="Der markierte Stand liegt in userdata\\story. Ein neues Spiel ist ein leerer Ordner."};
        footBar.Child=foot;Grid.SetRow(footBar,3);root.Children.Add(footBar);
        refresh();frame.Child=root;w.Content=frame;Present(w);w.ShowDialog();
    }
    static void Launcher(){
        try{var ready=ReadBindings();RepairSprintMap(ready);WriteBindings(ready);}catch(Exception ex){try{File.WriteAllText(Path.Combine(Root,"launcher-error.log"),ex.ToString());}catch(Exception){}}
        var w=Window("Launcher.xaml");var status=Find<TextBlock>(w,"Status");var start=Find<Button>(w,"Start");var mode=Find<ComboBox>(w,"Mode");var trainer=Find<CheckBox>(w,"Trainer");var keyboard=Find<CheckBox>(w,"Keyboard");var experimental=Find<CheckBox>(w,"Experimental");
        try{var h=Read("hardware.json");Find<TextBlock>(w,"Hardware").Text=Convert.ToString(h["gpu"])+" / "+Convert.ToString(h["vram_mib"])+" MiB VRAM / Treiber "+Convert.ToString(h["driver"]);}catch(Exception){}
        try{var s=Read("selection.json");int multi=Convert.ToInt32(s["multiplier"]);mode.SelectedIndex=multi==6?4:multi==4?3:multi==3?2:multi==2?1:0;trainer.IsChecked=Convert.ToBoolean(s["trainer"]);keyboard.IsChecked=Convert.ToBoolean(s["keyboard"]);experimental.IsChecked=s.ContainsKey("experimental_mfg")&&Convert.ToBoolean(s["experimental_mfg"]);}catch(Exception){}
        Find<Button>(w,"Controls").Click+=(s,e)=>Keys();
        Find<Button>(w,"Reports").Click+=(s,e)=>OpenFolder(Path.Combine(Root,"sessions"));Find<Button>(w,"Saves").Click+=(s,e)=>Saves();
        Process worker=null;bool loaded=false;
        Action save=()=>{int[] multipliers={1,2,3,4,6};Write("selection.json",new Dictionary<string,object>{{"profile","nvidia"},{"multiplier",multipliers[Math.Max(0,mode.SelectedIndex)]},{"trainer",trainer.IsChecked==true},{"keyboard",keyboard.IsChecked==true},{"experimental_mfg",experimental.IsChecked==true}});};
        RoutedEventHandler changed=(s,e)=>{
            if(!loaded||Preview)return;
            try{save();if(s==trainer)status.Text=trainer.IsChecked==true?"Mod-Menue an: F4 oeffnet es im Spiel.":"Mod-Menue aus: wird beim naechsten Start nicht geladen.";}
            catch(Exception ex){status.Text=ex.Message;}
        };
        foreach(var box in new[]{trainer,keyboard,experimental}){box.Checked+=changed;box.Unchecked+=changed;}
        mode.SelectionChanged+=(s,e)=>changed(s,null);
        var retranslate=Find<Button>(w,"Retranslate");
        Find<Button>(w,"Setup").Click+=(s,e)=>{if(start.IsEnabled&&Setup()&&AutoStart){AutoStart=false;start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}};
        retranslate.Click+=(s,e)=>{
            if(!start.IsEnabled){status.Text="Erst warten, bis Spiel oder Shader-Vorbereitung fertig sind.";return;}
            try{save();start.IsEnabled=false;retranslate.IsEnabled=false;status.Text="Alter Shader-Cache wird geloescht ...";
                Task.Run(()=>{
                    try{
                        // preload resumes whatever is already in the cache, so a fresh translation has to remove it first.
                        string cache=Path.Combine(Root,"cache");if(Directory.Exists(cache))Directory.Delete(cache,true);
                        string ready=Path.Combine(Root,"shader-ready.json");if(File.Exists(ready))File.Delete(ready);
                        w.Dispatcher.BeginInvoke(new Action(()=>{
                            try{string flag=Path.Combine(Root,"cancel-preparation.flag");if(File.Exists(flag))File.Delete(flag);
                                worker=Worker("--prepare");status.Text="Shader werden neu uebersetzt ...";}
                            catch(Exception ex){status.Text=ex.Message;start.IsEnabled=true;retranslate.IsEnabled=true;}
                        }));
                    }catch(Exception ex){w.Dispatcher.BeginInvoke(new Action(()=>{status.Text=ex.Message;start.IsEnabled=true;retranslate.IsEnabled=true;}));}
                });
            }catch(Exception ex){status.Text=ex.Message;start.IsEnabled=true;retranslate.IsEnabled=true;}
        };
        w.Loaded+=(s,e)=>{loaded=true;if(AutoStart&&!Preview){AutoStart=false;start.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}};
        start.Click+=(s,e)=>{
            try{save();
                var map=ReadBindings();RepairSprintMap(map);if(keyboard.IsChecked==true)map["Enabled"]="1";WriteBindings(map);
                worker=Worker("--start");status.Text="Start wird geprueft ...";start.IsEnabled=false;
            }catch(Exception ex){status.Text=ex.Message;start.IsEnabled=true;}
        };
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=(s,e)=>{
            try{var state=Read("state.json");status.Text=Convert.ToString(state["message"]);bool idle=!(Convert.ToBoolean(state["running"])&&ActiveWorker())&&(worker==null||worker.HasExited);start.IsEnabled=idle;retranslate.IsEnabled=idle;}catch(Exception){}
            if(worker!=null&&worker.HasExited){start.IsEnabled=true;worker.Dispose();worker=null;}
        };timer.Start();w.Closed+=(s,e)=>timer.Stop();w.ShowDialog();
    }
    [STAThread] static int Main(string[] args){
        Preview=Array.IndexOf(args,"--preview")>=0;PreviewKind=Array.IndexOf(args,"--setup")>=0?"setup":Array.IndexOf(args,"--keys")>=0?"keys":"launcher";
        try{
            if(args.Length==3&&args[0]=="--test-copy"){CopyPackage(args[1],args[2]);return 0;}
            if(args.Length==2&&args[0]=="--test-find"){string found=FindGame();File.WriteAllText(args[1],found??"");return found==null?2:0;}
            if(Array.IndexOf(args,"--check")>=0){XamlReader.Parse(File.ReadAllText(Path.Combine(Root,"Launcher.xaml")));XamlReader.Parse(File.ReadAllText(Path.Combine(Root,"Setup.xaml")));return 0;}
            App=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            if(!Preview){
                string ui=UiRoot();
                if(ui==null){MessageBox.Show("KPort ist hier nicht vollständig. Bitte KPort aus dem Installationsordner starten oder das Paket neu einrichten.","KPort");App.Shutdown();return 1;}
                Root=ui;
            }
            if(Preview){if(PreviewKind=="setup")Setup();else if(PreviewKind=="keys")Keys();else Launcher();App.Shutdown();return 0;}
            if(NeedsSetup()||Array.IndexOf(args,"--setup")>=0){if(!Setup()){App.Shutdown();return 0;}}
            Launcher();App.Shutdown();return 0;
        }catch(Exception e){File.WriteAllText(Path.Combine(Root,"launcher-error.log"),e.ToString());if(!Preview&&Array.IndexOf(args,"--test-copy")<0)MessageBox.Show(e.Message,"KPort");return 1;}
    }
}
