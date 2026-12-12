using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Shapes;
using System.Reflection;
namespace Suzul {
partial class Studio:Window {
    Grid grid;
    Canvas scene,hit;
    StackPanel placement,options;
    Rectangle area;
    Stage sample=new Stage{Width=760,Height=464,RenderTransform=new ScaleTransform(.56,.56)};
    DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(44)};
    DispatcherTimer save=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(320)};
    System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
    Prefs p;
    Action<Prefs> apply;
    Func<string> status;
    double example=-10;
    bool dirty,testing;
    Line[] examples=Overlay.Demo();
    Line rest=new Line{Text="",Interlude=true};
    Stage farSample=new Stage{Width=760,Height=464,RenderTransform=new ScaleTransform(.56,.56)};
    T Get<T>(string n) where T:FrameworkElement{return (T)grid.FindName(n);}
    static SolidColorBrush Paint(string s){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));}
    public Studio(Prefs prefs,Action<Prefs> change,Action demo,Func<string> message,bool test){
        testing=test;p=prefs;apply=change;status=message;
        Title="Süzül 3";Background=Paint("#10121C");
        WindowStartupLocation=WindowStartupLocation.CenterScreen;ResizeMode=ResizeMode.CanMinimize;
        SizeToContent=SizeToContent.WidthAndHeight;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Panel.xaml"))grid=(Grid)XamlReader.Load(stream);
        double fit=Math.Min(1,Math.Min((SystemParameters.WorkArea.Height-60)/604,(SystemParameters.WorkArea.Width-30)/908));
        grid.LayoutTransform=new ScaleTransform(fit,fit);Content=grid;
        scene=Get<Canvas>("Scene");hit=Get<Canvas>("Hit");area=Get<Rectangle>("Area");
        var sky=Get<Canvas>("Sky");var rnd=new Random(570);
        for(int i=0;i<90;i++){
            double s=rnd.NextDouble()*1.7+.65;
            var star=new Ellipse{Width=s,Height=s,Opacity=.28+rnd.NextDouble()*.7,Fill=Brushes.White};
            Canvas.SetTop(star,rnd.NextDouble()*156);Canvas.SetLeft(star,rnd.NextDouble()*492);sky.Children.Add(star);
        }
        scene.Children.Add(farSample);scene.Children.Add(sample);
        placement=Get<StackPanel>("Placement");options=Get<StackPanel>("Options");
        hit.MouseLeftButtonDown+=(s,e)=>{hit.CaptureMouse();MovePin(e.GetPosition(hit));};
        hit.MouseMove+=(s,e)=>{if(hit.IsMouseCaptured)MovePin(e.GetPosition(hit));};
        hit.MouseLeftButtonUp+=(s,e)=>hit.ReleaseMouseCapture();
        Get<Button>("Done").Click+=(s,e)=>Close();
        Get<Button>("Example").Click+=(s,e)=>{Flush();WindowState=WindowState.Minimized;demo();};
        Get<Button>("Reset").Click+=(s,e)=>{p=new Prefs{CustomFile=p.CustomFile};Build();Changed();};
        KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};
        save.Tick+=(s,e)=>Flush();tick.Tick+=(s,e)=>Update(watch.Elapsed.TotalSeconds);
        Loaded+=(s,e)=>tick.Start();Closed+=(s,e)=>{tick.Stop();Flush();};
        Navigation();Build();
    }
    void MovePin(Point pt){
        p.X=Prefs.Limit((int)Math.Round(pt.X/4.92),0,100);p.Y=Prefs.Limit((int)Math.Round(pt.Y/2.58),0,100);
        Changed();
    }
    void Flush(){
        save.Stop();
        if(dirty&&!testing){
            bool done=p.Save();dirty=!done;
            Get<TextBlock>("Footer").Text=done?"Kaydedildi   ·   Ctrl + Shift + F9 ile gizle veya göster":"Ayarlar bu oturumda geçerli. Dosyaya yazılamadı.";
        }
    }
    void Changed(){
        dirty=true;save.Stop();save.Start();apply(p);Update(watch.Elapsed.TotalSeconds);
    }
    public void Update(double time){
        if(WindowState==WindowState.Minimized)return;
        Get<TextBlock>("Status").Text=status();UpdatePlaying();
        if(page>=2 || sample.ActualWidth<=0)return;
        if(host!=null)sample.Family=farSample.Family=host.Family;
        else sample.Family=farSample.Family=TypeStyles.Resolve(p,"Preview",1);
        if(faceLabel!=null)faceLabel.Text=sample.Family;
        double t=time%8.5;
        int idx=t<4.2?0:t<7.1?1:2;
        if(time>=example && time-example<2.6)idx=2;
        double u=idx==0?.27:idx==1?.75:.5,v=idx==0?.57:idx==1?.35:.5;
        if(hit.IsMouseCaptured){u=.5;v=.5;}
        double x=p.X*4.92,y=p.Y*2.58,dx=p.Spread*2.46,dy=p.Spread*1.29;
        area.Visibility=p.Randomize?Visibility.Visible:Visibility.Hidden;
        Canvas.SetLeft(area,Math.Max(1,x-dx));Canvas.SetTop(area,Math.Max(1,y-dy));
        area.Width=Math.Max(1,Math.Min(491,x+dx)-Canvas.GetLeft(area));area.Height=Math.Max(1,Math.Min(257,y+dy)-Canvas.GetTop(area));
        sample.StyleData=p;sample.Wall=time;sample.Angle=idx==2?0:p.Angle(idx==0?.17:.88);
        sample.Visibility=idx==2&&p.Fallback==2?Visibility.Hidden:Visibility.Visible;
        sample.SongTone=host==null?1:host.Tone;
        sample.Frame(idx==2?rest:examples[idx],t);
        farSample.Visibility=Visibility.Hidden;
        double lead;var next=Overlay.Future(examples,t,out lead,p.Lead*.1);
        if(p.Approach && idx==0 && next!=null && farSample.ActualWidth>0){
            farSample.StyleData=p;farSample.SongTone=sample.SongTone;farSample.Wall=time;
            farSample.Angle=p.Angle(.88);farSample.Lead=lead;
            farSample.Frame(next,t);
            var dest=p.Target(492,258,farSample.Bounds.Width*.28,farSample.Bounds.Height*.28,.75,.35);
            Canvas.SetLeft(farSample,dest.X-760*.28);Canvas.SetTop(farSample,dest.Y-464*.28);
            farSample.Visibility=Visibility.Visible;
        }
        var to=p.Target(492,258,sample.Bounds.Width*.28,sample.Bounds.Height*.28,u,v);
        Canvas.SetLeft(sample,to.X-760*.28);Canvas.SetTop(sample,to.Y-464*.28);
        Get<TextBlock>("Coord").Text="X  "+p.X+"%     Y  "+p.Y+"%";
    }
    static TextBlock Label(string text){return new TextBlock{Text=text,VerticalAlignment=VerticalAlignment.Center,Foreground=Paint("#E3E6F3"),FontWeight=FontWeights.SemiBold};}
    static void Heading(StackPanel parent,string text,int height){
        var block=Label(text);block.Height=height;block.FontSize=13;block.Foreground=Paint("#BBC4DC");parent.Children.Add(block);
    }
    void Select(StackPanel parent,string[] names,int chosen,Action<int> act,int height,bool palette){
        var wrap=new UniformGrid{Rows=1,Columns=names.Length,Height=height,Margin=new Thickness(-3,0,-3,0)};
        parent.Children.Add(wrap);
        Action<int> refresh=k=>{
            for(int j=0;j<wrap.Children.Count;j++){
                var b=(Button)wrap.Children[j];
                b.Background=Paint(j==k?"#1A393B":"#222537");b.BorderBrush=Paint(j==k?"#6CEBCD":"#34384C");b.Foreground=Paint(j==k?"#89F7DB":"#D6D8EA");
            }
        };
        var colors=new[]{"#ACC9EF,#EDEBEB,#EBBCAD","#CEDDF6,#9AB6DC","#FFE2BF,#EDAB94","#E7E8ED,#D5DCDF"};
        for(int i=0;i<names.Length;i++){
            int n=i;
            var b=new Button{Content=names[i],Margin=new Thickness(3,0,3,0)};
            if(palette){
                if(i==0)b.ToolTip="Sözlerdeki ve başlıktaki ipuçlarına göre yumuşak bir ton seçer.";
                string[] hex=colors[i].Split(',');
                var grad=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
                for(int j=0;j<hex.Length;j++)grad.GradientStops.Add(new GradientStop(Paint(hex[j]).Color,j/(hex.Length-1.0)));
                var stack=new StackPanel();stack.Children.Add(new Border{Height=7,CornerRadius=new CornerRadius(4),Width=52,Background=grad,Margin=new Thickness(0,0,0,5)});
                stack.Children.Add(new TextBlock{Text=names[i],HorizontalAlignment=HorizontalAlignment.Center,FontSize=12});b.Content=stack;
            }
            b.Click+=(s,e)=>{refresh(n);act(n);Changed();};wrap.Children.Add(b);
        }
        refresh(chosen);
    }
    void Switch(StackPanel parent,string title,bool isOn,Action<bool> set,int height){
        var box=new CheckBox{Content=title,IsChecked=isOn,Height=height,VerticalContentAlignment=VerticalAlignment.Center};
        box.Click+=(s,e)=>{set(box.IsChecked==true);Changed();}; parent.Children.Add(box);
    }
    void Range(StackPanel parent,string title,int val,int min,int max,Func<int,string> fmt,Action<int> set,int height){
        var row=new DockPanel{Height=height,LastChildFill=true};
        var titleBlock=Label(title);titleBlock.Width=parent==placement?118:page==1?128:99;titleBlock.FontWeight=FontWeights.Normal;
        var value=Label(fmt(val));value.Width=67;value.TextAlignment=TextAlignment.Right;value.Foreground=Paint("#88EAD4");
        DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);row.Children.Add(titleBlock);
        var slider=new Slider{Minimum=min,Maximum=max,Value=val,VerticalAlignment=VerticalAlignment.Center};
        slider.ValueChanged+=(s,e)=>{int n=(int)slider.Value;set(n);value.Text=fmt(n);Changed();};
        row.Children.Add(slider);parent.Children.Add(row);
    }
    void Build(){
        if(page>=2)return;
        placement.Children.Clear();options.Children.Clear();
        if(page==1){Typography();return;}
        Select(placement,new[]{"Sabit konum","Rastgele bölge"},p.Randomize?1:0,n=>{p.Randomize=n==1;Build();},36,false);
        Range(placement,"Bölge genişliği",p.Spread,5,100,n=>"%"+n,n=>p.Spread=n,37);
        placement.Children[1].IsEnabled=p.Randomize;placement.Children[1].Opacity=p.Randomize?1:.4;
        Range(placement,p.RandomTilt?"Eğim sınırı":"Eğim",p.RandomTilt?Math.Abs(p.Tilt):p.Tilt,p.RandomTilt?0:-22,22,n=>(p.RandomTilt?"±":"")+n+"°",n=>p.Tilt=n,35);
        Switch(placement,"Her satırda eğimi değiştir",p.RandomTilt,on=>{p.RandomTilt=on;Build();},35);
        Switch(placement,"İmleç yaklaşınca gizle",p.AutoHide,on=>p.AutoHide=on,35);
        Heading(options,"Renk ve atmosfer",25);
        Select(options,new[]{"Otomatik","Gece","Köz","Ay ışığı"},p.Theme,n=>p.Theme=n,53,true);
        Range(options,"Yazı boyutu",p.Size,18,48,n=>n+" px",n=>p.Size=n,52);
        Heading(options,"Çevre efekti",25);
        Select(options,new[]{"Yıldızlar","Yörünge","Sade"},p.Effect,n=>p.Effect=n,36,false);
        Switch(options,"Uzayan kelimeleri vurgula",p.Stretch,on=>p.Stretch=on,40);
        Switch(options,"Sonraki satır uzaktan yaklaşsın",p.Approach,on=>p.Approach=on,37);
        options.Children.Add(new Border{Height=1,Background=Paint("#303447"),Margin=new Thickness(0,2,0,13)});
        Heading(options,"Söz olmadığında",28);
        Select(options,new[]{"Ses dalgası","Üç nokta","Gizle"},p.Fallback,n=>{p.Fallback=n;example=watch.Elapsed.TotalSeconds;},36,false);
        options.Children.Add(new Border{Height=10});
        TimingBox();
    }
    int shift;
    bool available;
    Action<int> shiftTo;
    Func<Line[]> fetch;
    Action<Line> onLine;
    TextBlock indicator;
    StackPanel timingBox;
    public void SetupTiming(int current,bool enabled,Action<int> change,Func<Line[]> getLines,Action<Line> tap){
        shiftTo=change;fetch=getLines;onLine=tap;
        Get<Button>("Back").Click+=(s,e)=>Dismiss();
        Get<Button>("Refresh").Click+=(s,e)=>PickLine();
        TrackTiming(current,enabled);
    }
    void Dismiss(){
        Get<Border>("SyncView").Visibility=Visibility.Collapsed;
        Get<StackPanel>("Lines").Children.Clear();
    }
    public void TrackTiming(int current,bool enabled){
        shift=current;available=enabled;Dismiss();
        if(indicator!=null){
            indicator.Text=enabled?(shift*.1).ToString("+0.0;-0.0;0.0")+" sn":"—";
            timingBox.IsEnabled=enabled;timingBox.Opacity=enabled?1:.55;
        }
    }
    void PickLine(){
        if(fetch==null)return;
        var host=Get<StackPanel>("Lines");
        Get<Border>("SyncView").Visibility=Visibility.Visible;
        host.Children.Clear();
        var options=fetch();
        if(options.Length==0)host.Children.Add(new TextBlock{Text="Şu anda yakında zamanlı bir satır yok. Şarkı çalarken sözler başlayınca Yenile’ye bas.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(6,20,6,0)});
        foreach(Line row in options){
            var x=row;
            var dock=new DockPanel();
            dock.Children.Add(new TextBlock{Text=TimeSpan.FromSeconds(x.Time).ToString(@"mm\:ss"),Width=48,Foreground=Paint("#8DE5CF")});
            dock.Children.Add(new TextBlock{Text=x.Text,TextTrimming=TextTrimming.CharacterEllipsis,Width=390});
            var button=new Button{Content=dock,Height=35,Margin=new Thickness(0,3,0,0),ToolTip=x.Text};
            button.Click+=(s,e)=>{onLine(x);Dismiss();};
            host.Children.Add(button);
        }
    }
    void TimingBox(){
        timingBox=new StackPanel();
        options.Children.Add(timingBox);
        var heading=new DockPanel{Height=27};
        indicator=Label("");indicator.Foreground=Paint("#86F7D3");
        DockPanel.SetDock(indicator,Dock.Right);heading.Children.Add(indicator);
        heading.Children.Add(Label("Bu şarkının zamanlaması"));timingBox.Children.Add(heading);
        var row=new Grid{Height=35,Margin=new Thickness(0,4,0,0)};
        int[] widths={72,72,59,131};
        for(int i=0;i<4;i++)row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(widths[i])});
        string[] names={"− 0,2 sn","+ 0,2 sn","Sıfırla","Satıra eşle"};
        string[] hints={"Sözler erken geliyorsa geciktir","Sözler geç geliyorsa öne al","Bu şarkı için kaydırmayı kaldır","Duyduğun satırın başını işaretle"};
        for(int i=0;i<4;i++){
            int n=i;
            var b=new Button{Content=names[i],ToolTip=hints[i],FontSize=12,Margin=new Thickness(0,0,i==3?0:4,0)};
            if(n==3){b.Foreground=Paint("#85F6DD");b.Background=Paint("#193738");b.BorderBrush=Paint("#418A7C");}
            b.Click+=(s,e)=>{if(n==3)PickLine();else if(shiftTo!=null)shiftTo(n==2?0:shift+(n==0?-2:2));};
            Grid.SetColumn(b,i);row.Children.Add(b);
        }
        timingBox.Children.Add(row);
        TrackTiming(shift,available);
    }

}
}
