using System;
using System.Linq;
using System.Collections.Concurrent;
using HarmonyLib;
using UnityEngine;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;

public sealed partial class SurvivalClient {
    DeathLinkService deathLink;
    readonly ConcurrentQueue<DeathLink> remoteDeaths=new ConcurrentQueue<DeathLink>();
    bool observedAlive, wasDead;
    float nextTrap;
    bool remoteDeathPending;
    void InstallExtendedHooks(){
        try {
            var m=AccessTools.Method(typeof(QuestJournal),"CompleteQuest",new[]{typeof(Quest)});
            if(m==null)throw new InvalidOperationException("QuestJournal.CompleteQuest unavailable");
            harmony.Patch(m,postfix:new HarmonyMethod(typeof(SurvivalClient),nameof(BiomeQuestComplete)));
        }catch(Exception e){Log.Error("[AP Survival] Biome quest hook: "+e);}
        InstallAirdropHook();
    }
    static void BiomeQuestComplete(QuestJournal __instance,Quest __0){
        var a=active; var world=GameManager.Instance?.World; var player=world?.GetPrimaryPlayer();
        if(a==null||world==null||player==null||__instance.OwnerPlayer!=player||__0==null||__0.CurrentState!=global::Quest.QuestState.Completed)return;
        try {
            var id=__0.ID.ToLowerInvariant(); if(!quests.ContainsKey(id)||id.Length<5||id[4]<'1'||id[4]>'6')return;
            Vector3 pos, size; if(__0.GetPositionData(out pos,global::Quest.PositionDataTypes.POIPosition)){if(__0.GetPositionData(out size,global::Quest.PositionDataTypes.POISize))pos+=size*.5f;}else if(!__0.GetPositionData(out pos,global::Quest.PositionDataTypes.TreasurePoint))return;
            var b=world.GetBiomeInWorld(Mathf.FloorToInt(pos.x),Mathf.FloorToInt(pos.z)) ?? world.GetBiome(Mathf.FloorToInt(pos.x),Mathf.FloorToInt(pos.z)); string name;
            if(b!=null&&biomes.TryGetValue(b.m_sBiomeName,out name))a.Check("Biome Quest: "+name+": Tier "+id[4]);
        }catch(Exception e){Log.Error("[AP Survival] Biome quest: "+e.Message);}
    }
    void RecordHordeSurvival(){
        var world=GameManager.Instance?.World; if(world==null)return;
        try {
            var journal=offlineJournal??inbox;
            int nights=journal==null?1:journal.RecordHordeDay(world.WorldDay);
            Check("Milestone: Survive First Horde Night");
            for(int n=2;n<=Math.Min(10,nights);n++)Check("Milestone: Survive Horde Night "+n);
        }catch(Exception e){status=e.Message;}
    }
    void ResetDeathLink(){
        var old=deathLink;deathLink=null;
        if(old!=null)try{old.DisableDeathLink();}catch{}
        while(remoteDeaths.TryDequeue(out _)){} observedAlive=false;wasDead=false;remoteDeathPending=false;
    }
    void ConfigureDeathLink(bool enabled){
        if(!enabled)return;
        try {
            var connected=session;var svc=connected.CreateDeathLinkService(); deathLink=svc;
            svc.OnDeathLinkReceived+=d=>{if(ReferenceEquals(session,connected)&&ReferenceEquals(deathLink,svc)&&!string.Equals(d.Source,slot.Trim(),StringComparison.OrdinalIgnoreCase))remoteDeaths.Enqueue(d);};
            svc.EnableDeathLink();
        }catch(Exception e){ResetDeathLink();Log.Error("[AP Survival] DeathLink unavailable: "+e.Message);}
    }
    void TickDeathLink(){
        if(deathLink==null||session==null||!session.Socket.Connected)return;
        var p=GameManager.Instance?.World?.GetPrimaryPlayer();if(p==null||!p.Spawned)return;
        bool dead=p.IsDead();
        if(!dead)observedAlive=true;
        if(dead&&!wasDead&&observedAlive){
            if(!remoteDeathPending)try{deathLink.SendDeathLink(new DeathLink(slot.Trim(),slot.Trim()+" died in 7 Days to Die"));}catch(Exception e){Log.Warning("[AP Survival] DeathLink send: "+e.Message);}
            observedAlive=false;remoteDeathPending=false;
        }
        wasDead=dead;
        bool got=false;while(remoteDeaths.TryDequeue(out _))got=true;
        if(got&&!dead&&!p.IsGodMode.Value){
            remoteDeathPending=true;
            try{p.DamageEntity(new DamageSourceEntity(EnumDamageSource.Internal,EnumDamageTypes.Suicide,p.entityId),30000,false,1f);}catch(Exception e){remoteDeathPending=false;Log.Error("[AP Survival] DeathLink apply: "+e.Message);return;}
            if(!p.IsDead()){remoteDeathPending=false;Log.Warning("[AP Survival] DeathLink did not cause native death");return;}
            networkNotices.Enqueue("DEATH LINK");
        }
    }
    string RewardNativeName(int index,long id){
        string[] names=null;
        switch(id){
            case 7100031:names=new[]{"meleeToolRepairT0StoneAxe","meleeToolAxeT1IronFireaxe","meleeToolAxeT2SteelAxe"};break;
            case 7100032:names=new[]{"meleeWpnClubT0WoodenClub","meleeWpnClubT1BaseballBat","meleeWpnClubT3SteelClub"};break;
            case 7100033:names=new[]{"vehicleBicyclePlaceable","vehicleMinibikePlaceable","vehicleMotorcyclePlaceable","vehicleTruck4x4Placeable","vehicleGyrocopterPlaceable"};break;
        }
        if(names==null)return Catalog.Items[id];
        int ordinal=inbox.RewardOrdinal(index,id);if(ordinal<1)throw new InvalidOperationException("Missing progressive reward history");
        return names[Math.Min(ordinal,names.Length)-1];
    }
    void CheckCombatMilestones(EntityPlayerLocal p){
        if(p==null)return;
        foreach(int n in new[]{10,25,50,100,200,500,1000})if(p.KilledZombies>=n)Check("Combat: Kill "+n+" Zombies");
    }
    void CombatKill(EntityAlive killer,EntityAlive victim){
        var p=GameManager.Instance?.World?.GetPrimaryPlayer();
        if(p==null||killer!=p||victim==null)return;
        var n=victim.EntityClass?.entityClassName;
        if(string.IsNullOrEmpty(n)||!n.StartsWith("zombie",StringComparison.OrdinalIgnoreCase))return;
        foreach(string type in new[]{"Feral","Radiated","Charged"})if(n.EndsWith(type,StringComparison.OrdinalIgnoreCase))Check("Combat: Kill "+type);
        if(n.StartsWith("zombieFatCop",StringComparison.OrdinalIgnoreCase))Check("Combat: Kill Cop");
        if(n.StartsWith("zombieDemolition",StringComparison.OrdinalIgnoreCase))Check("Combat: Kill Demolisher");
    }
    void TickTraps(){
        if(inbox==null||Time.realtimeSinceStartup<nextTrap)return;
        var p=GameManager.Instance?.World?.GetPrimaryPlayer(); if(p==null||!p.Spawned||p.IsDead()||p.IsGodMode.Value)return;
        nextTrap=Time.realtimeSinceStartup+15f;
        if(p.Buffs.HasBuff("buffInjurySlow"))return;
        foreach(int i in inbox.Pending()){
            if(inbox.Item(i)!=7100030)continue;
            inbox.Begin(i);
            var applied=p.Buffs.AddBuff("buffInjurySlow",p.entityId);
            if(applied==EntityBuffs.BuffStatus.Added){inbox.Finish(i);networkNotices.Enqueue("PIEGE : RALENTISSEMENT (6 s)");}
            else {inbox.ReturnUnapplied(i);Log.Warning("[AP Survival] Trap postponed: "+applied);}
            break;
        }
    }
}