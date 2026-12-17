using System;
using System.Collections.Generic;
using Firespitter.customization;
using UnityEngine;
using System.Globalization;

public partial class AKSharedHold : PartModule, IPartCostModifier {
    [KSPField] public double capacityLitres;
    [KSPField(isPersistant=true)] public bool adaptive;
    [KSPField(isPersistant=true)] public string previous = "";
    [KSPField(isPersistant=true)] public string cargoRules = "";
    [KSPField(guiActive=true,guiActiveEditor=true,guiName="货箱")] public string status="固定模式";
    internal static readonly Dictionary<Part,AKSharedHold> Live=new Dictionary<Part,AKSharedHold>();
    void OnDestroy(){if(!ReferenceEquals(part,null))Live.Remove(part); ClosePanel();}
    readonly Hold hold=new Hold();
    readonly List<PartResource> cargo=new List<PartResource>();
    readonly Dictionary<BaseEvent,bool> switches=new Dictionary<BaseEvent,bool>();
    bool ready, busy, warned;
    double mass, value;
    float next;
    FSfuelSwitch fs;
    public override string GetInfo(){return "可切换自适应干货仓 · "+capacityLitres+" L";}
    public override void OnStart(StartState state){
        base.OnStart(state);
        fs=part.GetComponent<FSfuelSwitch>();
        if(!fs)return;
        foreach(PartModule m in part.Modules)
            if(m is FSfuelSwitch || m is FStextureSwitch2)
                foreach(BaseEvent e in m.Events) switches[e]=e.active;
        ready=true;
        Setup();
    }
    void Setup(){
        foreach(var item in switches)item.Key.active=!adaptive && item.Value;
        Events["ToggleHold"].guiName=adaptive?"恢复固定货箱":"启用自适应货箱";
        Events["Manage"].active=adaptive;
        status="固定模式";
        cargo.Clear();hold.Slots.Clear();
        if(!adaptive){Live.Remove(part);return;}
        Live[part]=this;
        foreach(string raw in fs.resourceNames.Split(';',',')){
            string n=raw.Trim();
            var d=PartResourceLibrary.Instance.GetDefinition(n);
            if(n=="LiquidFuel" || n=="Oxidizer" || n=="LqdHydrogen" || n=="Water" || n=="Chemicals" || n=="MonoPropellant" || n=="ElectricCharge")continue;
            if(d==null || !Hold.Valid(d.volume))continue;
            var r=part.Resources[n];
            if(r==null){
                var node=new ConfigNode("RESOURCE");
                node.AddValue("name",n);node.AddValue("amount",0);node.AddValue("maxAmount",capacityLitres/d.volume);
                node.AddValue("isTweakable",false);node.AddValue("isVisible",false);
                r=part.AddResource(node);
            }
            if(r==null || cargo.Contains(r))continue;
            r.isTweakable=HighLogic.LoadedSceneIsFlight;
            r.isVisible=false;
            cargo.Add(r);
            hold.Slots.Add(new Hold.Slot(d.volume));
        }
        foreach(string line in cargoRules.Split('|')){
            var f=line.Split(':');
            int i=cargo.FindIndex(r=>r.resourceName==f[0]);
            if(i>=0 && !hold.Slots[i].Load(f))Debug.LogWarning("[AdaptiveKontainers] Invalid rule "+line);
        }
        Sync();
        Summary();
        Debug.Log("[AdaptiveKontainers] "+part.name+" "+cargo.Count+" resources, "+status);
    }
    void SaveRules(){
        var rules=new List<string>();
        for(int i=0;i<cargo.Count;i++){
            var line=hold.Slots[i].Save(cargo[i].resourceName);
            if(line.Length>0)rules.Add(line);
        }
        cargoRules=string.Join("|",rules.ToArray());
        Changed();
    }
    internal Hold.Slot FindSlot(PartResource r){
        int i=cargo.IndexOf(r);
        return i<0?null:hold.Slots[i];
    }
    internal void Sync(){
        if(!ready || !adaptive || busy)return;
        busy=true;
        try{
            mass=value=0;
            bool unknown=part.Resources.Count!=(cargo.Count+(part.Resources["ElectricCharge"]==null?0:1)) || !AKHooks.OK;
            for(int i=0;i<cargo.Count;i++){
                var r=cargo[i];
                if(part.Resources[r.resourceName]!=r)unknown=true;
                hold.Slots[i].Amount=r.amount;
                mass+=r.amount*r.info.density;value+=r.amount*r.info.unitCost;
            }
            hold.Balance(capacityLitres,unknown);
            for(int i=0;i<cargo.Count;i++)cargo[i].maxAmount=hold.Slots[i].Limit;
            if(!warned && (hold.Blocked || hold.Used>capacityLitres+0.000001)){
                warned=true;
                Debug.LogWarning("[AdaptiveKontainers] blocked or over capacity, preserving inventory");
            }
        }finally{busy=false;}
    }
    void Summary(){
        status=(hold.Blocked?"异常，停止收货 ":hold.Used>capacityLitres+1e-6?"超容 ":hold.Free<=1e-8?"已满 ":"自适应 ")+
            string.Format("{0:N1} / {1:N0} L",hold.Used,capacityLitres);
    }
    void FixedUpdate(){if(ready && adaptive)Sync();}
    void LateUpdate(){
        if(!ready || !adaptive)return;
        Sync();
        if(Time.unscaledTime>next){Summary();next=Time.unscaledTime+0.25f;}
    }
    void Changed(){
        if(adaptive){Sync();Summary();}
        if(part.SimulationResources!=null)part.ResetSimulationResources();
        if(HighLogic.LoadedSceneIsEditor && EditorLogic.fetch)
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        var ui=UIPartActionController.Instance;
        if(ui){var win=ui.GetItem(part,false);if(win){win.CreatePartList(true);win.displayDirty=true;}}
    }
    [KSPEvent(guiActiveEditor=true,guiName="启用自适应货箱")]
    public void ToggleHold(){
        if(!ready || !HighLogic.LoadedSceneIsEditor)return;
        if(!adaptive && part.Resources.Count==1 && Math.Abs(part.Resources[0].maxAmount * part.Resources[0].info.volume-capacityLitres)>0.5){
            Notice("请先恢复标准尺寸并选用材料套件空箱");return;
        }
        if(!AKHooks.OK){Notice("插件挂钩异常，请查看 KSP.log");return;}
        foreach(var r in part.Resources)if(r.resourceName!="ElectricCharge" && r.amount!=0){Notice("请先清空货物");return;}
        if(!adaptive){
            var names=new List<string>();
            foreach(var r in part.Resources)
                if(r.resourceName!="ElectricCharge")names.Add(r.resourceName+":"+r.maxAmount.ToString("R",CultureInfo.InvariantCulture)+":"+(r.flowState?"1":"0"));
            if(names.Count==0){Notice("请先选择原货箱类型");return;}
            previous=string.Join("|",names.ToArray());
            RemoveFreight();
            adaptive=true;
            Setup();
        }else{
            var restore=new List<ConfigNode>();
            foreach(var line in previous.Split('|')){
                var f=line.Split(':');double limit;
                if(f.Length!=3 || PartResourceLibrary.Instance.GetDefinition(f[0])==null ||
                  !double.TryParse(f[1],NumberStyles.Float,CultureInfo.InvariantCulture,out limit) || !Hold.Valid(limit)){
                    Notice("无法恢复原配置，保留自适应模式");return;
                }
                var node=new ConfigNode("RESOURCE");node.AddValue("name",f[0]);node.AddValue("amount",0);
                node.AddValue("maxAmount",limit);node.AddValue("flowState",f[2]=="1");restore.Add(node);
            }
            ClosePanel(); adaptive=false;
            RemoveFreight();
            foreach(var node in restore)part.AddResource(node);
            Setup();
        }
        Changed();
    }
    void RemoveFreight(){
        for(int i=part.Resources.Count-1;i>=0;i--){
            var r=part.Resources[i];
            if(r.resourceName=="ElectricCharge")continue;
            part.Resources.Remove(r);
            if(part.SimulationResources!=null && part.SimulationResources.Contains(r.info.id))
                part.SimulationResources.Remove(r.resourceName);
        }
    }
    static void Notice(string s){ScreenMessages.PostScreenMessage(s,3,ScreenMessageStyle.UPPER_CENTER);}
    // KSP deducts the nominal full resource cost before adding actual contents.
    public float GetModuleCost(float defaultCost,ModifierStagingSituation sit){
        if(!adaptive || !part || part.Resources==null)return 0;
        double full=0;
        foreach(var r in part.Resources)if(r.resourceName!="ElectricCharge")full+=r.maxAmount*r.info.unitCost;
        var fuel=fs?fs:part.GetComponent<FSfuelSwitch>();
        return (float)full-(fuel?fuel.GetModuleCost(defaultCost,sit):0f);
    }
    public ModifierChangeWhen GetModuleCostChangeWhen(){return ModifierChangeWhen.CONSTANTLY;}
}
