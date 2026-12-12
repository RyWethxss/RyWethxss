using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Item=System.Windows.Forms.ToolStripMenuItem;

namespace Suzul {
partial class Overlay:Window {
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd,int index,int style);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point point);
    public readonly Stage stage=new Stage();
    readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
    readonly DispatcherTimer paint=new DispatcherTimer(), poll=new DispatcherTimer();
    readonly Stopwatch timer=Stopwatch.StartNew();
    readonly Playback source=new Playback();
    IntPtr handle,foreground;
    Item state,hide;
    CancellationTokenSource request;
    bool hidden,hotkey,reading,exiting,busy,attempted;
    int failures;
    double demo=-20, anchor, sampleTime, retry, lastTick;
    double Now { get {return timer.Elapsed.TotalSeconds;} }
    Line[] lines=new Line[0];
    Song song;
    string info="";
    Rect screen;
    public Overlay(bool test){
        verify=test;
        Title="Süzül • Şarkı sözleri";
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=Brushes.Transparent; ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        Focusable=false; IsHitTestVisible=false; Content=stage;Opacity=0;
        stage.StyleData=prefs;
        Position();
        foreground=GetForegroundWindow();
        SourceInitialized+=delegate{
            handle=new WindowInteropHelper(this).Handle;
            SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x80000|0x20|0x80|0x08000000);
            HwndSource.FromHwnd(handle).AddHook(Hook);
            hotkey=RegisterHotKey(handle,100,0x4006,0x78);
            panelKey=RegisterHotKey(handle,101,0x4006,0x79);
            laterKey=RegisterHotKey(handle,102,0x4006,0x76);
            earlierKey=RegisterHotKey(handle,103,0x4006,0x77);
        };
        Loaded+=delegate{
            CreateDistanceLayer();
            Menu();
            paint.Interval=TimeSpan.FromMilliseconds(33);paint.Tick+=Frame;paint.Start();
            poll.Interval=TimeSpan.FromMilliseconds(350);poll.Tick+=Read;poll.Start(); Read(null,null);
            if(verify){demo=Now; Verify();}else if(Environment.GetCommandLineArgs().Contains("--panel"))ShowStudio();
        };
        Closing+=(s,e)=>{if(studio!=null && !studio.ConfirmExit())e.Cancel=true;};
        Closed+=delegate{
            exiting=true; if(distance!=null)distance.Close(); if(studio!=null)studio.Close(); if(panelKey)UnregisterHotKey(handle,101); paint.Stop();poll.Stop();
            if(request!=null)request.Cancel();
            if(hotkey)UnregisterHotKey(handle,100);
            if(laterKey)UnregisterHotKey(handle,102);if(earlierKey)UnregisterHotKey(handle,103);
            tray.Visible=false;tray.Dispose();
        };
    }
    IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==OpenMessage || (msg==0x312 && w.ToInt32()==101)){Dispatcher.BeginInvoke(new Action(ShowStudio));handled=true;}
        if(msg==0x312 && (w.ToInt32()==102||w.ToInt32()==103)){
            Shift(timing.Value+(w.ToInt32()==102?-2:2));handled=true;
        }
        if(msg==0x312 && w.ToInt32()==100){Toggle();handled=true;}
        return IntPtr.Zero;
    }
    Item Button(Forms.ToolStripItemCollection list,string name,Action act){
        var b=new Item(name); b.Click+=delegate{act();};list.Add(b);return b;
    }
    void Toggle(){
        hidden=!hidden;demo=-20;
        if(hidden){Opacity=0;if(distance!=null)distance.Opacity=0;}
        hide.Text=(hidden?"Sözleri göster":"Sözleri gizle")+(hotkey?"    Ctrl+Shift+F9":"");
        Status();
    }
    void Tray(Forms.ContextMenuStrip menu){
        tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
        tray.ContextMenuStrip=menu;tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)Toggle();};
        tray.Text="Süzül";tray.Visible=true;
    }
    void Status(){
        string text=hidden?"Gizli":song==null?"Oynatıcı bekleniyor":!song.Playing?"Duraklatıldı":info;
        if(song!=null && timing.Value!=0)text+="  "+(timing.Value*.1).ToString("+0.0;-0.0;0.0")+" sn";
        if(!timing.Saved)text="Ayar kaydedilemedi";
        state.Text="Süzül   ·   "+text;
        string tip="Süzül  •  "+text;
        if(tray.Text!=tip)tray.Text=tip;
    }
    async void Read(object sender,EventArgs e){
        if(reading || exiting)return;
        reading=true;
        try{
            if(screen!=SystemParameters.WorkArea)Position();
            var revision=generation;
            var player=settings.player;
            Song current=await Task.Run(()=>source.Read(player));
            if(revision!=generation)return;
            if(exiting)return;
            failures=0;
            if((current==null)!=(song==null) || (current!=null && (song.Source!=current.Source || song.Id!=current.Id || (current.Duration>0 && song.Duration<=0)))){
                if(Now-demo>=10){
                    Opacity=0;distance.Opacity=0;pending=null;previous=null;lastFlight=null;
                }
                if(studio!=null)studio.CommitLook();
                song=current;
                ApplyLook(Prefs.ForSong(current));
                if(studio!=null)studio.SongChanged(prefs);
                timing.Track(current);
                if(studio!=null)studio.TrackTiming(timing.Value,current!=null);
                if(request!=null){request.Cancel();request=null;}
                songTone=3;lines=new Line[0];busy=false;attempted=false;retry=0; info="Sözler aranıyor";
            }
            song=current;
            if(song!=null){
                anchor=song.Position;sampleTime=Now;
                if(song.Playing && !busy && (!attempted || (retry>0 && Now>=retry)))Find(song);
            }
            Status();
        }catch{
            if(++failures>2){song=null;lines=new Line[0];if(request!=null)request.Cancel();timing.Track(null);Status();}
        }finally{reading=false;}
    }
    async void Find(Song s){
        if(request!=null)request.Cancel();
        var mine=new CancellationTokenSource();request=mine;
        busy=true;attempted=true;retry=0;info="Sözler aranıyor";Status();
        try{
            var config=settings;
            Line[] result;
            try{result=await Task.Run(()=>Library.Find(config.library,s,mine.Token),mine.Token);}
            catch(IOException){result=new Line[0];}
            catch(UnauthorizedAccessException){result=new Line[0];}
            bool local=result.Length>0;
            mine.Token.ThrowIfCancellationRequested();
            if(!local && config.CanSearch(s))result=await Lyrics.Find(s,mine.Token);
            if(mine.IsCancellationRequested || exiting)return;
            lines=result;
            songTone=Mood.Choose(s.Title,lines);ChooseFace();
            info=lines.Length==0?(config.CanSearch(s)?"Zamanlı söz bulunamadı":"Arşivde söz yok"):local?"Yerel arşiv":lines[0].Approximate?"Yaklaşık satır senkronu":lines.Any(x=>x.Words!=null)?"Kelime senkronu":"Satır senkronu";
        }catch{
            if(!mine.IsCancellationRequested){info="Sözlere ulaşılamadı"; retry=Now+30;}
        }finally{
            if(request==mine){busy=false;request=null;if(!exiting)Status();}
            mine.Dispose();
        }
    }
    bool Live(){return song!=null && song.Playing && lines.Length!=0;}
    static Line Current(Line[] source,double p){
        int i=Array.FindLastIndex(source,x=>x.Time<=p);
        if(i<0 || p>=source[i].End || source[i].Text.Length==0)return null;
        return source[i];
    }
    static Point ToScreenPoint(System.Drawing.Point p){return new Point(p.X,p.Y);}
    async void Verify(){
        await Task.Delay(1450);
        var pt=stage.PointToScreen(new Point(stage.ActualWidth/2,stage.ActualHeight/2));
        var hit=WindowFromPoint(new System.Drawing.Point((int)pt.X,(int)pt.Y));
        Console.WriteLine("noActivate={0} transparentHit={1} hotkey={2} opacity={3} style={4:X} size={5}x{6}",
            GetForegroundWindow()==foreground,hit!=handle,hotkey,Opacity,GetWindowLong(handle,-20),stage.ActualWidth,stage.ActualHeight);
        Console.WriteLine("panelKey={0} meter={1} syncKeys={2} timing={3}",panelKey,meter.Connected,laterKey&&earlierKey,timing.Value);
        var other=new WindowInteropHelper(distance).Handle;
        Console.WriteLine("nextOpacity={0} nextNoFocus={1} nextTransparent={2} zoom={3} theme={4}",distance.Opacity,(GetWindowLong(other,-20)&0x08000000)!=0,(GetWindowLong(other,-20)&0x20)!=0,Stage.Zoom(Now-demo-4.2,upcoming.Lead),prefs.Theme);
        bool done=false;
        Hook(handle,0x312,(IntPtr)100,IntPtr.Zero,ref done);
        Console.WriteLine("hidden={0}",Opacity==0 && distance.Opacity==0 && done);
        Hook(handle,0x312,(IntPtr)100,IntPtr.Zero,ref done);
        Hook(handle,0x312,(IntPtr)101,IntPtr.Zero,ref done);
        await Task.Delay(650);
        Console.WriteLine("settingsOpen={0}",studio!=null && studio.IsLoaded);
        if(studio!=null)studio.Close();
        await Task.Delay(800);
        Console.WriteLine("source={0} synchronized={1} lines={2} busy={3}",song!=null,Live(),lines.Length,busy);
        Close();
    }
}
class Entry {
    [STAThread] public static void Main(string[] args){
        bool verify=args.Contains("--verify");
        bool owner;
        using(var mutex=new Mutex(true,@"Local\SuzulLiveLyrics1"+(verify?"Check":""),out owner)){
            if(!owner){if(!verify)Overlay.BringStudio();return;}
            RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
            var app=new Application();
            app.Run(new Overlay(verify));
        }
    }
}
}
