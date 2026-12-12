using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media.Control;
using MediaManager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Suzul {
class Song {
    public string Artist,Title,Album,Source="Spotify.exe";
    public double Rate=1,Level=-1;
    public bool IsSpotify{get{return Source.Equals("Spotify.exe",StringComparison.OrdinalIgnoreCase)||Source.StartsWith("SpotifyAB.SpotifyMusic_",StringComparison.OrdinalIgnoreCase);}}
    public double Duration, Position;
    public bool Playing;
    public string Id { get { return Artist+"\n"+Title+"\n"+Album; } }
}
class Playback {
    public volatile string[] Sessions=new string[0];
    MediaManager manager;
    static T Finish<T>(Windows.Foundation.IAsyncOperation<T> op) {
        for(int i=0;i<150 && op.Status==Windows.Foundation.AsyncStatus.Started;i++) Thread.Sleep(12);
        if(op.Status==Windows.Foundation.AsyncStatus.Started){op.Cancel();throw new TimeoutException();}
        return op.GetResults();
    }
    public Song Read(string player="Spotify"){
        if(player=="JSON")return External.Read(Settings.PlayerPath,DateTime.UtcNow);
        try {
            if(manager==null) manager=Finish(MediaManager.RequestAsync());
            var sessions=manager.GetSessions().ToArray();
            Sessions=sessions.Select(x=>x.SourceAppUserModelId).Distinct().ToArray();
            var current=manager.GetCurrentSession();
            var s=sessions.Where(x=>player=="*" || (player=="Spotify" ?
                    x.SourceAppUserModelId.IndexOf("Spotify",StringComparison.OrdinalIgnoreCase)>=0 :
                    String.Equals(player,x.SourceAppUserModelId,StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(x=>x.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                .ThenByDescending(x=>current!=null && current.SourceAppUserModelId==x.SourceAppUserModelId).FirstOrDefault();
            if(s==null)return null;
            var m=Finish(s.TryGetMediaPropertiesAsync());
            var t=s.GetTimelineProperties(); var p=s.GetPlaybackInfo();
            if(m==null || String.IsNullOrWhiteSpace(m.Title))return null;
            bool play=p.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            double age=(DateTimeOffset.UtcNow-t.LastUpdatedTime).TotalSeconds;
            double pos=t.Position.TotalSeconds;
            if(play && age>0 && age<86400)pos+=age*(p.PlaybackRate??1);
            string artist=(m.Artist??"").Trim(),title=m.Title.Trim();
            if(artist.Length==0 && title.Contains(" - ")){
                int split=title.IndexOf(" - ",StringComparison.Ordinal);
                artist=title.Substring(0,split).Trim();title=title.Substring(split+3).Trim();
            }
            return new Song{Source=s.SourceAppUserModelId,Rate=p.PlaybackRate??1,Artist=artist,Title=title,Album=(m.AlbumTitle??"").Trim(),
                Position=pos, Duration=t.EndTime.TotalSeconds,Playing=play};
        } catch { manager=null; throw; }
    }
}
class Line {
    public string Text;
    public double Time,End;
    public double[] Words,Ends;
    public bool Interlude,Approximate;
    public string[] WordText;
    public int Spoken(double position){
        if(Words==null)return -1;
        int i=Array.FindLastIndex(Words,t=>t<=position);
        if(i<0 || position>=Stop(i))return -1;
        return i;
    }
    public double Stop(int i){
        if(Words==null || i<0 || i>=Words.Length)return Time;
        double next=i+1<Words.Length?Words[i+1]:End;
        if(Ends!=null && i<Ends.Length && Ends[i]>Words[i])return Math.Min(next,Ends[i]);
        return Math.Min(next,Words[i]+(next-Words[i]>2.8?1.05:2.8));
    }
    public double Sustain(int i,double pos){
        if(Words==null || i<0 || i>=Words.Length)return 0;
        double end=Stop(i),start=Words[i],duration=end-start;
        if(duration<.79 || pos<=start || pos>=end)return 0;
        double weight=Math.Min(1,(duration-.79)/.85);
        return weight*Math.Min(1,Math.Min((pos-start)/.42,(end-pos)/.23));
    }
}
class Record {
    public string artistName{get;set;} public string trackName{get;set;} public string albumName{get;set;}
    public double? duration{get;set;} public string syncedLyrics{get;set;} public string lyricsfile{get;set;}
    public bool hasWordSync{get;set;}
}
class Lyrics {
    static readonly HttpClient http=Create();
    static HttpClient Create(){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var h=new HttpClientHandler {AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate};
        var c=new HttpClient(h){Timeout=TimeSpan.FromSeconds(9),MaxResponseContentBufferSize=8*1024*1024};
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Suzul/2.2.1 (Windows Spotify lyrics overlay)");
        return c;
    }
    static string Key(string s){
        return Regex.Replace((s??"").Replace('ı','i').Replace('İ','I').ToLowerInvariant().Normalize(NormalizationForm.FormD),@"[^\p{L}\p{Nd}]","");
    }
    static string Simple(string s){return Regex.Replace(s,@"\s*[(\[](?:feat\.?|ft\.?|with |paused\b)[^)\]]*[)\]]|\s+-\s+(?:\d{4}\s+)?remaster.*$","",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant).Trim();}
    static string Q(string s){return Uri.EscapeDataString(s);}
    static string Query(string a,string t){return "artist_name="+Q(a)+"&track_name="+Q(t);}
    static async Task<Record[]> Request(string path,CancellationToken token){
        using(var response=await http.GetAsync("https://lrclib.net/api/"+path,token).ConfigureAwait(false)){
            if(response.StatusCode==HttpStatusCode.NotFound)return new Record[0];
            response.EnsureSuccessStatusCode();
            string json=await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            var parser=new JavaScriptSerializer{MaxJsonLength=8*1024*1024};
            return path.StartsWith("search") ? parser.Deserialize<Record[]>(json) : new[]{parser.Deserialize<Record>(json)};
        }
    }
    static double Diff(Record r,Song s){
        return !r.duration.HasValue||s.Duration<=0?4:Math.Abs(r.duration.Value-s.Duration);
    }
    static bool SameArtist(string artist,string expected,string first){
        if(Key(artist)==Key(expected))return true;
        return !String.IsNullOrWhiteSpace(first) && Key(Regex.Split(artist??"",@"\s*(?:,|;| & | feat\.? | ft\.? )\s*",RegexOptions.IgnoreCase)[0])==Key(first);
    }
    public static Line[] SelectBest(Record[] records, Song s,string first,string title){
        var choices=(from r in records where r!=null && (r.hasWordSync || !String.IsNullOrWhiteSpace(r.syncedLyrics))
                        let diff=Diff(r,s)
                        where diff<=6 && (Key(Simple(r.trackName??""))==Key(title)||Key(r.trackName)==Key(s.Title))
                           && SameArtist(r.artistName,s.Artist,first)
                        orderby diff<=2?0:1, diff+(Key(r.albumName)==Key(s.Album)?0:.45)
                           +(r.hasWordSync?0:.16)+(Key(r.artistName)==Key(s.Artist)?0:.35)
                        select r).ToArray();
        foreach(var r in choices){
            var lines=Parse(r,s.Duration);
            if(!lines.Any(x=>x.Text.Length>0))continue;
            return lines;
        }
        return AlternateLines(records,s);
    }
    // Some entries have a video duration or a different performance in their word file.
    // Only consider the independent line timestamps after checking they fit this release.
    static Line[] AlternateLines(Record[] records,Song s){
        if(s.Duration<30 || Key(s.Title)=="" || Key(s.Artist)=="")return new Line[0];
        var matches=records.Where(r=>r!=null && !String.IsNullOrWhiteSpace(r.syncedLyrics)
            && Key(r.trackName)==Key(s.Title) && Key(r.artistName)==Key(s.Artist))
            .Select(r=>new {row=r, cues=Parse(new Record{syncedLyrics=r.syncedLyrics},s.Duration)})
            .Where(m=>m.cues.Length>=4 && m.cues.Last().Time<=s.Duration+.5 &&
                m.cues.Last().Time>=s.Duration*.65 && m.cues.Count(x=>x.Text.Length>0)>=4)
            .OrderBy(m=>Key(m.row.albumName)==Key(s.Album)?0:1).ThenBy(m=>Diff(m.row,s)).ToArray();
        foreach(var m in matches){
            var cues=m.cues;
            bool album=Key(s.Album)!="" && Key(m.row.albumName)==Key(s.Album);
            var last=cues.Last(x=>x.Text.Length>0);
            if(s.Duration-last.Time>Math.Min(45,s.Duration*.22) || last.Time>=s.Duration)continue;
            bool corroborated=matches.Any(other=>other.row!=m.row && other.cues.Length==cues.Length &&
                other.cues.Zip(cues,(a,b)=>Math.Abs(a.Time-b.Time)<.18 && Key(a.Text)==Key(b.Text)).All(ok=>ok));
            if(!(corroborated && (album || Diff(m.row,s)<=s.Duration*.15)) && !(album && Diff(m.row,s)<=s.Duration*.055))continue;
            foreach(var cue in cues){cue.Approximate=true;cue.End=Math.Min(cue.End,s.Duration);}
            return cues;
        }
        return new Line[0];
    }
    public static async Task<Line[]> Find(Song s,CancellationToken token){
        var a=Regex.Split(s.Artist,@"\s*(?:,|;| & | feat\.? | ft\.? )\s*",RegexOptions.IgnoreCase)[0];
        var title=Simple(s.Title);
        var records=(await Request("search?"+Query(a,title),token).ConfigureAwait(false)).ToList();
        token.ThrowIfCancellationRequested();
        if(!records.Any(r=>r!=null && Diff(r,s)<=2 && Key(r.albumName)==Key(s.Album)
            && Key(r.trackName)==Key(s.Title) && SameArtist(r.artistName,s.Artist,a) && (r.hasWordSync||!String.IsNullOrWhiteSpace(r.syncedLyrics)))){
            var more=new List<string>();
            if(s.Duration>0)more.Add("get?"+Query(s.Artist,s.Title)+"&album_name="+Q(s.Album)+"&duration="+Math.Round(s.Duration).ToString(CultureInfo.InvariantCulture));
            if(a!=s.Artist || title!=s.Title)more.Add("search?"+Query(s.Artist,s.Title));
            foreach(string url in more){
                token.ThrowIfCancellationRequested();
                try{
                    using(var limit=CancellationTokenSource.CreateLinkedTokenSource(token)){
                        limit.CancelAfter(2300);
                        records.AddRange(await Request(url,limit.Token).ConfigureAwait(false));
                    }
                }catch(HttpRequestException){if(records.Count==0)throw;}catch(OperationCanceledException){token.ThrowIfCancellationRequested();}
                if(records.Any(r=>r!=null && Diff(r,s)<=2 && Key(r.trackName)==Key(s.Title)&&Key(r.albumName)==Key(s.Album) && (r.hasWordSync||!String.IsNullOrWhiteSpace(r.syncedLyrics))))break;
            }
        }
        return SelectBest(records.ToArray(),s,a,title);
    }
    static string Unquote(string s){
        s=s.Trim();
        if(s.Length>=2 && s.StartsWith("'") && s.EndsWith("'"))return s.Substring(1,s.Length-2).Replace("''","'");
        if(s.StartsWith("\"") && s.EndsWith("\""))return new JavaScriptSerializer().Deserialize<string>(s);
        if(s=="|" || s==">" || s=="|-" || s==">-" || s=="|-2")throw new FormatException();
        return s;
    }
    // Only read the flat text and numeric fields in LRCLIB's timed lines.
    static List<Line> ReadWords(string data){
        var lines=new List<Line>(); Line line=null; var words=new List<double>();
        bool started=false;var captions=new List<string>();
        foreach(string part in data.Replace("\r","").Split('\n')){
            if(!started){started=part.Trim()=="lines:";continue;}
            if(part.StartsWith("- text:")){
                line=new Line{Time=-1,Text=Unquote(part.Substring(7)).Trim()};
                lines.Add(line); words.Clear();captions.Clear();
            } else if(line!=null){
                if(part.StartsWith("  - text:")){
                    captions.Add(Unquote(part.Substring(9)));
                    line.WordText=captions.ToArray();
                }
                else if(part.StartsWith("  start_ms:")) line.Time=Double.Parse(part.Substring(11),CultureInfo.InvariantCulture)/1000;
                else if(part.StartsWith("  end_ms:")) line.End=Double.Parse(part.Substring(9),CultureInfo.InvariantCulture)/1000;
                else if(part.StartsWith("    start_ms:")){
                    words.Add(Double.Parse(part.Substring(13),CultureInfo.InvariantCulture)/1000);
                    line.Words=words.ToArray();
                    Array.Resize(ref line.Ends,words.Count);
                }else if(part.StartsWith("    end_ms:") && words.Count>0){
                    line.Ends[words.Count-1]=Double.Parse(part.Substring(11),CultureInfo.InvariantCulture)/1000;
                }
            }
        }
        if(lines.Any(x=>x.Time<0)||!lines.Any(x=>x.Words!=null)) lines.Clear();
        return lines;
    }
    public static void ValidateWords(Line row){
        string[] tokens=row.Text.Split(' ');
        var times=row.Words;
        var names=row.WordText;
        row.Words=null;
        if(times==null || names==null || times.Length!=names.Length || times.Length==0)return;
        var begin=new List<double>();var ends=new List<double>();
        int j=0;
        for(int i=0;i<tokens.Length;i++){
            string want=Key(tokens[i]);
            if(want.Length==0)return;
            while(j<names.Length&&Key(names[j]).Length==0)j++;
            int from=j;string word="";
            while(j<names.Length && word.Length<want.Length)word+=Key(names[j++]);
            if(word!=want || from==j)return;
            double at=times[from];
            if(Double.IsNaN(at) || Double.IsInfinity(at) || at<row.Time-.08 || at>=row.End || (i>0 && at-begin[i-1]<.055))return;
            begin.Add(Math.Max(at,row.Time));
            ends.Add(row.Ends==null || j>row.Ends.Length?0:row.Ends[j-1]);
        }
        if(names.Skip(j).Any(x=>Key(x).Length>0))return;
        row.Words=begin.ToArray();row.Ends=ends.ToArray();
    }
    public static Line[] Parse(Record r,double duration){
        var result=new List<Line>();
        if(r.hasWordSync && !String.IsNullOrWhiteSpace(r.lyricsfile))try{result=ReadWords(r.lyricsfile);}catch(FormatException){}catch(ArgumentException){}catch(OverflowException){}
        if(result.Count==0){
            var rx=new Regex(@"\[(\d{1,3}):(\d\d)(?:[.:](\d{1,3}))?\]");
            foreach(string part in (r.syncedLyrics??"").Split('\n')){
                string txt=Regex.Replace(rx.Replace(part,""),@"<\d+:\d+(?:\.\d+)?>","").Trim();
                foreach(Match m in rx.Matches(part)){
                    double time=60*int.Parse(m.Groups[1].Value)+int.Parse(m.Groups[2].Value)+int.Parse(m.Groups[3].Value.PadRight(3,'0'))/1000.0;
                    result.Add(new Line{Time=time,Text=txt});
                }
            }
        }
        Line[] arr=result.Where(x=>x.Text.Length<500 && x.Time>=0 && x.Time<86400).OrderBy(x=>x.Time)
            .GroupBy(x=>x.Time).Select(g=>g.OrderByDescending(x=>x.Text.Length).First()).ToArray();
        for(int i=0;i<arr.Length;i++){
            Line l=arr[i];
            double next=i+1<arr.Length?arr[i+1].Time:(duration>l.Time?duration:l.Time+6);
            double max=l.Words!=null&&l.Words.Length>0? Math.Max(9,l.Words.Last()-l.Time+Math.Min(6,Math.Max(3.8,l.Ends!=null && l.Ends.Length>0?l.Ends.Last()-l.Words.Last():0))):9;
            l.End=Math.Min(Math.Min(l.Time+max,next), l.End>l.Time?l.End:next);
            l.Text=Regex.Replace(l.Text,@"\s+"," ");
            if(l.Words!=null)ValidateWords(l);
            if(l.Words!=null && l.Words.Length>0)l.Time=Math.Max(l.Time,l.Words[0]);
        }
        return arr;
    }
}
}
