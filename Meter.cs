using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace Suzul {
[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class EndpointList {}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IEndpoints {void Skip(); void Default(int flow,int role,out IDevice device);}
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice {void Activate(ref Guid id,int context,IntPtr param,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
[ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IManager {void Skip1();void Skip2();void Sessions(out ISessions s);}
[ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISessions {void Count(out int n);void Item(int n,[MarshalAs(UnmanagedType.IUnknown)]out object item);}
[ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISession {
    void State(out int state); void S2(); void S3();void S4();void S5();void S6();void S7();
    void S8();void S9();void S10();void S11();void Pid(out uint pid);
}
[ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ILevel {void Peak(out float peak);}
class Meter {
    ILevel meter;
    double next, level, ceiling=.08;
    public bool Connected {get{return meter!=null;}}
    public double Read(double now){
        if(now>=next){
            next=now+6;
            try{meter=Find();}catch{meter=null;}
        }
        if(meter==null)return -1;
        try{
            float v;meter.Peak(out v);
            ceiling=Math.Max(.015,Math.Max(v,ceiling*.985));
            double target=Math.Min(1,v/ceiling);
            level+=(target-level)*(target>level?.62:.22);
            return level;
        }catch{meter=null;return -1;}
    }
    static ILevel Find(){
        var list=(IEndpoints)new EndpointList();
        IDevice device;list.Default(0,1,out device);
        object obj; Guid id=typeof(IManager).GUID;
        device.Activate(ref id,23,IntPtr.Zero,out obj);
        ISessions sessions;((IManager)obj).Sessions(out sessions);
        int count;sessions.Count(out count);
        for(int i=0;i<count;i++)try{
            object o;sessions.Item(i,out o);var s=(ISession)o;
            int state; s.State(out state); if(state!=1)continue;
            uint pid;s.Pid(out pid);if(pid==0)continue;
            using(var p=Process.GetProcessById((int)pid)){
                if(String.Equals(p.ProcessName,"Spotify",StringComparison.OrdinalIgnoreCase))return (ILevel)o;
            }
        }catch{}
        return null;
    }
}
}
