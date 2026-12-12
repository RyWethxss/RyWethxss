using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Diagnostics;
using Forms=System.Windows.Forms;
using Dialog=Microsoft.Win32;
namespace Suzul {
partial class Overlay {
    Settings settings=Settings.Read();
    int generation;
    public Song Track {get{return song;}}
    public string Family {get{return stage.Family;}}
    public int Tone {get{return songTone;}}
    public string[] Players {get{return source.Sessions;}}
    public double Seconds {get{return PlayTime;}}
    public Settings Sources {get{return settings;}}
    public void ApplySources(Settings next){
        next.Save();settings=next;generation++;
        if(request!=null)request.Cancel();
        request=null;busy=false;attempted=false;retry=0;
        song=null;lines=new Line[0];pending=null;lastFlight=null;Opacity=distance.Opacity=0;
        studio.CommitLook();ApplyLook(Prefs.Load());studio.SongChanged(prefs);
        timing.Track(null);studio.TrackTiming(0,false);
        Read(null,null);
    }
    public void RefreshLyrics(){if(song!=null)Find(song);}
    string previousFace,lastFace,faceSong;
    void ChooseFace(){
        if(song!=null && faceSong!=song.Id){previousFace=lastFace;faceSong=song.Id;}
        stage.Family=upcoming.Family=TypeStyles.Resolve(prefs,song==null?"Preview":song.Id,songTone,previousFace);
        if(song!=null)lastFace=stage.Family;
    }
    void ApplyLook(Prefs item){
        prefs=item;stage.StyleData=prefs;ChooseFace();Position();
    }
}
partial class Studio {
    Overlay host;
    int page;
    public bool ConfirmExit(){if(!Discard())return false;editorDirty=false;return true;}
    TextBlock faceLabel;
    TextBox archiveText,archiveTitle,archiveArtist;
    bool editorDirty,loadingEntry;

