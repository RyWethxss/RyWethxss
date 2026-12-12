using System;
using System.IO;
using System.Windows;
using System.Xml.Serialization;
namespace Suzul {
public class Prefs {
    public int X=50,Y=42, Spread=54, Tilt=9, Size=32, Theme=0, Effect=0, Fallback=0, Offset=0;
    public int VisualVersion=1;
    public int FontMode=0,Weight=1,Opacity=98,Outline=22,Spacing=100,Lead=46,Fade=30,FutureOpacity=100;
    public bool Italic=false,Uppercase=false,Shadow=true,Underline=true,CustomInk=false;
    public string FontName="Georgia",FontPool="Georgia;Cambria;Constantia;Bahnschrift;Palatino Linotype;Corbel";
    public string Ink="#F5F4EF",Accent="#ABC9F5";
    [XmlIgnore, System.Web.Script.Serialization.ScriptIgnore] public string CustomFile;
    public Prefs Copy(){return (Prefs)MemberwiseClone();}
    public static Prefs Import(string path){
        var loaded=Files.Json().Deserialize<Prefs>(Files.Read(path));
        if(loaded==null)throw new InvalidDataException();
        loaded.CustomFile=null;loaded.Sanitize();return loaded;
    }
    public void Export(string path){ Files.Write(path,Files.Json().Serialize(this)); }
    internal static Prefs ForSong(Song s){
        if(s!=null){
            string path=Files.StylePath(s);
            if(File.Exists(path))try{var p=Import(path);p.CustomFile=path;return p;}catch{}
        }
        return Load();
    }
    public bool Approach=true,Randomize=true,RandomTilt=true,Stretch=true,AutoHide=true;
    static string Folder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Suzul");}}
    static string FileName {get{return Path.Combine(Folder,"style.xml");}}
    public static int Limit(int value,int lo,int hi){return Math.Min(hi,Math.Max(lo,value));}
    public void Sanitize(){
        FontMode=Limit(FontMode,0,2);Weight=Limit(Weight,0,3);Opacity=Limit(Opacity,20,100);
        Outline=Limit(Outline,0,55);Spacing=Limit(Spacing,60,200);Lead=Limit(Lead,5,65);Fade=Limit(Fade,5,80);FutureOpacity=Limit(FutureOpacity,15,100);
        if(!System.Text.RegularExpressions.Regex.IsMatch(Ink??"","^#[a-fA-F0-9]{6}$"))Ink="#F5F4EF";
        if(!System.Text.RegularExpressions.Regex.IsMatch(Accent??"","^#[a-fA-F0-9]{6}$"))Accent="#ABC9F5";
        if(String.IsNullOrWhiteSpace(FontName))FontName="Georgia";
        if(FontPool==null)FontPool="";
        X=Limit(X,0,100);Y=Limit(Y,0,100);Spread=Limit(Spread,5,100);
        Size=Limit(Size,18,48);Tilt=Limit(Tilt,-22,22);Theme=Limit(Theme,0,3);
        Effect=Limit(Effect,0,2);Fallback=Limit(Fallback,0,2);Offset=Limit(Offset,-50,50);
    }
    public static Prefs Load(){
        try{
            if(File.Exists(FileName))using(var f=File.OpenRead(FileName)){
                var p=(Prefs)new XmlSerializer(typeof(Prefs)).Deserialize(f); if(p.VisualVersion<3){p.Theme=0;p.VisualVersion=3;}p.Sanitize();return p;
            }
            string old=Path.Combine(Folder,"settings.txt");
            if(File.Exists(old)){
                string[] a=File.ReadAllText(old).Split(',');
                var p=new Prefs{AutoHide=a[4]=="1",Offset=int.Parse(a[5])};if(p.VisualVersion<3){p.Theme=0;p.VisualVersion=3;}p.Sanitize();return p;
            }
        }catch{}
        return new Prefs();
    }
    public bool Save(){
        try{
            VisualVersion=3;
            if(!String.IsNullOrEmpty(CustomFile)){Export(CustomFile);return true;}
            Directory.CreateDirectory(Folder);
            using(var f=File.Create(FileName))new XmlSerializer(typeof(Prefs)).Serialize(f,this);
            return true;
        }catch{return false;}
    }
    static double Keep(double n,double margin,double space){
        return Math.Max(Math.Min(margin,space/2),Math.Min(space-margin,n));
    }
    public Point Target(double w,double h,double mx,double my,double u,double v){
        double dx=Randomize?Spread*.005:0;
        double xa=Keep(w*(X*.01-dx),mx,w),xb=Keep(w*(X*.01+dx),mx,w);
        double ya=Keep(h*(Y*.01-dx),my,h),yb=Keep(h*(Y*.01+dx),my,h);
        return new Point(xa+u*(xb-xa),ya+v*(yb-ya));
    }
    public double Angle(double u){return RandomTilt?Math.Abs(Tilt)*(2*u-1):Tilt;}
}
}
