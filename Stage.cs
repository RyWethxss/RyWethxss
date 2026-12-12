using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Suzul {
class Stage:FrameworkElement {
    class Glyph {
        public Geometry Path; public double Width; public double X,Y;
    }
    Typeface Face;
    public string Family="Georgia";
    string lastFamily,lastInk,lastAccent;
    int lastWeight=-1,lastOutline=-1,lastSpacing=-1;
    bool lastItalic,lastCaps;
    Brush ink,accentOverride;
    Pen edge;
    static Brush Paint(string hex){
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze();return b;
    }
    static Pen Border(string hex,double width){
        var p=new Pen(Paint(hex),width){LineJoin=PenLineJoin.Round}; p.Freeze(); return p;
    }
    static readonly Pen Soft=Border("#48101828",6.2), Halo=Border("#1C0C1323",10);
    static readonly Brush Shade=Paint("#BD0D1221"), Unlit=Paint("#FFFDFDFF");
    
    static readonly Geometry Star=Geometry.Parse("M0,-1 Q0.12,-0.13 0.83,0 Q0.12,0.12 0,1 Q-0.12,0.12 -0.83,0 Q-0.12,-0.13 0,-1Z");
    public Prefs StyleData=new Prefs();
    public double Angle,Level=-1,Wall;
    int Size {get{return StyleData.Size;}}
    bool Motion {get{return StyleData.Effect!=2;}}
    public Rect Bounds;
    public double Lead=4.2;
    double cachedHeight, lastAngle;
    
    public int SongTone=3;
    int Tone {get{return StyleData.Theme==0?SongTone:StyleData.Theme;}}
    bool Quiet {get{return Tone!=2;}}
    static readonly string[][] Tones={
      new[]{"#EDF2FF","#D7DEEE"},
      new[]{"#D4E3FC","#AFC7ED","#C6CDEE"},
      new[]{"#FFE1BE","#FFB896","#F7BFAC"},
      new[]{"#E7E8ED","#D5DCDF","#F7F6F4"}
    };
    static readonly Color[][] Palette=Tones.Select(set=>set.Select(hex=>(Color)ColorConverter.ConvertFromString(hex)).ToArray()).ToArray();
    Brush ColorAt(double q){
        if(StyleData.CustomInk)return accentOverride;
        Color[] set=Palette[Tone];
        double f=((q*.32+Wall*(Quiet?.04:.095))%set.Length+set.Length)%set.Length;
        int i=(int)f; var a=set[i];var b=set[(i+1)%set.Length];f-=i;
        var brush=new SolidColorBrush(Color.FromRgb((byte)(a.R+(b.R-a.R)*f),(byte)(a.G+(b.G-a.G)*f),(byte)(a.B+(b.B-a.B)*f)));
        brush.Freeze();return brush;
    }
    static string Shorten(string s,int length){return s.Length>length?s.Substring(0,length-1)+"…":s;}
    int cachedMode=-1;
    public Rect Zone;
    Line active; Glyph[] glyphs;
    double clock,font,totalHeight,top,maxWidth;
    int cachedSize=-1;
    double cachedWidth;
    public void Frame(Line l,double pos){
        var p=StyleData;
        if(lastInk!=p.Ink || lastAccent!=p.Accent){
            lastInk=p.Ink;lastAccent=p.Accent;ink=Paint(p.Ink);accentOverride=Paint(p.Accent);
        }
        if(lastOutline!=p.Outline){lastOutline=p.Outline;edge=p.Outline>0?Border("#EE10131B",p.Outline*.1):null;}
        bool newType=lastFamily!=Family||lastWeight!=p.Weight||lastItalic!=p.Italic||lastSpacing!=p.Spacing||lastCaps!=p.Uppercase;
        if(newType){
            Face=TypeStyles.Face(p,Family);lastFamily=Family;lastWeight=p.Weight;lastItalic=p.Italic;lastSpacing=p.Spacing;lastCaps=p.Uppercase;
        }
        if(newType || l!=active || Size!=cachedSize || ActualWidth!=cachedWidth || ActualHeight!=cachedHeight || Angle!=lastAngle || cachedMode!=StyleData.Fallback){
            active=l; cachedSize=Size;cachedWidth=ActualWidth;cachedHeight=ActualHeight;lastAngle=Angle;cachedMode=StyleData.Fallback;
            if(l!=null && l.Interlude){
                glyphs=null;Zone=Bounds=new Rect(ActualWidth/2-54,ActualHeight/2-25,108,50);
            }else if(l!=null && l.Text.Length>0 && ActualWidth>100) LayoutWords(p.Uppercase?l.Text.ToUpper(CultureInfo.GetCultureInfo("tr-TR")):l.Text);
            else {glyphs=null;Zone=Rect.Empty;}
        }
        clock=pos;
        if(l!=null && !l.Interlude && glyphs!=null){
            double z=Zoom(clock-l.Time,Lead),dy=ShiftY(clock-l.Time);
            Zone=new Rect(ActualWidth*.5-Bounds.Width*z*.5,ActualHeight*.5+dy-Bounds.Height*z*.5,Bounds.Width*z,Bounds.Height*z);
        }
        InvalidateVisual();
    }
    static double Clamp(double p){return Math.Max(0,Math.Min(1,p));}
    static double Ease(double p){return 1-Math.Pow(1-Clamp(p),3);}
    FormattedText Measure(string t,double sz){
        return new FormattedText(t,CultureInfo.GetCultureInfo("tr-TR"),FlowDirection.LeftToRight,Face,sz,Unlit,1.0);
    }
    void LayoutWords(string text){
        string[] tokens=text.Split(' ');
        font=Size;
        double allowed=ActualWidth-108;
        double length=Measure(text,font).WidthIncludingTrailingWhitespace;
        if(length>allowed*1.9)font*=allowed*1.9/length;
        double gap=Measure(" ",font).WidthIncludingTrailingWhitespace*StyleData.Spacing*.01;
        glyphs=tokens.Select(t=>{
            var f=Measure(t,font);
            var g=f.BuildGeometry(new Point(0,0));g.Freeze();
            return new Glyph{Path=g,Width=f.WidthIncludingTrailingWhitespace};
        }).ToArray();
        double width=glyphs.Sum(v=>v.Width)+gap*(glyphs.Length-1);
        
        int split=glyphs.Length;
        if(width>allowed && glyphs.Length>1){
            double diff=Double.MaxValue,w=0;
            for(int i=0;i<glyphs.Length-1;i++){
                w+=glyphs[i].Width;
                double d=Math.Abs(w-(width-w-gap));
                if(d<diff){diff=d;split=i+1;}
                w+=gap;
            }
        }
        double h=Measure("Şğ",font).Height;
        totalHeight=h*(split<glyphs.Length?2:1);
        top=(ActualHeight-totalHeight)*.5;
        maxWidth=0;
        for(int j=0;j<glyphs.Length;j+=split){
            int end=j==0?split:glyphs.Length;
            double w=glyphs.Skip(j).Take(end-j).Sum(v=>v.Width)+(end-j-1)*gap;
            maxWidth=Math.Max(w,maxWidth);
            double x=(ActualWidth-w)*.5;
            for(int k=j;k<end;k++){
                glyphs[k].X=x;glyphs[k].Y=top+(j==0?0:h);
                x+=glyphs[k].Width+gap;
            }
            if(j!=0)break;
        }
        
        double wZone=maxWidth+80;
        double hZone=totalHeight+74;
        var r=new Rect((ActualWidth-wZone)/2,(ActualHeight-hZone)/2,wZone,hZone);
        var rot=new RotateTransform(Angle,ActualWidth/2,ActualHeight/2);
        Bounds=rot.TransformBounds(r);Zone=Bounds;
    }
    void Spark(DrawingContext d,double x,double y,double radius,double opacity,Brush brush){
        if(opacity<.015)return;
        d.PushOpacity(opacity);d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new ScaleTransform(radius,radius));
        d.DrawGeometry(brush,null,Star);
        d.Pop(); d.Pop(); d.Pop();
    }


    void Rhythm(DrawingContext d,double x,double y,double span,int n,double strength){
        double gap=span/(n-1);
        double pulse=Level<0?.44+.24*Math.Sin(Wall*3):Level;
        for(int i=0;i<n;i++){
            double f=i/(n-1.0),k=.5+.5*Math.Sin(Wall*5+i*1.32+Math.Sin(Wall*4-f*4));
            double h=2+strength*(.15+pulse*pulse*.85)*(.25+.75*Math.Sin(Math.PI*f))*(.35+.65*k);
            double w=gap*.62;
            var bar=new Rect(x-span*.5+gap*i-w/2,y-h,w,h*2);
            d.DrawRoundedRectangle(ColorAt(3.5*f),new Pen(Shade,1.15),bar,w*.5,w*.5);
        }
    }
    void Particles(DrawingContext d,double x,double y,double w,double h,double time,double power){
        if(!Motion)return;
        double t=Clamp(time/.58);
        if(Quiet){
            for(int k=0;k<7;k++){
                double p=(time*.15+k*.618)%1;
                double px=x+Math.Cos(k*2.399+time*.045)*(w*.5+12),py=y-h*.5-3+((k*1.35)%1)*(h+25)-p*12;
                double strength=Clamp(Math.Sin(p*Math.PI)*t*.56);
                if(StyleData.Effect==0 && k%3==0)Spark(d,px,py,2.9,strength,ColorAt(k));
                else{
                    d.PushOpacity(strength);d.DrawEllipse(ColorAt(k),null,new Point(px,py),1.25,1.25);d.Pop();
                }
            }
            return;
        }
        int count=StyleData.Effect==0?9:13;
        for(int i=0;i<count;i++){
            double q=(time*(.28+.04*(i%4))+i*.618)%1;
            double a=i*2.399+time*.26+q*.4;
            double opacity=Clamp(Math.Sin(q*Math.PI)*t*(.57+power*.43));
            double dx=Math.Cos(a)*(w*.5+9+q*26),dy=Math.Sin(a)*(h*.46+8+q*20);
            var brush=ColorAt(i*.7);
            if(StyleData.Effect==0){
                double r=(i%4==0?4.7:2.4)*(.65+.6*q+power*.25);
                Spark(d,x+dx,y+dy,r,opacity,brush);
            }else{
                d.PushOpacity(opacity);
                var pen=new Pen(brush,1.55){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                double len=.032+.04*power;
                d.DrawLine(pen,new Point(x+dx,y+dy),new Point(x+dx+Math.Sin(a)*w*len,y+dy-Math.Cos(a)*(h+20)*len));d.Pop();
            }
        }
        double shine=.64+.36*Math.Sin(time*3.7);
        Spark(d,x-w*.5-18,y-1,6.3+shine*2,shine*t,ColorAt(0));
        Spark(d,x+w*.5+18,y+2,6.5+shine,(1.25-shine*.6)*t,ColorAt(2.4));
    }


    public static double Zoom(double time,double lead){
        if(time>=0)return 1;
        double window=Math.Min(.24,lead*.33);
        if(time< -window){
            double p=Clamp((time+lead)/Math.Max(.001,lead-window));
            return .11+.39*(1-Math.Pow(1-p,2.6));
        }
        double launch=Clamp(1+time/window);
        return .5+.5*launch*launch*launch;
    }
    double ShiftY(double time){
        if(time>=0)return 0;
        double z=Zoom(time,Lead);
        return -Math.Min(110,Math.Max(font*2.25,totalHeight*.87)+8)*(1-Clamp((z-.5)*2));
    }
    static readonly Brush Coming=Paint("#DFDEE5F2"),Passed=Paint("#D9D8DFEA"), Distant=Paint("#E6DDE6FA");
    protected override void OnRender(DrawingContext d){
        if(active==null)return;
        double cx=ActualWidth*.5,cy=ActualHeight*.5;
        if(active.Interlude){
            d.PushOpacity(.75*StyleData.Opacity*.01);
            if(StyleData.Fallback==0)Rhythm(d,cx,cy,57,13,Quiet?6:9);
            else if(StyleData.Fallback==1)for(int j=-1;j<2;j++){
                double p=.5+.5*Math.Cos(Wall*2.3+j*1.5);
                d.PushOpacity(.47+p*.5);d.DrawEllipse(ColorAt(j),new Pen(Shade,1),new Point(cx+10*j,cy-p*2),2.1,2.1);d.Pop();
            }
            d.Pop();return;
        }
        if(glyphs==null || font<6)return;
        double age=clock-active.Time,span=Math.Max(.01,active.End-active.Time);
        bool far=age<0;
        double scale=Zoom(age,Lead);
        double fade=Math.Min(StyleData.Fade*.01,span*.24);
        double outAlpha=Clamp((active.End-clock-.025)/fade);
        double alpha=far?Clamp((age+Lead)/Math.Min(.55,Lead*.3))*(.12+.7*scale+.18*Math.Pow(scale,6)):outAlpha;
        alpha*=StyleData.Opacity*.01*(far?StyleData.FutureOpacity*.01:1);
        if(alpha<=.002)return;
        double y=far?ShiftY(age):Motion?Math.Sin(age*1.14)*1.05+12*(1-outAlpha):0;
        scale*=Math.Min(1,(ActualWidth-78)/Math.Max(1,maxWidth));
        d.PushOpacity(alpha);
        d.PushTransform(new TranslateTransform(0,y));
        d.PushTransform(new RotateTransform(Angle,cx,cy));
        d.PushTransform(new ScaleTransform(scale,scale,cx,cy));
        int lit=far?-1:active.Spoken(clock);
        double hold=StyleData.Stretch && Motion?active.Sustain(lit,clock):0;
        double power=Math.Max(hold,Level<0?.35:Level*.65);
        if(!far)Particles(d,cx,cy,maxWidth,totalHeight,age,power);
        for(int i=0;i<glyphs.Length;i++){
            Glyph g=glyphs[i];
            bool now=i==lit;
            double jump=Motion&&now?Math.Sin(Math.PI*Clamp((clock-active.Words[i])/.23)):0;
            double sustained=now?hold:0;
            double beat=sustained*(.90+.10*Math.Sin(age*6.4));
            double lift=jump*1.2+beat*2.35;
            d.PushTransform(new TranslateTransform(g.X,g.Y-lift));
            double stretch=Math.Min(.047,4/Math.Max(1,g.Width))*beat;
            d.PushTransform(new ScaleTransform(1+jump*.02+stretch,1+jump*.028+beat*.06,g.Width*.5,font*.75));
            var accent=ColorAt(1.8*i/glyphs.Length);
            Brush fill=far?Distant:active.Words==null?accent:now?ink:clock>=active.Words[i]?Passed:Coming;
            d.PushTransform(new TranslateTransform(0,1.45));
            if(StyleData.Shadow){if(!far)d.DrawGeometry(Shade,Halo,g.Path);d.DrawGeometry(Shade,Soft,g.Path);}d.Pop();
            if(now){
                d.PushOpacity(.24+.13*sustained);
                d.DrawGeometry(null,new Pen(accent,5.5+beat*1.5){LineJoin=PenLineJoin.Round},g.Path);
                d.Pop();
            }
            if(edge!=null)d.DrawGeometry(null,edge,g.Path);
            d.DrawGeometry(fill,null,g.Path);
            if(now && StyleData.Underline){
                double baseline=font*1.3;
                double dt=clock-active.Words[i];
                double remain=active.Stop(i)-clock;
                double appear=Clamp(dt/.055);
                double half=Math.Max(2,Math.Min(g.Width*.43,9+g.Width*.18))*(.56+.44*appear);
                double x=g.Width*.5;
                d.PushOpacity(Clamp(remain/.06)*(.75+.25*appear));
                d.DrawLine(new Pen(Shade,3.4),new Point(x-half,baseline),new Point(x+half,baseline));
                d.DrawLine(new Pen(accent,1.8){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},new Point(x-half,baseline),new Point(x+half,baseline));
                d.Pop();
            }
            d.Pop();d.Pop();
        }
        d.Pop();d.Pop();d.Pop();d.Pop();
    }
}
}
