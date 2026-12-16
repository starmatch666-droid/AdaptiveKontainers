using System;
using System.Collections.Generic;

// Shared by the KSP adapter and standalone regression tests.
internal sealed class Hold {
    internal sealed class Slot {
        internal readonly double Litres;
        internal double Amount, Limit;
        internal Slot(double litres) { Litres=litres; }
    }
    internal readonly List<Slot> Slots = new List<Slot>();
    internal double Capacity, Used, Free;
    internal bool Blocked;
    internal static bool Valid(double x) { return x>0 && !double.IsInfinity(x); }
    internal void Balance(double capacity, bool unknown) {
        Capacity=capacity;
        Blocked=unknown || !Valid(capacity);
        Used=0;
        foreach(var s in Slots) {
            if(!Valid(s.Litres) || !(s.Amount>=0) || double.IsInfinity(s.Amount)) Blocked=true;
            else Used+=s.Litres*s.Amount;
        }
        Free=Blocked ? 0 : Math.Max(0,Capacity-Used);
        foreach(var s in Slots)
            s.Limit=Free==0 ? s.Amount : s.Amount+Free/s.Litres;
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

