using System;
using HarmonyLib;
using UnityEngine;
using Firespitter.customization;
[assembly:System.Reflection.AssemblyVersion("0.3.0.0")]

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
            Debug.Log("[AdaptiveKontainers] 0.3.0 stock and FS hooks ready");
            var t=AccessTools.TypeByName("ExtraplanetaryLaunchpads.PartResourceContainer");
            if(t!=null){
                h.Patch(AccessTools.PropertyGetter(t,"amount"),postfix:Hook("ELAvailable"));
                h.Patch(AccessTools.PropertyGetter(t,"maxAmount"),postfix:Hook("ELCapacity"));
                h.Patch(AccessTools.PropertySetter(t,"amount"),prefix:Hook("ELWrite"),postfix:Hook("ELChanged"));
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
        if(__0==null || !__0.part || !AKSharedHold.Live.TryGetValue(__0.part,out __state))return;
        __state.Sync();
        var actual=__3?__0.part.Resources[__0.resourceName]:__0;
        var slot=__state.FindSlot(actual);
        if(slot!=null)__1=actual.flowState?slot.ClampAt(__1,__0.amount):0;
    }
    static void After(AKSharedHold __state){if(__state)__state.Sync();}
    // EL uses absolute inventory values. Expose the removable fraction and map writes back.
    static Hold.Slot ELSlot(PartResource r){
        AKSharedHold m;
        if(r==null || !r.part || !AKSharedHold.Live.TryGetValue(r.part,out m))return null;
        m.Sync();
        return m.FindSlot(r);
    }
    static void ELAvailable(PartResource ___partResource,ref double __result){
        var s=ELSlot(___partResource);
        if(s!=null)__result=___partResource.flowState?s.Available:0;
    }
    static void ELCapacity(PartResource ___partResource,ref double __result){
        var s=ELSlot(___partResource);
        if(s!=null)__result=___partResource.flowState?s.Available+(s.Limit-s.Amount):0;
    }
    static void ELWrite(PartResource ___partResource,ref double __0){
        var s=ELSlot(___partResource);
        if(s!=null)__0=s.Amount+(___partResource.flowState?s.Clamp(__0-s.Available):0);
    }
    static void ELChanged(PartResource ___partResource){
        AKSharedHold h;
        if(___partResource!=null && ___partResource.part && AKSharedHold.Live.TryGetValue(___partResource.part,out h))h.Sync();
    }
}
