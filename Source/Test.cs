using System;
class Tests {
    static void Eq(double a,double b){
        if(!(Math.Abs(a-b)<1e-7))throw new Exception(a+" != "+b);
    }
    static void Require(bool ok){if(!ok)throw new Exception("rule failed");}
    static void TestRules(){
        var h=new Hold();
        var ore=new Hold.Slot(5){Amount=2529.9065784709796};
        var fert=new Hold.Slot(1);
        var other=new Hold.Slot(1){Amount=2289.9402410665723};
        h.Slots.Add(ore);h.Slots.Add(fert);h.Slots.Add(other);
        h.Balance(15000,false);Eq(h.Free,60.52686657853);
        Require(ore.Configure(true,true,500,100,0));
        h.Balance(15000,false);Eq(ore.Limit,ore.Amount);Eq(ore.Clamp(1),0);
        double excess=ore.Amount-ore.Cap;
        Require(ore.CanDump(excess));Require(!ore.CanDump(ore.Amount));Require(!ore.CanDump(double.NaN));
        ore.Amount-=excess;h.Balance(15000,false);Eq(ore.Amount,500);Eq(ore.Clamp(-999),-400);
        Eq(ore.ClampAt(-50,120),-20);
        Require(fert.Configure(true,true,2000,0,2000));
        h.Balance(15000,false);Eq(other.Limit,10500);Eq(fert.Limit,2000);
        Require(!h.CanReserve(other,13001));Require(h.CanReserve(other,13000));
        fert.Amount=1200;h.Balance(15000,false);Eq(other.Limit,10500);
        ore.Amount=300;ore.Input=false;h.Balance(15000,false);
        Eq(ore.Clamp(15),0);Eq(ore.Clamp(-1000),-200);
        ore.Input=true;ore.Output=false;h.Balance(15000,false);
        Eq(ore.Clamp(300),200);Eq(ore.Clamp(-300),0);Require(!ore.CanDump(1));
        var copy=new Hold.Slot(5);
        Require(copy.Load(ore.Save("Ore").Split(':')) && !copy.Output && copy.Input);
        Eq(copy.Cap,500);Eq(copy.Floor,100);
        Require(!copy.Configure(true,true,10,11,0));Require(!copy.Configure(true,true,10,0,51));
        Require(!copy.Load("Ore:1:1:NaN:0:0".Split(':')));
        Require(copy.Load("Ore:0:1::0:0".Split(':')) && double.IsInfinity(copy.Cap));
        Require(!copy.Input && copy.Output);
        Console.WriteLine("PASS lunar base inventory, dump protection, caps, floors, reservation, flow, persistence");
    }
    static void Main(){
        TestRules();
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