    public void Attach(Overlay owner){host=owner;}
    public void CommitLook(){Flush();}
    public void SongChanged(Prefs profile){p=profile;dirty=false;if(page<2){Build();PageNote();}}
    void Note(string text){var b=Get<TextBlock>("Footer");b.Text=text;b.ToolTip=text;}
    void PageNote(){
        if(page<2)Note(p.CustomFile!=null?"Bu parçanın özel stili düzenleniyor":"Genel görünüm   ·   Değişiklikler otomatik kaydedilir");
        if(page==2)Note("Oynatıcı değişiklikleri Uygula düğmesiyle kaydedilir.");
        if(page==3)Note("Öncelik yerel arşivde. Sözleri kaydetmek için Arşive kaydet’i kullan.");
        if(page==4)Note("Bağlantı dosyaları bilgisayarında kalır.");
    }
    static Button Btn(string text,Action click,bool primary=false){
        var b=new Button{Content=text,Height=33,Margin=new Thickness(0,0,6,0)};
        if(primary){b.Background=Paint("#184039");b.BorderBrush=Paint("#56CCB1");b.Foreground=Paint("#91F5DB");}
        b.Click+=(s,e)=>click();return b;
    }
    static TextBlock Copy(string t,int size=13){
        return new TextBlock{Text=t,TextWrapping=TextWrapping.Wrap,Foreground=Paint("#B2BBD1"),FontSize=size,Margin=new Thickness(0,4,0,7)};
    }
    static TextBox Box(string text=""){
        return new TextBox{Text=text??"",Background=Paint("#1B1F2E"),Foreground=Paint("#F4F5FF"),BorderBrush=Paint("#373F52"),
            Padding=new Thickness(9,5,8,5),FontSize=14,CaretBrush=Paint("#78F5DA"),VerticalContentAlignment=VerticalAlignment.Center,
            MinHeight=33,SelectionBrush=Paint("#349F91")};
    }
    static ComboBox Combo(IEnumerable<string> names,string current){
        var b=new ComboBox{Height=33,MinWidth=98,Padding=new Thickness(8,3,4,3),Foreground=Paint("#EFF2FD"),Background=Paint("#212637"),MaxDropDownHeight=260};
        foreach(string name in names)b.Items.Add(name);
        b.SelectedItem=current;if(b.SelectedIndex<0)b.SelectedIndex=0;return b;
    }
    static UniformGrid Row(StackPanel panel,int n,int margin,params UIElement[] controls){
        var row=new UniformGrid{Columns=n,Rows=1,Margin=new Thickness(0,margin,-6,0)};
        foreach(var control in controls)row.Children.Add(control);panel.Children.Add(row);return row;
    }
    void Guard(Action action){
        try{action();}catch(Exception ex){Note("İşlem tamamlanamadı. "+ex.Message);}
    }
    void Navigation(){
        var bar=Get<StackPanel>("Nav");
        var labels=new[]{"Görünüm","Tipografi","Oynatıcı","Söz arşivi","Geliştirici"};
        for(int i=0;i<labels.Length;i++){
            int n=i;var b=Btn(labels[n],()=>Tab(n));b.MinWidth=84;bar.Children.Add(b);
        }
        Closing+=(s,e)=>{if(!testing && editorDirty && !Discard())e.Cancel=true;};
        Tab(0);
    }
    bool Discard(){
        return !editorDirty||MessageBox.Show(this,"Kaydedilmemiş söz düzenlemeleri var. Değişikliklerden vazgeçilsin mi?","Süzül",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;
    }
    public void Tab(int index){
        if(page==3&&editorDirty&&!Discard())return;
        editorDirty=false;Flush();Dismiss();page=index;
        var nav=Get<StackPanel>("Nav");
        for(int i=0;i<nav.Children.Count;i++){
            var b=(Button)nav.Children[i];
            b.Foreground=Paint(i==page?"#84F7DA":"#AFB9D0");b.Background=Paint(i==page?"#1D353B":"#10121C");
            b.BorderBrush=Paint(i==page?"#446C6D":"#10121C");
        }
        Get<Grid>("Design").Visibility=page<2?Visibility.Visible:Visibility.Collapsed;
        var work=Get<Grid>("Workspace");work.Visibility=page<2?Visibility.Collapsed:Visibility.Visible;
        work.Children.Clear();work.ColumnDefinitions.Clear();
        Get<Button>("Reset").Visibility=Get<Button>("Example").Visibility=page<2?Visibility.Visible:Visibility.Collapsed;
        PageNote();faceLabel=null;
        if(page<2){Build();return;}
        var left=new StackPanel();var right=new StackPanel();
        work.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(page==3?289:408)});
        work.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(32)});
        work.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(right,2);work.Children.Add(left);work.Children.Add(right);
        if(page==2)PlayerPage(left,right);
        if(page==3)ArchivePage(left,right);
        if(page==4)DeveloperPage(left,right);
    }
    void Typography(){
        var cur=new DockPanel{Height=24};
        faceLabel=Label(host==null?TypeStyles.Resolve(p,"Preview",1):host.Family);
        faceLabel.Foreground=Paint("#80F1D7");DockPanel.SetDock(faceLabel,Dock.Right);cur.Children.Add(faceLabel);
        cur.Children.Add(Label("Kullanılan yazı tipi"));placement.Children.Add(cur);
        Select(placement,new[]{"Parçaya göre","Sabit font","Kendi havuzum"},p.FontMode,v=>{p.FontMode=v;Build();},34,false);
        var font=Combo(TypeStyles.Installed,p.FontName);
        font.ToolTip="Bilgisayarında kurulu yazı tipleri";
        font.SelectionChanged+=(s,e)=>{if(font.SelectedItem!=null){p.FontName=font.SelectedItem.ToString();if(p.FontMode!=2){p.FontMode=1;Build();}Changed();}};
        var fr=new DockPanel{Margin=new Thickness(0,8,0,0)};
        var add=Btn("Havuza ekle",()=>{p.FontMode=2;p.FontPool=String.Join(";",(p.FontPool+";"+p.FontName).Split(';').Distinct());Build();Changed();});
        add.Margin=new Thickness(8,0,0,0);add.Width=115;DockPanel.SetDock(add,Dock.Right);fr.Children.Add(add);fr.Children.Add(font);placement.Children.Add(fr);
        if(p.FontMode==2){
            var pool=Box(p.FontPool);pool.ToolTip="Font adlarını noktalı virgülle ayır. Listeden seçim yapıp Havuza ekle’ye de basabilirsin.";
            pool.Margin=new Thickness(0,6,0,0);pool.TextChanged+=(s,e)=>{p.FontPool=pool.Text;Changed();};placement.Children.Add(pool);
        }else{
            var hint=Copy(p.FontMode==0?"Parça adı ve atmosfer, yazı tipini birlikte belirler.":"Seçilen yazı tipi tüm parçalarda kullanılır.");
            hint.Height=26;placement.Children.Add(hint);
        }
        var pin=Btn(p.CustomFile==null?"Bu parçaya sabitle":"Genel stile dön",()=>Guard(ToggleStyle),true);
        pin.IsEnabled=host!=null&&host.Track!=null;
        Row(placement,3,7,pin,Btn("Stil al",()=>Guard(ImportStyle)),Btn("Stili dışa aktar",()=>Guard(ExportStyle)));
        Heading(options,"Yazı kalınlığı",23);
        Select(options,new[]{"İnce","Normal","Orta","Kalın"},p.Weight,n=>p.Weight=n,33,false);
        Switch(options,"İtalik",p.Italic,b=>p.Italic=b,31);
        Switch(options,"Büyük harf",p.Uppercase,b=>p.Uppercase=b,31);
        Switch(options,"Gölge",p.Shadow,b=>p.Shadow=b,31);
        Switch(options,"Söylenen kelimenin altını çiz",p.Underline,b=>p.Underline=b,31);
        Range(options,"Opaklık",p.Opacity,20,100,n=>"%"+n,n=>p.Opacity=n,30);
        Range(options,"Dış çizgi",p.Outline,0,55,n=>(n*.1).ToString("0.0")+" px",n=>p.Outline=n,30);
        Range(options,"Sözcük aralığı",p.Spacing,60,200,n=>"%"+n,n=>p.Spacing=n,30);
        Range(options,"Yaklaşma",p.Lead,5,65,n=>(n*.1).ToString("0.0")+" sn",n=>p.Lead=n,30);
        Range(options,"Uzak satır",p.FutureOpacity,15,100,n=>"%"+n,n=>p.FutureOpacity=n,30);
        Range(options,"Kaybolma",p.Fade,5,80,n=>n*10+" ms",n=>p.Fade=n,30);
        Switch(options,"Özel renkler",p.CustomInk,b=>{p.CustomInk=b;Build();},34);
        var ink=Btn("Kelime  "+p.Ink,()=>ColorPick(true));ink.Foreground=Paint(p.Ink);
        var accent=Btn("Satır  "+p.Accent,()=>ColorPick(false));accent.Foreground=Paint(p.Accent);
        Row(options,2,3,ink,accent);
    }
    void ColorPick(bool word){
        using(var picker=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(word?p.Ink:p.Accent)}){
            if(picker.ShowDialog()!=Forms.DialogResult.OK)return;
            string val=String.Format("#{0:X2}{1:X2}{2:X2}",picker.Color.R,picker.Color.G,picker.Color.B);
            if(word)p.Ink=val;else p.Accent=val;
            p.CustomInk=true;Build();Changed();
        }
    }
    void ToggleStyle(){
        if(host==null||host.Track==null)return;
        Flush();
        if(p.CustomFile==null){
            var custom=p.Copy();custom.CustomFile=Files.StylePath(host.Track);
            custom.FontName=host.Family;custom.FontMode=1;custom.Export(custom.CustomFile);p=custom;
        }else{
            string file=p.CustomFile;
            if(File.Exists(file))File.Move(file,file+"."+DateTime.UtcNow.Ticks+".bak");
            p=Prefs.Load();
        }
        apply(p);Build();PageNote();
    }
    void ImportStyle(){
        var d=new Dialog.OpenFileDialog{Filter="Süzül stili|*.json"};
        if(d.ShowDialog(this)!=true)return;
        string path=p.CustomFile;p=Prefs.Import(d.FileName);p.CustomFile=path;Build();Changed();
    }
    void ExportStyle(){
        var d=new Dialog.SaveFileDialog{Filter="Süzül stili|*.json",FileName="Stilim.json"};
        if(d.ShowDialog(this)==true){p.Export(d.FileName);Note("Stil dışa aktarıldı.");}
    }

    static void TitleLine(StackPanel panel,string name){
        var t=Label(name);t.FontSize=20;t.Height=37;panel.Children.Add(t);
    }
    static void OpenFolder(string folder){
        if(!Directory.Exists(folder))Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo{FileName=folder,UseShellExecute=true});
    }
    TextBlock connected;
    void UpdatePlaying(){
        if(page!=2 || connected==null)return;
        var now=host==null?null:host.Track;
        var label=now==null?"Bir medya oturumu bekleniyor.":now.Source+"\n"+now.Artist+"   /   "+now.Title;
        if(connected.Text!=label){connected.Text=label;connected.ToolTip=label;}
    }
    void PlayerPage(StackPanel left,StackPanel right){
        Settings data=host==null?new Settings():host.Sources;
        TitleLine(left,"Müzik kaynağı");
        left.Children.Add(Copy("Süzül hangi uygulamayı takip etsin?"));
        string[] names={"Spotify","Windows • etkin oynatıcı","Dosya • now-playing.json"};
        var ids=new List<string>{"Spotify","*","JSON"};
        if(host!=null)ids.AddRange(host.Players.Where(q=>!ids.Contains(q)));
        if(!ids.Contains(data.player))ids.Add(data.player);
        var mode=Combo(names.Concat(ids.Skip(3)),ids.Contains(data.player)&&ids.IndexOf(data.player)<3?names[ids.IndexOf(data.player)]:data.player);
        left.Children.Add(mode);
        var hint=Copy("Etkin oynatıcı modunda Windows’a parça bilgisi gönderen uygulamalar arasından çalan oturum seçilir. Belirli bir uygulamayı seçmek için önce orada bir parça aç.");
        hint.Margin=new Thickness(0,12,0,16);left.Children.Add(hint);
        Row(left,2,0,Btn("Oturumları yenile",()=>Tab(2)),Btn("Bağlantı örneği",()=>Tab(4)));
        TitleLine(left,"Şu anki bağlantı");
        connected=Copy("");connected.MaxHeight=85;connected.TextTrimming=TextTrimming.CharacterEllipsis;
        left.Children.Add(connected);UpdatePlaying();
        left.Children.Add(Copy("Bağlantı değişince aktif parçanın görünümü ve zamanlaması yüklenir."));
        TitleLine(right,"Söz kaynakları");
        right.Children.Add(Copy("İlk olarak bu klasördeki LRC ve JSON kayıtları aranır."));
        var folder=Box(data.library);right.Children.Add(folder);
        Row(right,2,8,Btn("Klasör seç",()=>{
            using(var d=new Forms.FolderBrowserDialog{SelectedPath=folder.Text,Description="Söz arşivini seç"}){
                if(d.ShowDialog()==Forms.DialogResult.OK)folder.Text=d.SelectedPath;
            }
        }),Btn("Klasörü aç",()=>Guard(()=>OpenFolder(folder.Text))));
        bool online=data.online,other=data.otherOnline;
        Switch(right,"Arşivde yoksa LRCLIB’de ara",online,b=>online=b,52);
        Switch(right,"Diğer oynatıcılarda da çevrimiçi ara",other,b=>other=b,37);
        right.Children.Add(Copy("Çevrimiçi aramada sanatçı, başlık ve gerektiğinde albüm ve süre LRCLIB’e gönderilir. Diğer oynatıcılara izin verirsen tarayıcıdaki medya başlıkları da sorgulanabilir."));
        var go=Btn("Uygula",()=>Guard(()=>{
            if(host==null)return;
            if(!Path.IsPathRooted(folder.Text)||folder.Text.StartsWith(@"\\")||folder.Text.Length<3)throw new InvalidDataException("Yerel bir arşiv klasörü seç.");
            var root=Path.GetFullPath(folder.Text);
            Directory.CreateDirectory(root);
            host.ApplySources(new Settings{player=ids[mode.SelectedIndex],library=root,online=online,otherOnline=other});
            Note("Kaynaklar kaydedildi. Oturum yeniden okunuyor.");
        }),true);go.Margin=new Thickness(0,16,0,0);right.Children.Add(go);
    }
    TextBox search;
    ListBox songs;
    List<Track> catalog=new List<Track>();
    string LibraryFolder {get{return host==null?new Settings().library:host.Sources.library;}}
    void ArchivePage(StackPanel left,StackPanel right){
        TitleLine(left,"Söz arşivi");
        search=Box();search.ToolTip="Sanatçı veya başlık ara";search.TextChanged+=(s,e)=>FilterCatalog();
        left.Children.Add(search);
        songs=new ListBox{Height=271,Margin=new Thickness(0,9,0,0),Foreground=Paint("#E2E4EF"),Background=Paint("#191C2A"),BorderBrush=Paint("#303548"),Padding=new Thickness(6),FontSize=14};
        ScrollViewer.SetHorizontalScrollBarVisibility(songs,ScrollBarVisibility.Disabled);
        songs.MouseDoubleClick+=(s,e)=>OpenSelected();left.Children.Add(songs);
        Row(left,2,9,Btn("Seçileni aç",OpenSelected),Btn("Yenile",RefreshCatalog));
        Row(left,2,8,Btn("Yeni kayıt",()=>LoadEntry(new Track())),Btn("Klasörü aç",()=>Guard(()=>OpenFolder(LibraryFolder))));
        TitleLine(right,"Satır düzenleyici");
        var fields=new Grid();fields.ColumnDefinitions.Add(new ColumnDefinition());fields.ColumnDefinitions.Add(new ColumnDefinition());
        archiveArtist=Box();archiveTitle=Box();archiveArtist.Margin=new Thickness(0,0,6,0);
        var fieldLabels=new UniformGrid{Rows=1,Columns=2};fieldLabels.Children.Add(Copy("Sanatçı"));fieldLabels.Children.Add(Copy("Şarkı adı"));right.Children.Add(fieldLabels);
        fields.Children.Add(archiveArtist);fields.Children.Add(archiveTitle);Grid.SetColumn(archiveTitle,1);right.Children.Add(fields);
        archiveText=Box();
        archiveText.FontFamily=new FontFamily("Consolas");archiveText.VerticalContentAlignment=VerticalAlignment.Top;
        archiveText.Height=207;archiveText.AcceptsReturn=true;archiveText.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        archiveText.TextWrapping=TextWrapping.NoWrap;archiveText.HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;
        archiveText.Margin=new Thickness(0,10,0,3);
        foreach(var t in new[]{archiveArtist,archiveTitle,archiveText})t.TextChanged+=(s,e)=>{if(!loadingEntry)editorDirty=true;};
        right.Children.Add(archiveText);
        right.Children.Add(Copy("Her satırın başına [00:12.50] gibi bir zaman ekle. Müzik çalarken “Zaman ekle” geçerli satırı işaretleyip sonrakine geçer.",12));
        Row(right,3,2,Btn("Çalanı al",()=>FillPlaying()),Btn("LRC içe aktar",()=>Guard(ImportLyrics)),Btn("Zaman ekle",()=>Guard(StampLine)));
        Row(right,2,8,Btn("Dosyaya aktar",()=>Guard(ExportLyrics)),Btn("Arşive kaydet",()=>Guard(SaveEntry),true));
        loadingEntry=true;FillPlaying();loadingEntry=false;editorDirty=false;RefreshCatalog();
    }
    int refreshId;
    async void RefreshCatalog(){
        int id=++refreshId;string folder=LibraryFolder;
        try{
            var found=testing?new List<Track>():await Task.Run(()=>Library.All(folder,CancellationToken.None));
            if(id!=refreshId||page!=3)return;
            catalog=found;FilterCatalog();
            Note(catalog.Count==0?"Arşiv boş. LRC içe aktarabilir veya kendi sözlerini ekleyebilirsin.":catalog.Count+" kayıt   ·   Açmak için çift tıkla.");
        }catch(Exception ex){if(id==refreshId)Note(ex.Message);}
    }
    void FilterCatalog(){
        string q=Files.Normalize(search.Text);
        songs.ItemsSource=catalog.Where(t=>Files.Normalize(t.ToString()).Contains(q)).Take(2000).ToList();
    }
    void FillPlaying(){
        if(host==null||host.Track==null)return;
        archiveArtist.Text=host.Track.Artist;archiveTitle.Text=host.Track.Title;
    }
    void OpenSelected(){
        var t=songs.SelectedItem as Track;if(t!=null)LoadEntry(t);
    }
    void LoadEntry(Track item){
        if(!Discard())return;
        loadingEntry=true;archiveArtist.Text=item.artist??"";archiveTitle.Text=item.title??"";
        archiveText.Text=item.lines!=null?Files.Json().Serialize(item.lines):item.lrc??"";
        loadingEntry=false;editorDirty=false;
        Note(item.lines!=null?"Kelime zamanları JSON biçiminde korunur.":"Bir satırı seçip zaman ekleyebilirsin.");
    }
    void ImportLyrics(){
        var file=new Dialog.OpenFileDialog{Filter="Zamanlı şarkı sözleri|*.lrc|UTF-8 metin|*.txt"};
        if(file.ShowDialog(this)!=true || !Discard())return;
        var item=Library.FromLrc(file.FileName);
        if(!String.IsNullOrWhiteSpace(item.artist)){archiveArtist.Text=item.artist;archiveTitle.Text=item.title;}
        else if(archiveTitle.Text=="")archiveTitle.Text=item.title;
        archiveText.Text=item.lrc;editorDirty=true;
        Note("Dosya düzenleyicide. Başlık ve sanatçıyı kontrol edip kaydet.");
    }
    static bool AsJson(string text){return System.Text.RegularExpressions.Regex.IsMatch(text,@"^\s*\[\s*\{");}
    void StampLine(){
        if(host==null||host.Track==null || !host.Track.Playing){Note("Önce bir parça çal.");return;}
        if(AsJson(archiveText.Text)){Note("Zaman ekleme LRC metniyle çalışır.");return;}
        int n=archiveText.GetLineIndexFromCharacterIndex(archiveText.CaretIndex);
        int start=archiveText.GetCharacterIndexFromLineIndex(n);
        string text=archiveText.GetLineText(n).TrimEnd('\n','\r');
        string changed=Library.Stamp(host.Seconds)+System.Text.RegularExpressions.Regex.Replace(text,@"^(?:\[\d+:\d+(?:[.:]\d+)?\]\s*)+","");
        archiveText.Select(start,text.Length);archiveText.SelectedText=changed;
        archiveText.UpdateLayout();
        archiveText.CaretIndex=n+1<archiveText.LineCount?archiveText.GetCharacterIndexFromLineIndex(n+1):archiveText.Text.Length;
        archiveText.Focus();archiveText.ScrollToLine(Math.Min(archiveText.LineCount-1,n+1));
    }
    Track Edited(){
        var t=new Track{title=archiveTitle.Text.Trim(),artist=archiveArtist.Text.Trim()};
        if(t.title.Length==0)throw new InvalidDataException("Şarkı adı gerekli.");
        if(AsJson(archiveText.Text))t.lines=Files.Json().Deserialize<LocalRow[]>(archiveText.Text);
        else t.lrc=archiveText.Text;
        if(!t.Parse(0).Any(z=>z.Text.Length>0))throw new InvalidDataException("En az bir zamanlı söz satırı gerekli.");
        return t;
    }
    void ExportLyrics(){
        var t=Edited();var d=new Dialog.SaveFileDialog{Filter=t.lines==null?"LRC|*.lrc":"Süzül JSON|*.json"};
        if(d.ShowDialog(this)==true){Files.Write(d.FileName,t.lines==null?t.lrc:Files.Json().Serialize(t));Note("Dışa aktarıldı.");}
    }
    void SaveEntry(){
        var t=Edited();string file=Library.FileFor(LibraryFolder,t);
        if(File.Exists(file)&&MessageBox.Show(this,"Bu sanatçı ve şarkı için kayıt var. Önceki sürümü yedekleyip güncelleyelim mi?","Süzül",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        if(File.Exists(file))File.Copy(file,file+"."+DateTime.UtcNow.Ticks+".bak");
        Files.Write(file,Files.Json().Serialize(t));
        editorDirty=false;RefreshCatalog();if(host!=null)host.RefreshLyrics();
        Note("Kaydedildi. Yerel kayıt öncelikli olacak.");
    }
    void DeveloperPage(StackPanel left,StackPanel right){
        TitleLine(left,"Kendi oynatıcını bağla");
        left.Children.Add(Copy("Oynatıcı sekmesinde dosya modunu seç. Kendi uygulamandan aşağıdaki konuma UTF-8 JSON yaz. Süzül, dosyanın son değişim anından itibaren zamanı ilerletir."));
        var path=Box(Settings.PlayerPath);path.IsReadOnly=true;path.ToolTip=Settings.PlayerPath;left.Children.Add(path);
        var code=Box("{\r\n  \"artist\": \"Süzül\",\r\n  \"title\": \"Gece Yolculuğu\",\r\n  \"album\": \"Örnek\",\r\n  \"position\": 2.4, \"duration\": 12,\r\n  \"playing\": true, \"rate\": 1,\r\n  \"level\": 0.62\r\n}");
        code.FontFamily=new FontFamily("Consolas");code.IsReadOnly=true;code.Margin=new Thickness(0,12,0,5);left.Children.Add(code);
        left.Children.Add(Copy("Süreler saniye, ses seviyesi 0–1. Dosyayı her saniye yenile. Altı saniye sonra oturum gizlenir. Duraklatma ve ileri sarmayı hemen yaz."));
        Row(left,2,6,Btn("Veri klasörünü aç",()=>Guard(()=>OpenFolder(Files.Home))),Btn("Oynatıcı ayarları",()=>Tab(2)));
        TitleLine(right,"Kendi söz sağlayıcın");
        right.Children.Add(Copy("Veritabanından aldığın zamanlı sözleri seçilen arşiv klasörüne kaydet. Tek bir JSON nesnesi, kayıt dizisi veya tracks listesi kullanabilirsin."));
        var lib=Box("{\r\n  \"artist\": \"Süzül\",\r\n  \"title\": \"Gece Yolculuğu\",\r\n  \"lines\": [\r\n    {\"time\": 1, \"end\": 4.2,\r\n     \"text\": \"Yıldızlar usulca süzülür\",\r\n     \"words\": [1, 1.8, 2.6]}\r\n  ]\r\n}");
        lib.FontFamily=new FontFamily("Consolas");lib.IsReadOnly=true;right.Children.Add(lib);
        right.Children.Add(Copy("words ve ends alanlarında parçanın başından itibaren saniyeleri kullan. LRC dosya adı için “Sanatçı - Parça.lrc” biçimi de desteklenir."));
        Row(right,2,5,Btn("Arşivi aç",()=>Guard(()=>OpenFolder(LibraryFolder))),Btn("Sözleri yeniden oku",()=>{if(host!=null)host.RefreshLyrics();Note("Sözler yeniden aranıyor.");},true));
    }
}
}
