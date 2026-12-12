using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
namespace Suzul {
static class Files {
    public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Suzul");
    public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=16*1024*1024,RecursionLimit=32};}
    public static string Read(string file){
        if(new FileInfo(file).Length>16*1024*1024)throw new InvalidDataException("Dosya 16 MB sınırını aştı.");
        return File.ReadAllText(file,new UTF8Encoding(false,true));
    }
    public static void Write(string file,string data){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(temp,data,new UTF8Encoding(false));
        try{if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static string Tag(string input){
        using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(input))).Replace("-","").Substring(0,28);
    }
    public static string Normalize(string t){
        return Regex.Replace((t??"").Trim().Normalize().Replace('ı','i').Replace('İ','I').ToLowerInvariant(),@"\s+"," ");
    }
    public static string TrackId(string artist,string title){return Tag(Normalize(artist)+"\n"+Normalize(title));}
    public static string StylePath(Song song){return Path.Combine(Home,"styles",TrackId(song.Artist,song.Title)+".json");}
}
class Settings {
    public string player="Spotify",library=Path.Combine(Files.Home,"Library");
    public bool online=true,otherOnline=false;
    public static string PlayerPath {get{return Path.Combine(Files.Home,"now-playing.json");}}
    static string FileName {get{return Path.Combine(Files.Home,"sources.json");}}
    public static Settings Read(){
        try{
            var p=Files.Json().Deserialize<Settings>(Files.Read(FileName));
            if(!String.IsNullOrWhiteSpace(p.player)&&!String.IsNullOrWhiteSpace(p.library)&&Path.IsPathRooted(p.library))return p;
        }catch{}
        return new Settings();
    }
    public void Save(){Files.Write(FileName,Files.Json().Serialize(this));}
    public bool CanSearch(Song song){return online && (otherOnline||song.IsSpotify) && !String.IsNullOrWhiteSpace(song.Artist);}
}
class External {
    public string artist{get;set;}public string title{get;set;}public string album{get;set;}
    public double position{get;set;}public double duration{get;set;}public double rate{get;set;}
    public bool playing{get;set;}public double? level{get;set;}
    public static Song Read(string file,DateTime now){
        if(!File.Exists(file))return null;
        var stamp=File.GetLastWriteTimeUtc(file);
        double age=(now-stamp).TotalSeconds;
        if(age>6 || age< -1)return null;
        var x=Files.Json().Deserialize<External>(Files.Read(file));
        if(x==null||String.IsNullOrWhiteSpace(x.title)||x.position<0||x.duration<0||x.title.Length>1024)return null;
        double rate=x.rate>0&&x.rate<=5?x.rate:1;
        double pos=x.position+(x.playing?Math.Max(0,age)*rate:0);
        return new Song{Source="JSON",Artist=(x.artist??"").Trim(),Title=x.title.Trim(),Album=(x.album??"").Trim(),
            Duration=x.duration,Position=pos,Playing=x.playing&&(x.duration==0||pos<x.duration),Rate=rate,Level=Math.Max(-1,Math.Min(1,x.level??-1))};
    }
}
class LocalRow {
    public double time{get;set;}public double? end{get;set;}
    public string text{get;set;}public double[] words{get;set;}public double[] ends{get;set;}
}
class Track {
    public string artist{get;set;}public string title{get;set;}public string album{get;set;}
    public string lrc{get;set;}public LocalRow[] lines{get;set;}
    public override string ToString(){return String.IsNullOrEmpty(artist)?title:artist+"  ·  "+title;}
    public Line[] Parse(double duration){
        if(lines==null||lines.Length==0){
            if(String.IsNullOrWhiteSpace(lrc))return new Line[0];
            Match off=Regex.Match(lrc,@"(?i)\[offset:\s*([+-]?\d{1,6})\s*\]");
            double delta=off.Success?int.Parse(off.Groups[1].Value)/1000.0:0;
            var list=Lyrics.Parse(new Record{syncedLyrics=lrc},duration);
            foreach(var row in list){row.Time=Math.Max(0,row.Time-delta);row.End=Math.Max(0,row.End-delta);}
            return list;
        }
        var raw=lines.Where(q=>q!=null&&q.text!=null&&q.text.Length<500&&q.time>=0&&q.time<86400)
            .OrderBy(q=>q.time).GroupBy(q=>q.time).Select(g=>g.First()).ToArray();
        var results=new List<Line>();
        for(int i=0;i<raw.Length;i++){
            var r=raw[i];double next=i+1<raw.Length?raw[i+1].time:(duration>r.time?duration:r.time+8);
            double end=Math.Min(next,r.end??Math.Min(next,r.time+10)); if(end<=r.time)continue;
            var row=new Line{Text=Regex.Replace(r.text.Trim(),@"\s+"," "),Time=r.time,End=end,Words=r.words,Ends=r.ends};
            row.WordText=row.Text.Split(' ');
            if(row.Words!=null){Lyrics.ValidateWords(row);if(row.Words!=null&&row.Words.Length>0)row.Time=row.Words[0];}
            results.Add(row);
        }
        return results.ToArray();
    }
}
class Collection {public Track[] tracks{get;set;}}
static class Library {
    public static string FileFor(string folder,Track t){
        return Path.Combine(folder,Files.TrackId(t.artist,t.title)+".suzul.json");
    }
    public static string Stamp(double t){
        int ct=(int)Math.Round(Math.Max(0,t)*100);
        return String.Format(CultureInfo.InvariantCulture,"[{0:00}:{1:00}.{2:00}]",ct/6000,ct/100%60,ct%100);
    }
    public static Track FromLrc(string file){
        string raw=Files.Read(file);string name=Path.GetFileNameWithoutExtension(file);
        string[] parts=name.Split(new[]{" - "},2,StringSplitOptions.None);
        var ar=Regex.Match(raw,@"(?im)^\[ar:([^\]]+)\]");var ti=Regex.Match(raw,@"(?im)^\[ti:([^\]]+)\]");
        return new Track{artist=ar.Success?ar.Groups[1].Value.Trim():parts.Length==2?parts[0]:"",
            title=ti.Success?ti.Groups[1].Value.Trim():parts.Last(),lrc=raw};
    }
    static Track[] ReadJson(string file){
        string data=Files.Read(file);
        if(data.TrimStart().StartsWith("["))return Files.Json().Deserialize<Track[]>(data);
        var multi=Files.Json().Deserialize<Collection>(data);
        if(multi!=null && multi.tracks!=null)return multi.tracks;
        return new[]{Files.Json().Deserialize<Track>(data)};
    }
    public static List<Track> All(string root,CancellationToken token){
        var list=new List<Track>();
        if(!Directory.Exists(root))return list;
        foreach(string file in Directory.EnumerateFiles(root).OrderByDescending(f=>f.EndsWith(".suzul.json",StringComparison.OrdinalIgnoreCase))){
            token.ThrowIfCancellationRequested();
            try{
                string ext=Path.GetExtension(file).ToLowerInvariant();
                if(ext==".lrc")list.Add(FromLrc(file));
                if(ext==".json" && !Path.GetFileName(file).Equals("now-playing.json",StringComparison.OrdinalIgnoreCase))
                    list.AddRange(ReadJson(file).Where(t=>t!=null && !String.IsNullOrWhiteSpace(t.title)&&(t.lrc!=null || t.lines!=null)));
            }catch(Exception ex){if(ex is OperationCanceledException)throw;}
        }
        return list;
    }
    public static Line[] Find(string root,Song song,CancellationToken token){
        string artist=Files.Normalize(song.Artist),title=Files.Normalize(song.Title);
        var direct=FileFor(root,new Track{artist=song.Artist,title=song.Title});
        if(File.Exists(direct)){
            try{
                var entry=ReadJson(direct).First();
                if(Files.Normalize(entry.artist)==artist && Files.Normalize(entry.title)==title &&
                    (String.IsNullOrWhiteSpace(entry.album)||Files.Normalize(entry.album)==Files.Normalize(song.Album))){
                    var exact=entry.Parse(song.Duration);
                    if(exact.Any(row=>row.Text.Length>0))return exact;
                }
            }catch{}
        }
        foreach(var t in All(root,token).Where(t=>Files.Normalize(t.title)==title &&
            (Files.Normalize(t.artist)==artist||String.IsNullOrWhiteSpace(t.artist)) &&
            (String.IsNullOrWhiteSpace(t.album)||Files.Normalize(t.album)==Files.Normalize(song.Album)))
            .OrderByDescending(t=>Files.Normalize(t.artist)==artist)){
            token.ThrowIfCancellationRequested();
            try{var cues=t.Parse(song.Duration);if(cues.Any(z=>z.Text.Length>0))return cues;}catch{}
        }
        return new Line[0];
    }
}
}
