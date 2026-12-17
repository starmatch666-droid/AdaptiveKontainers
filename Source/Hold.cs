using System;
using System.Globalization;
using System.Collections.Generic;

// Shared by the KSP adapter and standalone regression tests.
internal sealed class Hold {
    internal sealed class Slot {
        internal readonly double Litres;
        internal double Amount, Limit, Floor, Reserve;
        internal double Cap=double.PositiveInfinity;
        internal bool Input=true, Output=true;
        internal double Available {get{return Output?Math.Max(0,Amount-Floor):0;}}
        internal double Clamp(double delta){
            return ClampAt(delta,Amount);
        }
        internal double ClampAt(double delta,double current){
            if(delta>0)return Input?Accepted(delta,delta,Limit-current):0;
            return Output?-Accepted(-delta,-delta,current-Floor):0;
        }
        internal bool CanDump(double qty){
            return Valid(qty) && qty<=Available && Amount-qty<Amount;
        }
        internal bool Configure(bool input,bool output,double cap,double floor,double reserve){
            if(!(cap>=0 && floor>=0 && floor<=cap && reserve>=0 && reserve<=cap*Litres)
                || double.IsInfinity(floor) || double.IsInfinity(reserve))return false;
            Input=input;Output=output;Cap=cap;Floor=floor;Reserve=reserve;
            return true;
        }
        internal string Save(string name){
            if(Input && Output && double.IsInfinity(Cap) && Floor==0 && Reserve==0)return "";
            return string.Join(":",new[]{name,Input?"1":"0",Output?"1":"0",Format(Cap),Format(Floor),Format(Reserve)});
        }
        internal bool Load(string[] f){
            double cap,floor,reserve;
            return f.Length==6 && (f[1]=="1"||f[1]=="0") && (f[2]=="1"||f[2]=="0") &&
                Parse(f[3],out cap) && Parse(f[4],out floor) && Parse(f[5],out reserve) &&
                Configure(f[1]=="1",f[2]=="1",cap,floor,reserve);
        }
        internal Slot(double litres) { Litres=litres; }
    }
    internal readonly List<Slot> Slots = new List<Slot>();
    internal double Capacity, Used, Free, Reserved;
    internal static string Format(double n){return double.IsPositiveInfinity(n)?"":n.ToString("R",CultureInfo.InvariantCulture);}
    internal static bool Parse(string s,out double n){
        if(string.IsNullOrEmpty(s)){n=double.PositiveInfinity;return true;}
        return double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out n) && n>=0 && !double.IsInfinity(n);
    }
    internal bool CanReserve(Slot target,double litres){
        foreach(var s in Slots)if(s!=target)litres+=s.Reserve;
        return litres<=Capacity;
    }
    internal bool Blocked;
    internal static bool Valid(double x) { return x>0 && !double.IsInfinity(x); }
    internal void Balance(double capacity, bool unknown) {
        Capacity=capacity;
        Blocked=unknown || !Valid(capacity);
        Used=Reserved=0;
        foreach(var s in Slots) {
            if(!Valid(s.Litres) || !(s.Amount>=0) || double.IsInfinity(s.Amount)) Blocked=true;
            else {
                Used+=s.Litres*s.Amount;
                Reserved+=Math.Max(0,s.Reserve-s.Litres*s.Amount);
            }
        }
        Free=Blocked ? 0 : Math.Max(0,Capacity-Used);
        foreach(var s in Slots){
            s.Limit=s.Amount;
            if(Free<=0 || !s.Input)continue;
            double others=Math.Max(0,Reserved-Math.Max(0,s.Reserve-s.Amount*s.Litres));
            double room=Math.Max(0,Free-others)/s.Litres;
            s.Limit=Math.Max(s.Amount,Math.Min(s.Cap,s.Amount+room));
        }
    }
    internal static double Target(double input,double unit,double limit) {
        if(!Valid(unit) || !Valid(input) || !Valid(limit))return 0;
        return Math.Min(limit,input/unit);
    }
    internal static double Accepted(double request,double available,double room) {
        if(!(request>0 && available>0 && room>0)) return 0;
        return Math.Min(request,Math.Min(available,room));
    }
}
