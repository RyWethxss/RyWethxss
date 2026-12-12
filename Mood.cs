using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Globalization;
namespace Suzul {
static class Mood {
    // A local, conservative estimate. A high peak alone should not brighten a sad song.
    const string Sad="yalnız|yalniz|üzgün|uzgun|hüz|sevda|keder|kırıl|kırık|üzül|ayrıl|ayrılık|öld|ölü|kanıyor|ağla|ağlı|ağrı|hasret|özle|acı|gidiyor|veda|terk|kaybet|pişman|yaralı|yara|sensiz|dönme|gitti|yorgun|değildir|çare|unutt|unutam|karanlık|gözyaş|kalbim|kaldım|efkar|bitti|yalana|tutamıyor|depres|melankol|broken|lost|tears|missing|sad|alone|hurt|cry|lonely|goodbye|without|pain|heartbreak|sorrow|miss";
    const string Warm="seviyor|sevgili|aşk|güzel|güneş|umut|bahar|dans|gülüş|mutlu|öper|gülümse|yazın|love|dance|sunshine|smile|happy|summer|joy";
    static int Score(string input,string stems){
        string text=(input??"").ToLower(CultureInfo.GetCultureInfo("tr-TR")).Replace('ı','i');
        var keys=stems.Replace('ı','i').Split('|');
        var words=Regex.Split(text,@"[^\p{L}]+").Where(x=>x.Length>0).Distinct().ToArray();
        return keys.Count(k=>words.Any(w=>w.StartsWith(k,StringComparison.Ordinal)));
    }
    public static int Choose(string title,Line[] rows){
        string words=String.Join(" ",rows.Select(l=>l.Text));
        int sad=Score(title,Sad)*3+Score(words,Sad);
        int warm=Score(title,Warm)*2+Score(words,Warm);
        if(sad>=2 || sad>warm)return 1;
        if(warm>=2 && sad==0)return 2;
        return 3;
    }
}
}
