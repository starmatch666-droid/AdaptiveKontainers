using System;
using System.Globalization;
using UnityEngine;

public partial class AKSharedHold {
    static AKSharedHold owner;
    Rect box=new Rect(60,60,780,584);
    Vector2 scroll;
    string query="",amount="0",message="";
    int selected;
    bool locked,onlyStock,budget;
    const string LockKey="AKSharedHoldPanel";
    static readonly Color Ink=new Color(.89f,.94f,.98f), Soft=new Color(.63f,.73f,.8f), Mint=new Color(.31f,.91f,.79f), Gold=new Color(1,.77f,.33f);
    static readonly Color Dark=new Color(.055f,.09f,.13f),Panel=new Color(.092f,.14f,.19f),Blue=new Color(.10f,.29f,.36f);
    static string Num(double x){return x.ToString("N2",CultureInfo.InvariantCulture);}
    [KSPEvent(guiActive=true,guiActiveEditor=true,guiName="管理货物")]
    public void Manage(){
        if(owner==this){ClosePanel();return;}
        if(owner)owner.ClosePanel();
        owner=this;query="";onlyStock=false;budget=false;
        scroll=Vector2.zero;
        if(cargo.Count>0)SelectRow(0);
    }
    void SelectRow(int i){
        selected=i;var r=cargo[i];
        if(!(r.info.unitCost>0))budget=false;
        amount=(r.amount*(budget?r.info.unitCost:1d)).ToString("R",CultureInfo.InvariantCulture);
        message="";
    }
    void Lock(bool on){
        if(locked==on)return;
        locked=on;
        if(on)InputLockManager.SetControlLock(HighLogic.LoadedSceneIsEditor?ControlTypes.EDITOR_LOCK:ControlTypes.CAMERACONTROLS,LockKey);
        else InputLockManager.RemoveControlLock(LockKey);
    }
    void ClosePanel(){if(owner==this){owner=null;Lock(false);}}
    void OnDisable(){ClosePanel();}
    void OnGUI(){
        if(owner!=this)return;
        if(!adaptive || !ready || cargo.Count==0 || (HighLogic.LoadedSceneIsFlight && vessel!=FlightGlobals.ActiveVessel)){ClosePanel();return;}
        var skin=GUI.skin;var matrix=GUI.matrix;GUI.skin=HighLogic.Skin;
        try{
            float scale=Mathf.Min(1f,Screen.width/780f,Screen.height/584f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            box.x=Mathf.Clamp(box.x,0,Mathf.Max(0,Screen.width/scale-box.width));
            box.y=Mathf.Clamp(box.y,0,Mathf.Max(0,Screen.height/scale-box.height));
            Lock(box.Contains(Event.current.mousePosition) || (HighLogic.LoadedSceneIsEditor && (GUI.GetNameOfFocusedControl()??"").StartsWith("ak_")));
            box=GUI.Window(GetInstanceID(),box,Draw,"",GUIStyle.none);
        }finally{GUI.skin=skin;GUI.matrix=matrix;}
    }
    static void Fill(float x,float y,float w,float h,Color color){
        var old=GUI.color;GUI.color=color;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;
    }
    GUIStyle textStyle;
    void Label(float x,float y,float w,string s,Color color,int size=14,bool right=false){
        if(textStyle==null)textStyle=new GUIStyle(GUI.skin.label){wordWrap=false,clipping=TextClipping.Clip,padding=new RectOffset(1,1,0,0)};
        textStyle.fontSize=size;textStyle.normal.textColor=color;
        textStyle.alignment=right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x,y,w,25),s,textStyle);
    }
    bool Btn(float x,float y,float w,string s,bool active=false){
        var rect=new Rect(x,y,w,27);
        bool hot=rect.Contains(Event.current.mousePosition);
        Fill(x,y,w,27,hot?new Color(.15f,.39f,.45f):active?Blue:new Color(.16f,.22f,.29f));
        Label(x+7,y+1,w-12,s,active?Mint:Ink);
        return GUI.Button(rect,"",GUIStyle.none);
    }
    void Draw(int id){
        bool editor=HighLogic.LoadedSceneIsEditor;
        Fill(0,0,780,584,Dark);Fill(0,0,780,43,Panel);
        Label(16,9,160,"自适应集装箱",Mint,18);
        Label(170,9,514,part.partInfo.title,Ink,16);
        if(Btn(707,8,56,"关闭"))ClosePanel();
        Label(16,49,325,"已用  "+Num(hold.Used)+" / "+capacityLitres.ToString("N0")+" L",Ink,16);
        Label(345,49,175,"货重  "+mass.ToString("N3")+" t",Soft);
        Label(518,49,244,"货值  "+Num(value),Gold,16,true);
        Fill(16,82,746,7,Panel);Fill(16,82,746*Mathf.Clamp01((float)(hold.Used/capacityLitres)),7,hold.Free>0?Mint:Gold);
        Label(16,101,49,"搜索",Soft);GUI.SetNextControlName("ak_query");
        string q=GUI.TextField(new Rect(66,100,224,27),query,48);
        if(q!=query){query=q;scroll=Vector2.zero;}
        if(Btn(297,100,56,"重置")){query="";onlyStock=false;scroll=Vector2.zero;}
        if(Btn(362,100,109,onlyStock?"✓ 只看已装":"只看已装",onlyStock)){onlyStock=!onlyStock;scroll=Vector2.zero;}
        Label(487,100,274,hold.Blocked?"异常，停止收货":hold.Used>capacityLitres+1e-6?"超容，请卸货":"剩余  "+Num(hold.Free)+" L",hold.Free>0?Mint:Gold,15,true);
        Fill(16,137,746,28,Panel);
        Label(25,138,255,"货物名称",Soft);Label(288,138,124,"当前数量",Soft,14,true);
        Label(414,138,112,"还能装入",Soft,14,true);Label(530,138,93,"单价",Soft,14,true);
        Label(642,138,112,"资源控制",Soft);
        int count=0;
        foreach(var r in cargo)if(Matches(r))count++;
        scroll=GUI.BeginScrollView(new Rect(16,166,746,224),scroll,new Rect(0,0,720,Math.Max(224,count*32)));
        int y=0;
        for(int i=0;i<cargo.Count;i++){
            var r=cargo[i];if(!Matches(r))continue;
            bool sel=i==selected;
            var line=new Rect(0,y,616,31);
            if(sel || line.Contains(Event.current.mousePosition))Fill(0,y,720,31,sel?Blue:Panel);
            if(sel)Fill(0,y,3,31,Mint);
            Label(9,y+3,264,r.info.displayName+"   "+r.resourceName,sel?Mint:Ink);
            Label(272,y+3,124,Num(r.amount),r.amount>0?Ink:Soft,14,true);
            Label(398,y+3,112,Num(r.maxAmount-r.amount),Soft,14,true);
            Label(514,y+3,93,r.info.unitCost.ToString("0.####"),Gold,14,true);
            if(GUI.Button(line,"",GUIStyle.none)){GUI.FocusControl(null);SelectRow(i);}
            if(!editor && Btn(616,y+2,50,r.isVisible?"隐藏":"显示")){r.isVisible=!r.isVisible;Changed();}
            if(Btn(editor?626:670,y+2,editor?80:50,r.flowState?"流通":"锁定",!r.flowState)){r.flowState=!r.flowState;Changed();}
            y+=32;
        }
        if(count==0)Label(15,75,650,"没有符合条件的货物。可重置搜索或取消只看已装。",Soft);
        GUI.EndScrollView();
        Fill(16,397,746,173,Panel);
        var item=cargo[selected];
        Label(28,405,352,item.info.displayName+"   "+item.resourceName,Mint,16);
        Label(384,405,365,item.info.volume+" L / 单位     单价 "+item.info.unitCost.ToString("0.######")+"     上限 "+Num(item.maxAmount),Ink,14,true);
        if(editor)Edit(item);
        else{
            Label(28,445,710,"目前装载 "+Num(item.amount)+" 单位     占用 "+Num(item.amount*item.info.volume)+" L     货值 "+Num(item.amount*item.info.unitCost),Ink,16);
            Label(28,489,702,"点「显示」可在零件菜单中转运该资源。锁定可暂停常规资源流动。",Soft);
            Label(28,523,706,"所有货种共享剩余空间，各行的可装数量不能相加。",Soft);
        }
        GUI.DragWindow(new Rect(0,0,690,43));
    }
    bool Matches(PartResource r){
        return (!onlyStock || r.amount>0) && (query.Length==0 || (r.info.displayName+" "+r.resourceName).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0);
    }
    void Edit(PartResource r){
        if(Btn(28,439,64,"数量",!budget)){budget=false;SelectRow(selected);GUI.FocusControl(null);}
        if(Btn(97,439,74,"预算",budget)){
            if(r.info.unitCost>0){budget=true;SelectRow(selected);GUI.FocusControl(null);}
            else message="此货物无单价，请按数量设置";
        }
        GUI.SetNextControlName("ak_amount");
        string input=GUI.TextField(new Rect(182,439,163,27),amount,24);
        if(input!=amount){message="";amount=input;}
        double unit=budget?r.info.unitCost:1d;
        double limit=r.maxAmount*unit;
        double x;
        bool valid=double.TryParse(amount,NumberStyles.Float,CultureInfo.InvariantCulture,out x) && x>=0 && !double.IsInfinity(x);
        float pos=valid && limit>0?Mathf.Clamp01((float)(x/limit)):0;
        float slide=GUI.HorizontalSlider(new Rect(362,444,260,21),pos,0,1);
        if(slide!=pos){x=slide*limit;valid=true;amount=x.ToString("R",CultureInfo.InvariantCulture);message="";GUI.FocusControl(null);}
        Label(629,440,115,(limit>0?slide:0).ToString("P1"),Mint,15,true);
        bool apply=Btn(28,480,75,"应用",true) || (Event.current.type==EventType.KeyDown && GUI.GetNameOfFocusedControl()=="ak_amount" && (Event.current.keyCode==KeyCode.Return || Event.current.keyCode==KeyCode.KeypadEnter));
        for(int i=1;i<=4;i++){
            if(Btn(42+i*68,480,62,i==4?"装满":(i*25)+"%")){
                x=limit*(i/4d);valid=true;amount=x.ToString("R",CultureInfo.InvariantCulture);message="";GUI.FocusControl(null);
            }
        }
        if(Btn(382,480,87,"清空此项")){x=0;valid=true;apply=true;amount="0";GUI.FocusControl(null);}
        double target=valid?Hold.Target(x,unit,r.maxAmount):0;
        Label(478,481,269,budget?"本项预算上限  "+Num(limit):"本项数量上限  "+Num(limit),Soft,14,true);
        if(apply){
            if(Event.current.type==EventType.KeyDown)Event.current.Use();
            Sync();
            if(valid && x<=r.maxAmount*unit && HighLogic.LoadedSceneIsEditor){
                r.amount=Hold.Target(x,unit,r.maxAmount);Changed();message="已更新 "+r.info.displayName;
            }
        }
        double diff=target-r.amount;
        if(!valid || x>limit)Label(28,517,698,!valid?"请输入非负数字，小数点用 .":"超出上限，请调低数值或点击装满后应用",Gold);
        else Label(28,517,711,"预览    "+Num(target)+" 单位      本项货值  "+Num(target*r.info.unitCost)+"      整箱货重  "+(mass+diff*r.info.density).ToString("N3")+" t      整箱货值  "+Num(value+diff*r.info.unitCost),Ink);
        Label(28,542,712,message.Length>0?message:"滑块和百分比设置目标总量，按回车或点击应用。清空此项立即生效。",Mint);
    }
}
