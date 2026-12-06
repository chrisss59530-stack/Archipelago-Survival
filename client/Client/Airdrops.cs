using System;
using System.Linq;
using HarmonyLib;

public sealed partial class SurvivalClient {
    static bool IsAirdropId(long id)=>id>Catalog.AirdropBase&&id<=Catalog.AirdropBase+Catalog.MaxAirdrops;
    void InstallAirdropHook(){
        try {
            var m=AccessTools.Method(typeof(XUiC_BagStorageWindowGroup),"OnOpen",Type.EmptyTypes);
            if(m==null)throw new InvalidOperationException("Native entity loot response unavailable");
            harmony.Patch(m,postfix:new HarmonyMethod(typeof(SurvivalClient),nameof(AirdropOpened)));
            Log.Out("[AP Survival] Native airdrop hook installed");
        }catch(Exception e){Log.Error("[AP Survival] Airdrop hook: "+e.Message);}
    }
    static void AirdropOpened(XUiC_BagStorageWindowGroup __instance){
        var a=active;var crate=__instance?.Entity as EntitySupplyCrate; var ui=LocalPlayerUI.primaryUI;
        if(a==null||ui==null||__instance.Bag==null||crate==null||crate.entityId<=0||crate.bag==null||!string.Equals(crate.GetLootList(),"airDrop",StringComparison.OrdinalIgnoreCase))return;
        try {
            var world=GameManager.Instance?.World;if(world==null||world.IsEditor()||world.GetPrimaryPlayer()==null)return;
            var key="airdrop-entity-"+crate.entityId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            long id=a.inbox!=null?a.inbox.ClaimCache(key,Catalog.AirdropBase,a.available.Count(IsAirdropId),a.checkedIds):a.offlineJournal!=null?a.offlineJournal.ClaimCache(key,Catalog.AirdropBase,Catalog.MaxAirdrops,new long[0]):0;
            if(id!=0)Log.Out("[AP Survival] Airdrop discovered "+(id-Catalog.AirdropBase));
        }catch(Exception e){Log.Error("[AP Survival] Airdrop: "+e.Message);}
    }
}
