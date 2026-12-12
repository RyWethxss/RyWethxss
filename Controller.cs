using System;
using System.Windows;
using System.Windows.Interop;
using System.Linq;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;
using Item=System.Windows.Forms.ToolStripMenuItem;
namespace Suzul {
partial class Overlay {
    const int OpenMessage=0x8000+362;
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cl,string name);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    public static void BringStudio(){
        var h=FindWindow(null,"Süzül • Şarkı sözleri");
        if(h!=IntPtr.Zero)PostMessage(h,OpenMessage,IntPtr.Zero,IntPtr.Zero);
    }
    readonly bool verify;
    public static Line[] Demo(){return new[]{
        new Line{Time=0,End=4.2,Text="Yıldızlar usulca süzülür",Words=new double[]{0,.82,1.48}},
        new Line{Time=4.2,End=7.1,Text="Gökyüzü bir adım ötede",Words=new double[]{4.2,4.82,5.14,5.6}}
    };}
    readonly Line[] sample=Demo();
    readonly Line interlude=new Line{Text="",Interlude=true};
    readonly Meter meter=new Meter();
    readonly Random random=new Random();
    Prefs prefs=Prefs.Load();
    bool panelKey;
    Studio studio;
    Line previous;
    double u=.5,v=.5,a=.5;
    bool reposition=true;
    void Position(){
        screen=SystemParameters.WorkArea;
        Width=Math.Min(820,screen.Width*.8);
        Height=Math.Max(248,Math.Min(345,prefs.Size*6.9))+Width*Math.Sin(Math.Abs(prefs.Tilt)*Math.PI/180);
        if(distance!=null){distance.Width=Width;distance.Height=Height;upcoming.StyleData=prefs;pending=null;}
        reposition=true;
    }
    void ShowStudio(){
        if(studio==null){
            studio=new Studio(prefs,p=>{ApplyLook(p);},Preview,
                ()=>hidden?"Gizli":song==null?"Oynatıcı bekleniyor":!song.Playing?"Duraklatıldı":info,verify);
            studio.Attach(this);
            studio.SetupTiming(timing.Value,timing.Available,Shift,Nearby,LineTapped);
            studio.Closed+=delegate{studio=null;};
            if(verify){studio.ShowActivated=false;studio.Opacity=0;}
            studio.Show();
        }
        studio.WindowState=WindowState.Normal;if(!verify)studio.Activate();
    }
    void Preview(){if(hidden)Toggle();demo=Now;}
    void Menu(){
        var menu=new Forms.ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=false};
        var list=menu.Items;
        state=new Item("Süzül   ·   Spotify bekleniyor"){Enabled=false};list.Add(state);
        list.Add(new Forms.ToolStripSeparator());
        Button(list,"Görünümü ayarla"+(panelKey?"    Ctrl+Shift+F10":""),ShowStudio);
        hide=Button(list,"Sözleri gizle"+(hotkey?"    Ctrl+Shift+F9":""),Toggle);
        Button(list,"Ekranda dene   ·   10 sn",Preview);
        list.Add(new Forms.ToolStripSeparator());
        Button(list,"Bu parçada 0,2 sn geciktir"+(laterKey?"    Ctrl+Shift+F7":""),()=>Shift(timing.Value-2));
        Button(list,"Bu parçada 0,2 sn öne al"+(earlierKey?"    Ctrl+Shift+F8":""),()=>Shift(timing.Value+2));
        Button(list,"Parça zamanını sıfırla",()=>Shift(0));
        Button(list,"Sözleri yeniden ara",delegate{if(song!=null)Find(song);});
        Button(list,"Süzül’den çık",Close);
        Tray(menu);
    }
    public static bool Gap(Line[] all,double pos,double duration){
        if(all.Length==0)return true;
        int n=Array.FindLastIndex(all,x=>x.Time<=pos && x.Text.Length>0);
        int m=Array.FindIndex(all,x=>x.Time>pos && x.Text.Length>0);
        double from=n<0?0:all[n].End,to=m<0?(duration>0?duration:pos+20):all[m].Time;
        return pos>=from && to-from>=2.8 && to-pos>.32;
    }
    Window distance;
    readonly Stage upcoming=new Stage();
    Line pending,lastFlight;
    double fu=.5,fv=.5,fa=.5;
    double holdU,holdV,holdA;
    int songTone=3;
    void CreateDistanceLayer(){
        distance=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
            Background=System.Windows.Media.Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,
            Topmost=true,Focusable=false,IsHitTestVisible=false,Width=Width,Height=Height,Content=upcoming,Opacity=0};
        upcoming.StyleData=prefs;
        distance.SourceInitialized+=delegate{
            var h=new WindowInteropHelper(distance).Handle;
            SetWindowLong(h,-20,GetWindowLong(h,-20)|0x80000|0x20|0x80|0x08000000);
        };
        distance.Show();
    }
    public static Line Future(Line[] source,double pos,out double lead,double ceiling=4.6){
        lead=0;
        int i=Array.FindIndex(source,l=>l.Time>pos && !String.IsNullOrWhiteSpace(l.Text));
        if(i<=0)return null;
        var line=source[i];
        var prior=source[i-1];
        // An intro, blank cue or instrumental break must never reveal a future verse.
        if(String.IsNullOrWhiteSpace(prior.Text) || pos<prior.Time || line.Time-prior.End>.40)return null;
        if(prior.Words!=null && prior.Words.Length>0){
            int last=prior.Words.Length-1;
            bool explicitEnd=prior.Ends!=null && last<prior.Ends.Length && prior.Ends[last]>prior.Words[last];
            if(explicitEnd ? line.Time-prior.Ends[last]>.65 : line.Time-prior.Words[last]>3.25)return null;
        }else if(line.Time-prior.Time>6.5)return null;
        lead=Math.Min(ceiling,(line.Time-prior.Time)*.96);
        return lead>=.42 && line.Time-pos<=lead ? line:null;
    }
    bool Approach(Line[] source,double pos,double now,double dt){
        double lead;
        Line next=Future(source,pos,out lead,prefs.Lead*.1);
        if(next==null)return false;
        bool fresh=next!=pending;
        if(fresh){
            pending=next;
            fu=random.NextDouble();fv=random.NextDouble();fa=random.NextDouble();
            for(int i=0;i<6 && Math.Abs(fu-u)+Math.Abs(fv-v)<.46;i++){fu=random.NextDouble();fv=random.NextDouble();}
        }
        upcoming.SongTone=source==sample?1:songTone;upcoming.Angle=prefs.Angle(fa);
        upcoming.Lead=lead;upcoming.Wall=now;upcoming.Frame(next,pos);
        if(fresh || upcoming.ActualWidth==0){
            var target=prefs.Target(screen.Width,screen.Height,upcoming.Bounds.Width/2+8,upcoming.Bounds.Height/2+8,fu,fv);
            if(prefs.Randomize){
                var mouse=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(ToScreenPoint(Forms.Cursor.Position));
                var playing=Current(source,pos);
                for(int i=0;i<12;i++){
                    bool cursor=prefs.AutoHide && Math.Abs(screen.Left+target.X-mouse.X)<upcoming.Bounds.Width/2+12 && Math.Abs(screen.Top+target.Y-mouse.Y)<upcoming.Bounds.Height/2+12;
                    bool overlap=playing!=null && Math.Abs(screen.Left+target.X-Left-Width/2)<(stage.Bounds.Width+upcoming.Bounds.Width*.55)*.5 &&
                        Math.Abs(screen.Top+target.Y-Math.Min(110,prefs.Size*2.25+8)-Top-Height/2)<prefs.Size*1.65;
                    if(!cursor&&!overlap)break;
                    fu=random.NextDouble();fv=random.NextDouble();
                    target=prefs.Target(screen.Width,screen.Height,upcoming.Bounds.Width/2+8,upcoming.Bounds.Height/2+8,fu,fv);
                }
            }
            distance.Left=screen.Left+target.X-Width*.5;distance.Top=screen.Top+target.Y-Height*.5;
        }
        var pt=upcoming.PointFromScreen(ToScreenPoint(Forms.Cursor.Position));
        bool near=prefs.AutoHide&&upcoming.Zone.Contains(pt);
        distance.Opacity=near?Math.Max(0,distance.Opacity-dt*14):Math.Min(.98,distance.Opacity+dt*8);
        return true;
    }


    void Frame(object sender,EventArgs e){
        double incoming=distance.Opacity;
        if(pending!=null){lastFlight=pending;holdU=fu;holdV=fv;holdA=fa;}
        double now=Now,dt=Math.Min(.12,now-lastTick);lastTick=now;
        bool preview=now-demo<10;
        double pos=preview?now-demo:PlayTime+timing.Value*.1;
        Line line=null;
        bool panel=studio!=null&&studio.IsActive&&studio.WindowState!=WindowState.Minimized;
        if(!hidden && !panel){
            if(preview){
                line=Current(sample,pos);
                if(line==null && pos>=7.1 && prefs.Fallback!=2)line=interlude;
            }else if(song!=null&&song.Playing){
                line=Current(lines,pos);
                if(line==null && prefs.Fallback!=2 && Gap(lines,pos,song.Duration)){
                    line=interlude;
                }
            }
        }
        double level=(line!=null && song!=null && song.Playing)?(song.IsSpotify?meter.Read(now):song.Level):-1;
        bool flying=!hidden && !panel && prefs.Approach && (preview||Live()) && Approach(preview?sample:lines,pos,now,dt);
        if(!flying){distance.Opacity=0;pending=null;}
        if(line==interlude && flying && pending.Time-pos<.6)line=null;
        if(line==null){
            if(previous!=null && !previous.Interlude && pos<previous.Time){Opacity=0;previous=null;}
            if(Opacity>0)Opacity=Math.Max(0,Opacity-dt*8);
            paint.Interval=TimeSpan.FromMilliseconds(Opacity==0&&!flying?95:25);return;
        }
        paint.Interval=TimeSpan.FromMilliseconds(flying && pending.Time-pos<.35?17:32);
        if(previous!=line){
            double xu=random.NextDouble(),yv=random.NextDouble();
            for(int i=0;i<6 && Math.Abs(xu-u)+Math.Abs(yv-v)<.36;i++){xu=random.NextDouble();yv=random.NextDouble();}
            if(lastFlight==line && prefs.Approach){u=holdU;v=holdV;a=holdA;Opacity=incoming;lastFlight=null;}
            else {u=xu;v=yv;a=random.NextDouble();}
            previous=line;reposition=true;
        }
        stage.Wall=now;
        stage.Level=level;stage.SongTone=preview?1:songTone;
        stage.Angle=line.Interlude?0:prefs.Angle(a);
        stage.Frame(line,pos);
        if(reposition && stage.ActualWidth>0 && stage.ActualHeight>0){
            var target=prefs.Target(screen.Width,screen.Height,stage.Bounds.Width/2+8,stage.Bounds.Height/2+8,u,v);
            if(prefs.Randomize && prefs.AutoHide){
                var mouse=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(ToScreenPoint(Forms.Cursor.Position));
                for(int i=0;i<12 && Math.Abs(screen.Left+target.X-mouse.X)<stage.Bounds.Width/2+14 &&
                      Math.Abs(screen.Top+target.Y-mouse.Y)<stage.Bounds.Height/2+14;i++){
                    u=random.NextDouble();v=random.NextDouble();
                    target=prefs.Target(screen.Width,screen.Height,stage.Bounds.Width/2+8,stage.Bounds.Height/2+8,u,v);
                }
            }
            Left=screen.Left+target.X-ActualWidth*.5;Top=screen.Top+target.Y-ActualHeight*.5;
            reposition=false;
        }
        bool near=prefs.AutoHide && stage.Zone.Contains(stage.PointFromScreen(ToScreenPoint(Forms.Cursor.Position)));
        Opacity=near?Math.Max(0,Opacity-dt*15):Math.Min(.98,Opacity+dt*6);
    }
}
}
