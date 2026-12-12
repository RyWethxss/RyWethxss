using System;
using System.Windows;
using System.Linq;
using System.IO;
using System.Text;
using System.Globalization;
using System.Security.Cryptography;
namespace Suzul {
class Timing {
    readonly string folder;
    string file;
    public int Value{get;private set;}
    public bool Available {get{return file!=null;}}
    public bool Saved=true;
    public Timing(string root=null){
        folder=root??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Suzul","sync");
    }
    public static string FileFor(Song s){
        using(var hash=SHA256.Create()){
            var bytes=Encoding.UTF8.GetBytes(s.Id+"\n"+Math.Round(s.Duration).ToString(CultureInfo.InvariantCulture));
            return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").Substring(0,32)+".txt";
        }
    }
    public void Track(Song song){
        file=song==null?null:Path.Combine(folder,FileFor(song));
        Value=0;Saved=true;
        try{int n;if(file!=null && File.Exists(file) && int.TryParse(File.ReadAllText(file),out n))Value=Prefs.Limit(n,-300,300);}catch{Saved=false;}
    }
    public void Set(int n){
        if(file==null)return;
        Value=Prefs.Limit(n,-300,300);
        try{
            Directory.CreateDirectory(folder);
            if(Value==0){if(File.Exists(file))File.Delete(file);}
            else File.WriteAllText(file,Value.ToString(CultureInfo.InvariantCulture));
            Saved=true;
        }catch{Saved=false;}
    }
    public static int At(double lineStart,double playPosition){
        return Prefs.Limit((int)Math.Round((lineStart-playPosition)*10),-300,300);
    }
}
partial class Overlay{
    readonly Timing timing=new Timing();
    bool laterKey,earlierKey;
    double PlayTime {get{return anchor+(song!=null && song.Playing?(Now-sampleTime)*song.Rate:0);}}
    void Shift(int ticks){
        if(!timing.Available||verify)return;
        timing.Set(ticks);
        if(studio!=null)studio.TrackTiming(timing.Value,true);
        Status();
    }
    void LineTapped(Line selected){
        if(song==null||!song.Playing || !lines.Contains(selected))return;
        Shift(Timing.At(selected.Time,PlayTime));
        demo=-20;
        if(hidden)Toggle();
        if(studio!=null)studio.WindowState=WindowState.Minimized;
    }
    Line[] Nearby(){
        if(song==null||!song.Playing)return new Line[0];
        double t=PlayTime+timing.Value*.1;
        var rows=lines.Where(l=>l.Text.Length>0 && Math.Abs(l.Time-PlayTime)<29).ToArray();
        var center=Array.FindLastIndex(rows,l=>l.Time<=t);
        return rows.Skip(Math.Max(0,Math.Min(rows.Length-5,center-1))).Take(5).ToArray();
    }
}
}
