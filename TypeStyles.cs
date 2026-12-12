using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;
namespace Suzul {
static class TypeStyles {
    static readonly HashSet<string> Allowed=new HashSet<string>(Fonts.SystemFontFamilies.Select(f=>f.Source),StringComparer.OrdinalIgnoreCase);
    public static readonly string[] Installed=Allowed.Where(n=>!n.StartsWith("@")).OrderBy(n=>n).ToArray();
    static readonly string[][] Families={
        new[]{"Georgia","Cambria","Constantia","Palatino Linotype","Bahnschrift","Corbel"},
        new[]{"Constantia","Georgia","Cambria","Palatino Linotype","Sitka Text"},
        new[]{"Bahnschrift","Corbel","Cambria","Candara","Georgia"},
        new[]{"Cambria","Palatino Linotype","Constantia","Bahnschrift","Georgia","Corbel"}
    };
    public static string Resolve(Prefs p,string id,int mood,string previous=null){
        if(p.FontMode==1 && Allowed.Contains(p.FontName))return p.FontName;
        var pool=p.FontMode==2?(p.FontPool??"").Split(';').Select(n=>n.Trim()).Where(Allowed.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToArray():
            Families[Prefs.Limit(mood,0,3)].Where(Allowed.Contains).ToArray();
        if(pool.Length==0)return Allowed.Contains("Georgia")?"Georgia":"Segoe UI";
        uint h=2166136261;
        foreach(char c in id??"")h=unchecked((h^c)*16777619);
        int idx=(int)(h%pool.Length);
        if(pool.Length>1 && String.Equals(pool[idx],previous,StringComparison.OrdinalIgnoreCase))idx=(idx+1)%pool.Length;
        return pool[idx];
    }
    public static Typeface Face(Prefs p,string family){
        var weight=new[]{FontWeights.Light,FontWeights.Normal,FontWeights.SemiBold,FontWeights.Bold}[p.Weight];
        return new Typeface(new FontFamily(Allowed.Contains(family)?family:"Georgia"),p.Italic?FontStyles.Italic:FontStyles.Normal,weight,FontStretches.Normal);
    }
}
}
