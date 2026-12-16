using System;
class Tests {
    static void Eq(double a,double b){
        if(!(Math.Abs(a-b)<1e-7))throw new Exception(a+" != "+b);
    }
    static void Main(){
        Eq(Hold.Target(1500,1,2500),1500);
        Eq(Hold.Target(600,2.5,400),240);
        Eq(Hold.Target(600,2.5,110),110);
        Eq(Hold.Target(100,0,500),0);
        Eq(Hold.Target(double.NaN,1,100),0);
        Eq(Hold.Target(0.375,0.125,100),3);
        Hold h=new Hold();
        var a=new Hold.Slot(1); var b=new Hold.Slot(2);
        h.Slots.Add(a);h.Slots.Add(b);
        h.Balance(10000,false);Eq(a.Limit,10000);Eq(b.Limit,5000);
        a.Amount=10000;h.Balance(10000,false);Eq(b.Limit,0);
        a.Amount-=5000;h.Balance(10000,false);
        b.Amount=Hold.Accepted(3000,3000,b.Limit);Eq(b.Amount,2500);
        h.Balance(10000,false);Eq(h.Free,0);Eq(Hold.Accepted(1,1,a.Limit-a.Amount),0);
        b.Amount-=1000;h.Balance(10000,false);Eq(a.Limit,7000);
        a.Amount=7000;h.Balance(10000,false);Eq(h.Free,0);
        h.Balance(8000,false);Eq(a.Limit,7000);Eq(b.Limit,1500);Eq(h.Free,0);
        h.Balance(12000,true);Eq(h.Free,0);
        var c=new Hold.Slot(1);h.Slots[1]=b=new Hold.Slot(5);h.Slots.Add(c);
        a.Amount=1500;b.Amount=200;h.Balance(2500,false);Eq(h.Free,0);
        b.Amount-=100;h.Balance(2500,false);Eq(c.Limit,500);
        c.Amount=500;h.Balance(2500,false);Eq(h.Free,0);
        var rng=new Random(203);
        for(int i=0;i<100000;i++){
            var s=h.Slots[rng.Next(3)];double before=h.Used;
            double delta=rng.Next(2)==0?-Math.Min(s.Amount,rng.NextDouble()*230):
                Hold.Accepted(rng.NextDouble()*250,200,s.Limit-s.Amount);
            s.Amount+=delta;h.Balance(2500,false);
            Eq(before+delta*s.Litres,h.Used);
            if(h.Used>2500.0000001 || s.Amount<0)throw new Exception("overflow");
        }
        h.Slots.Add(new Hold.Slot(double.NaN));h.Balance(3000,false);Eq(h.Free,0);
        Console.WriteLine("PASS budget, shared volume, partial loads, shrink, unknown, KER_Crate, 100000 transfers");
    }
}

