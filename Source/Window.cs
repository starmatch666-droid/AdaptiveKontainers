using System;
using System.Globalization;
using UnityEngine;

public partial class AKSharedHold {
    static AKSharedHold owner;
    static Rect box=new Rect(60,60,780,584);
    static float zoom=1;
    float scale, startScale;
    Vector2 dragStart;
    bool resizing, rulesTab, receive, send;
    string capText="",floorText="0",spaceText="0",dumpText="";
    double pending;
    int gripId;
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
        owner=this;rulesTab=false;query="";onlyStock=false;budget=false;
        scroll=Vector2.zero;
        if(cargo.Count>0)SelectRow(0);
    }
    void SelectRow(int i){
        selected=i;var r=cargo[i];
        if(!(r.info.unitCost>0))budget=false;
        amount=(r.amount*(budget?r.info.unitCost:1d)).ToString("R",CultureInfo.InvariantCulture);
        var rule=hold.Slots[i];
        receive=rule.Input;send=rule.Output;
        capText=Hold.Format(rule.Cap);floorText=Hold.Format(rule.Floor);spaceText=Hold.Format(rule.Reserve);
        pending=0;dumpText="";message="";
    }
    void Lock(bool on){
        if(locked==on)return;
        locked=on;
        if(on)InputLockManager.SetControlLock(HighLogic.LoadedSceneIsEditor?ControlTypes.EDITOR_LOCK:ControlTypes.CAMERACONTROLS,LockKey);
        else InputLockManager.RemoveControlLock(LockKey);
    }
    void ClosePanel(){if(owner==this){owner=null;resizing=false;pending=0;Lock(false);}}
    void OnDisable(){ClosePanel();}
    void OnGUI(){
        if(owner!=this)return;
        if(!adaptive || !ready || selected>=cargo.Count || (HighLogic.LoadedSceneIsFlight && vessel!=FlightGlobals.ActiveVessel)){ClosePanel();return;}
        var skin=GUI.skin;var matrix=GUI.matrix;GUI.skin=HighLogic.Skin;
        try{
            float fit=Mathf.Min(Screen.width/780f,Screen.height/584f);
            scale=Mathf.Min(zoom,fit);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            box.x=Mathf.Clamp(box.x,0,Mathf.Max(0,Screen.width/scale-box.width));
            box.y=Mathf.Clamp(box.y,0,Mathf.Max(0,Screen.height/scale-box.height));
            Lock(resizing || box.Contains(Event.current.mousePosition) || (GUI.GetNameOfFocusedControl()??"").StartsWith("ak_"));
            var rect=GUI.Window(GetInstanceID(),box,Draw,"",GUIStyle.none);
            float applied=Mathf.Min(zoom,fit);
            box.x=rect.x*scale/applied;
            box.y=rect.y*scale/applied;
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
        gripId=GUIUtility.GetControlID(39841,FocusType.Passive,new Rect(748,552,32,32));
        Fill(0,0,780,584,Dark);Fill(0,0,780,43,Panel);
        Label(16,9,160,"自适应集装箱",Mint,18);
        Label(170,9,294,part.partInfo.title,Ink,16);
        if(Btn(475,8,105,editor?"装载货物":"库存 / 排放",!rulesTab) && rulesTab){rulesTab=false;SelectRow(selected);GUI.FocusControl(null);}
        if(Btn(585,8,105,"收发规则",rulesTab) && !rulesTab){rulesTab=true;SelectRow(selected);GUI.FocusControl(null);}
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
            var rule=hold.Slots[i];
            string tag=(!rule.Input?"禁收 ":"")+(!rule.Output?"禁出 ":"")+(rule.Reserve>0 || rule.Floor>0 || !double.IsInfinity(rule.Cap)?"限 ":"");
            Label(9,y+3,262,tag+r.info.displayName+"  "+r.resourceName,tag!=""?Gold:sel?Mint:Ink);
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
        if(rulesTab)Rules(item);
        else if(editor)Edit(item);
        else Flight(item);
        ResizeGrip();
        GUI.DragWindow(new Rect(0,0,468,43));
    }
    void ResizeGrip(){
        var e=Event.current;
        Rect area=new Rect(748,552,32,32);
        bool hover=area.Contains(e.mousePosition);
        for(int i=0;i<3;i++)for(int j=0;j<=i;j++)
            Fill(772-6*j,576-6*(i-j),4,4,hover||resizing?Gold:Mint);
        if(hover || resizing){Fill(470,552,277,32,Dark);Label(482,553,260,Mathf.RoundToInt(scale*100)+"%   拖动缩放 · 双击复原",Mint,13,true);}
        if(e.type==EventType.MouseDown && e.button==0 && hover){
            GUI.FocusControl(null);
            if(e.clickCount==2){zoom=1;resizing=false;GUIUtility.hotControl=0;}
            else{
                GUIUtility.hotControl=gripId;
                resizing=true;startScale=scale;dragStart=Input.mousePosition;
            }
            e.Use();
        }
        if(!resizing)return;
        if(e.rawType==EventType.MouseUp || e.type==EventType.Ignore || !Input.GetMouseButton(0)){
            resizing=false;
            if(GUIUtility.hotControl==gripId)GUIUtility.hotControl=0;
            if(e.type==EventType.MouseUp)e.Use();
        }else if(e.type==EventType.MouseDrag){
            Vector2 delta=(Vector2)Input.mousePosition-dragStart;
            float dx=delta.x/780f,dy=-delta.y/584f;
            float max=Mathf.Min((Screen.width-box.x*scale)/780f,(Screen.height-box.y*scale)/584f);
            zoom=Mathf.Clamp(startScale+(Mathf.Abs(dx)>Mathf.Abs(dy)?dx:dy),Mathf.Min(.65f,max),max);
            e.Use();
        }
    }
    string Field(int x,int y,int width,string name,string old){
        GUI.SetNextControlName("ak_"+name);
        string value=GUI.TextField(new Rect(x,y,width,27),old,24);
        if(old!=value)message="";
        return value;
    }
    void Rules(PartResource item){
        if(Btn(28,436,105,receive?"允许收货":"禁止收货",receive)){receive=!receive;message="";}
        if(Btn(139,436,105,send?"允许出货":"禁止出货",send)){send=!send;message="";}
        if(Btn(253,436,121,"恢复本项默认")){
            receive=send=true;capText="";floorText=spaceText="0";message="点击保存规则生效";
        }
        if(Btn(391,436,164,"一键禁止新货种")){
            int n=0;
            foreach(var s in hold.Slots)if(s.Amount==0 && s.Input){s.Input=false;n++;}
            SaveRules();SelectRow(selected);message="已禁止 "+n+" 种空货物收货，现有货种不变";
        }
        if(Btn(562,436,180,"全部货种允许收货")){
            foreach(var s in hold.Slots)s.Input=true;
            SaveRules();SelectRow(selected);message="已开启全部收货，原有上限和流通锁保留";
        }
        Label(28,474,110,"上限（单位）",Soft);capText=Field(121,473,103,"cap",capText);
        Label(234,474,106,"保底（单位）",Soft);floorText=Field(326,473,99,"floor",floorText);
        Label(434,474,86,"预留（L）",Soft);spaceText=Field(507,473,110,"space",spaceText);
        if(Btn(626,473,116,"保存规则",true)){
            double cap,floor,reserve;
            var s=hold.Slots[selected];
            if(!Hold.Parse(capText.Trim(),out cap) || !Hold.Parse(floorText.Trim(),out floor)
                || !Hold.Parse(spaceText.Trim(),out reserve) || !hold.CanReserve(s,reserve)
                || !s.Configure(receive,send,cap,floor,reserve))
                message="检查非负数字、保底和预留不能超过上限，各项预留总和不能超过箱容";
            else{
                SaveRules();GUI.FocusControl(null);
                message=!item.flowState?"规则已保存，货物仍处于锁定状态":item.amount>cap?"已保存，超限库存保留，可切到库存排放":"已保存 "+item.resourceName;
            }
        }
        Label(28,507,715,"上限留空为不限。保底限制出货，预留含已有库存。剩余空位中已预留 "+Num(Math.Min(hold.Free,hold.Reserved))+" L",Soft);
        Label(28,533,714,message!=""?message:"收发开关和数值点保存生效。批量按钮立即生效。锁定优先于收发规则。",Gold);
    }
    void Flight(PartResource item){
        var s=hold.Slots[selected];
        double available=item.flowState?s.Available:0;
        Label(28,433,710,"现有 "+Num(item.amount)+" 单位     占用 "+Num(item.amount*s.Litres)+" L     可排 "+Num(available)+"     上限 "+(double.IsInfinity(s.Cap)?"不限":Num(s.Cap))+"     保底 "+Num(s.Floor),Ink);
        if(pending>0){
            Label(28,468,470,"永久排放 "+item.resourceName+" × "+Hold.Format(pending)+" ？",Gold,16);
            if(Btn(506,466,94,"取消"))pending=0;
            if(Btn(611,466,126,"确认永久排放")){
                Sync();
                if(!HighLogic.LoadedSceneIsFlight || vessel!=FlightGlobals.ActiveVessel || vessel.packed ||
                   part.Resources[item.resourceName]!=item || !item.flowState || !s.CanDump(pending))
                    message="排放已取消，请检查库存、锁定及时间加速";
                else{
                    item.amount-=pending;
                    Changed();message="已排放 "+item.resourceName+" × "+Hold.Format(pending);
                    dumpText="";
                }
                pending=0;
            }
        }else{
            Label(28,467,86,"排放数量",Soft);
            dumpText=Field(108,466,150,"dump",dumpText);
            if(Btn(268,466,70,"一半"))dumpText=Hold.Format(available/2);
            if(Btn(345,466,103,"全部可排"))dumpText=Hold.Format(available);
            if(Btn(455,466,128,"仅超出上限"))dumpText=Hold.Format(Math.Min(available,Math.Max(0,s.Amount-s.Cap)));
            if(Btn(607,466,130,"预览排放")){
                double qty;
                if(!Hold.Parse(dumpText.Trim(),out qty) || !s.CanDump(qty) || !item.flowState)
                    message="请输入有效排放量，检查保底、出货开关及流通锁";
                else{pending=qty;message="";GUI.FocusControl(null);}
            }
        }
        double preview;
        if(pending>0)preview=pending;
        else if(!Hold.Parse(dumpText.Trim(),out preview) || !s.CanDump(preview))preview=0;
        Label(28,502,715,preview>0?"预计释放 "+Num(preview*s.Litres)+" L     减重 "+(preview*item.info.density).ToString("N3")+" t     剩余 "+Num(item.amount-preview)+" 单位":"点「显示」可在零件菜单转运。点「收发规则」设置上限和保底。",Soft);
        Label(28,530,714,message!=""?message:pending>0?"排放无法撤销，只影响本箱选定的货物。":"排放前建议先限制收货，避免自动补满。",Gold);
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
