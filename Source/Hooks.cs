using System;
using HarmonyLib;
using UnityEngine;
using Firespitter.customization;
[assembly:System.Reflection.AssemblyVersion("0.2.0.0")]

[KSPAddon(KSPAddon.Startup.Instantly,true)]
public class AKHooks : MonoBehaviour {
    internal static bool OK;
    static HarmonyMethod Hook(string n){return new HarmonyMethod(typeof(AKHooks),n);}
    void Awake(){
        if(OK)return;
        try{
            var h=new Harmony("local.ksp.adaptivekontainers");
            h.Patch(AccessTools.Method(typeof(FSfuelSwitch),"setupTankInPart"),prefix:Hook("AllowFixed"));
            h.Patch(AccessTools.Method(typeof(Part),"TransferResource",new Type[]{typeof(PartResource),typeof(double),typeof(Part),typeof(bool)}),
                prefix:Hook("Before"),postfix:Hook("After"));
            OK=true;
            Debug.Log("[AdaptiveKontainers] stock and FS hooks ready");
            var t=AccessTools.TypeByName("ExtraplanetaryLaunchpads.PartResourceContainer");
            if(t!=null){
                h.Patch(AccessTools.PropertySetter(t,"amount"),postfix:Hook("ELChanged"));
                Debug.Log("[AdaptiveKontainers] EL hook ready");
            }
        }catch(Exception e){Debug.LogError("[AdaptiveKontainers] hook failed "+e);}
    }
    static bool AllowFixed(Part __0){
        var m=__0.GetComponent<AKSharedHold>();
        return !m || !m.adaptive;
    }
    static void Before(PartResource __0,ref double __1,bool __3,out AKSharedHold __state){
        __state=null;
        if(__3 || __0==null || !__0.part || !AKSharedHold.Live.TryGetValue(__0.part,out __state))return;
        __state.Sync();
        if(__1>0)__1=Hold.Accepted(__1,__1,__0.maxAmount-__0.amount);
    }
    static void After(AKSharedHold __state){if(__state)__state.Sync();}
    static void ELChanged(PartResource ___partResource){
        AKSharedHold h;
        if(___partResource!=null && ___partResource.part && AKSharedHold.Live.TryGetValue(___partResource.part,out h))h.Sync();
    }
}

