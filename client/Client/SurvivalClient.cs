using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Archipelago.MultiClient.Net.Packets;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using HarmonyLib;
using UnityEngine;

public sealed class ModApi : IModApi {
    GameObject panel;
    public void InitMod(Mod mod) {
#if APSURVIVAL_QA
        QAAutoSpawn.Install();
#endif
        ModEvents.GameStartDone.RegisterHandler(Start);
        ModEvents.GameShutdown.RegisterHandler(Stop);
    }
    void Start(ref ModEvents.SGameStartDoneData data) {
        if(panel!=null)return;
        panel=new GameObject("APSurvival");
        panel.AddComponent<SurvivalClient>();
    }
    void Stop(ref ModEvents.SGameShutdownData data) {
        if(panel!=null)UnityEngine.Object.Destroy(panel);
        panel=null;
    }
}

public sealed partial class SurvivalClient : MonoBehaviour {
    static SurvivalClient active;
    ArchipelagoSession session;
    DurableInbox inbox;
    Harmony harmony;
    string host="archipelago.gg", port="38281", slot="Chris", password="", status="Not connected";
    bool open=true,goalSent,hooked;
    int count,goal,received; long[][] goalGroups; bool goalAny;
    float next;
    readonly ConcurrentQueue<string> networkNotices = new ConcurrentQueue<string>();
    readonly List<string> recentNotices = new List<string>();
    string banner = "";
    float bannerUntil;
    readonly HashSet<long> checkedIds=new HashSet<long>();
    readonly ConcurrentQueue<KeyValuePair<ArchipelagoSession,long>> acknowledgements=new ConcurrentQueue<KeyValuePair<ArchipelagoSession,long>>();
    Task sendTask;
    float sendDeadline;
    bool sendingGoal;
    void SendPacket(ArchipelagoPacketBase packet,bool goalPacket=false){
        sendTask=session.Socket.SendPacketAsync(packet);
        sendDeadline=Time.realtimeSinceStartup+10f;
        sendingGoal=goalPacket;
    }
    readonly HashSet<long> available=new HashSet<long>();
    static readonly Dictionary<string,string> biomes=new Dictionary<string,string>{{"pine_forest","Forest"},{"desert","Desert"},{"snow","Snow"},{"wasteland","Wasteland"},{"burnt_forest","Burnt Forest"}};
    static readonly Dictionary<string,string> crafts=new Dictionary<string,string>{{"meleeWpnClubT0WoodenClub","Wooden Club"},{"meleeToolRepairT0StoneAxe","Stone Axe"},{"campfire","Campfire"},{"forge","Forge"},{"workbench","Workbench"},{"cementMixer","Cement Mixer"},{"chemistryStation","Chemistry Station"},{"vehicleBicyclePlaceable","Bicycle"},{"vehicleMinibikePlaceable","Minibike"},{"vehicleMotorcyclePlaceable","Motorcycle"},{"vehicleTruck4x4Placeable","4x4 Truck"},{"vehicleGyrocopterPlaceable","Gyrocopter"}};
    static readonly Dictionary<string,string> quests=new Dictionary<string,string>{{"tier1_clear","Quest: Trader: Tier 1: Clear"},{"tier1_fetch","Quest: Trader: Tier 1: Fetch"},{"tier1_buried_supplies","Quest: Trader: Tier 1: Buried Supplies"},{"tier2_clear","Quest: Trader: Tier 2: Clear"},{"tier2_fetch","Quest: Trader: Tier 2: Fetch"},{"tier2_buried_supplies","Quest: Trader: Tier 2: Buried Supplies"},{"tier2_clear_infested","Quest: Trader: Tier 2: Infested Clear"},{"tier2_fetch_clear","Quest: Trader: Tier 2: Fetch and Clear"},{"tier2_restore_power","Quest: Trader: Tier 2: Restore Power"},{"tier3_clear","Quest: Trader: Tier 3: Clear"},{"tier3_fetch","Quest: Trader: Tier 3: Fetch"},{"tier3_buried_supplies","Quest: Trader: Tier 3: Buried Supplies"},{"tier3_clear_infested","Quest: Trader: Tier 3: Infested Clear"},{"tier3_fetch_clear","Quest: Trader: Tier 3: Fetch and Clear"},{"tier3_restore_power","Quest: Trader: Tier 3: Restore Power"},{"tier4_clear","Quest: Trader: Tier 4: Clear"},{"tier4_clear_infested","Quest: Trader: Tier 4: Infested Clear"},{"tier4_fetch_clear","Quest: Trader: Tier 4: Fetch and Clear"},{"tier4_restore_power","Quest: Trader: Tier 4: Restore Power"},{"tier5_clear","Quest: Trader: Tier 5: Clear"},{"tier5_clear_infested","Quest: Trader: Tier 5: Infested Clear"},{"tier5_fetch_clear","Quest: Trader: Tier 5: Fetch and Clear"},{"tier6_clear_infested","Quest: Trader: Tier 6: Infested Clear"}};
    void Start() {
        active=this;
        InitRewardAudio();
        InitOfflineJournal();
#if !APSURVIVAL_QA
        LoadConnectionProfile();
#endif
        var q=QuestEventManager.Current;
        if(q!=null) {
            q.QuestComplete+=Quest; q.CraftItem+=Craft; q.BiomeEnter+=Biome; q.BloodMoonSurvive+=Horde;q.EntityKill+=CombatKill;hooked=true;
        }
        try {
            var method=AccessTools.Method(typeof(TEFeatureStorage),"OnLockResponseLocal",new[]{typeof(bool),typeof(PooledBinaryReader),typeof(ushort)});
            if(method!=null) {
                harmony=new Harmony("apsurvival.reboot");
                harmony.Patch(method,postfix:new HarmonyMethod(typeof(SurvivalClient),nameof(Loot)));
                Log.Out("[AP Survival] Storage lock-response hook installed");
                InstallExtendedHooks();
            } else status="Loot hook unavailable in this game version";
        } catch(Exception e){Log.Error("[AP Survival] Loot hook: "+e);}
    }
    void OnDestroy() {
        var q=QuestEventManager.Current;
        if(hooked&&q!=null){q.QuestComplete-=Quest;q.CraftItem-=Craft;q.BiomeEnter-=Biome;q.BloodMoonSurvive-=Horde;q.EntityKill-=CombatKill;}
        if(harmony!=null)harmony.UnpatchSelf();
        Disconnect();DisposeRewardAudio();active=null;
    }
    void Disconnect(){
        ResetDeathLink();reconnectArmed=false;socketLost=false;boundIdentity=null;sendTask=null;sendingGoal=false;
        var old=session;session=null;
        if(old!=null)try{old.Socket.DisconnectAsync();}catch{}
        inbox=null;available.Clear();checkedIds.Clear();received=0;goalSent=false;
        recentNotices.Clear();banner="";while(networkNotices.TryDequeue(out _)){}
        status="Disconnected";
    }
    void Connect() { ConnectCore(false); }
    void ConnectCore(bool retry) {
        if(!retry)Disconnect();
        else {var old=session;session=null;if(old!=null)try{old.Socket.DisconnectAsync();}catch{};}
        ResetDeathLink();var previousInbox=inbox;
        socketLost=false;sendTask=null;sendingGoal=false;
        ArchipelagoSession candidate=null;
        try {
            int p;if(!int.TryParse(port,out p)||p<1||p>65535)throw new Exception("Invalid port");
            candidate=ArchipelagoSessionFactory.CreateSession(ParseServerUri(host,p));
            var result=candidate.TryConnectAndLogin("7 Days to Die",slot.Trim(),ItemsHandlingFlags.AllItems,version:new Version(0,6,8),requestSlotData:true,password:password);
            var ok=result as LoginSuccessful;
            if(ok==null)throw new Exception("Login rejected; check server, slot and password");
            var d=ok.SlotData;
            int protocol=d.ContainsKey("protocol")?Convert.ToInt32(d["protocol"]):0; if(protocol!=1&&protocol!=2&&protocol!=3&&protocol!=4)throw new Exception("Wrong APWorld version");
            count=Convert.ToInt32(d["cache_count"]);goal=Convert.ToInt32(d["goal"]);
            if(!new[]{60,120,240,500,1000,2000}.Contains(count)||goal<0||goal>3)throw new Exception("Invalid slot data");
            var legacyGoal=new[]{"Milestone: Level 10","Milestone: Level 20","Milestone: Survive First Horde Night","Milestone: Level 40"}[goal];
            goalGroups=protocol==1?new[]{new[]{Catalog.Checks[legacyGoal]}}:Newtonsoft.Json.Linq.JToken.FromObject(d["goal_groups"]).ToObject<long[][]>();
            goalAny=protocol>=2&&Convert.ToBoolean(d["goal_any"]);
            if(goalGroups==null||goalGroups.Length==0||goalGroups.Any(g=>g==null||g.Length==0||g.Any(id=>!Catalog.Checks.ContainsValue(id)||!candidate.Locations.AllLocations.Contains(id))))throw new Exception("Invalid goal groups");
            string seed=candidate.RoomState.Seed;
            if(string.IsNullOrEmpty(seed))throw new Exception("Missing server seed");
            string save=GamePrefs.GetString(EnumGamePrefs.GameWorld)+"|"+GamePrefs.GetString(EnumGamePrefs.GameName);
            string identity=seed+"|"+ok.Team+"|"+ok.Slot;
            if(retry&&boundIdentity!=null&&boundIdentity!=identity)throw new Exception("Le serveur a change de partie : reconnexion automatique bloquee");
            if(!candidate.Locations.AllLocations.Contains(Catalog.CacheBase+count))throw new Exception("Location catalog mismatch");
            BindSaveIdentity(identity);
            var newInbox=new DurableInbox(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"APSurvival","state"),identity,save);
            available.Clear();checkedIds.Clear();
            foreach(long id in candidate.Locations.AllLocations)available.Add(id);
            foreach(long id in candidate.Locations.AllLocationsChecked)checkedIds.Add(id);
            if(!available.Contains(Catalog.CacheBase+count))throw new Exception("Location catalog mismatch");
            if(offlineJournal!=null)newInbox.ImportDiscoveries(offlineJournal,Catalog.CacheBase,count,available,checkedIds);
            var connected=candidate;
            candidate.Socket.SocketClosed+=reason=>{if(ReferenceEquals(session,connected))socketLost=true;};
            candidate.Socket.ErrorReceived+=(error,message)=>{
                if(ReferenceEquals(session,connected)&&(!connected.Socket.Connected||
                    error is System.Net.WebSockets.WebSocketException||error is IOException||error is ObjectDisposedException))socketLost=true;
            };
            candidate.Socket.PacketReceived+=packet=>{
                var update=packet as RoomUpdatePacket;
                if(update?.CheckedLocations!=null)
                    foreach(long id in update.CheckedLocations)acknowledgements.Enqueue(new KeyValuePair<ArchipelagoSession,long>(connected,id));
            };
            candidate.MessageLog.OnMessageReceived+=message=>{
                if(!ReferenceEquals(session,connected))return;
                var sent=message as ItemSendLogMessage;
                if(sent==null || sent.GetType()!=typeof(ItemSendLogMessage))return;
                if(sent.IsSenderTheActivePlayer && !sent.IsReceiverTheActivePlayer)
                    networkNotices.Enqueue("ENVOYE A "+sent.Receiver.Name+" : "+sent.Item.ItemName);
            };
            inbox=newInbox;boundIdentity=identity;session=candidate;candidate=null;status="Connected";received=0;goalSent=false;next=0;reconnectArmed=true;retryAt=0;
            ConfigureDeathLink(protocol>=3&&d.ContainsKey("death_link")&&Convert.ToBoolean(d["death_link"]));
#if !APSURVIVAL_QA
            SaveConnectionProfile(true);
#endif
        }catch(Exception e){if(candidate!=null)try{candidate.Socket.DisconnectAsync();}catch{};inbox=retry?previousInbox:null;status=e.Message;retryAt=Time.realtimeSinceStartup+30f;Log.Error("[AP Survival] Connection failed: "+e.GetType().Name);}
    }
    void Check(string name){
        long id;if(!Catalog.Checks.TryGetValue(name,out id))return;
        try{
            if(inbox!=null&&available.Contains(id)&&!checkedIds.Contains(id))inbox.RecordCheck(id,name);
            else if(inbox==null&&offlineJournal!=null)offlineJournal.RecordCheck(id,name);
        }catch(Exception e){status=e.Message;}
    }
    void Quest(FastTags<TagGroup.Global> tags,QuestClass quest){string n;if(quest!=null&&quests.TryGetValue(quest.ID.ToLowerInvariant(),out n))Check(n);}
    void Craft(ItemStack stack){string n;if(stack!=null&&stack.itemValue!=null&&stack.itemValue.ItemClass!=null&&crafts.TryGetValue(stack.itemValue.ItemClass.GetItemName(),out n))Check("Craft: "+n);}
    void Biome(BiomeDefinition b){string n;if(b!=null&&biomes.TryGetValue(b.m_sBiomeName,out n))Check("Biome: "+n);}
    void Horde(){RecordHordeSurvival();}
    static void Loot(TEFeatureStorage __instance,bool __0,bool __result) {
        var a=active;if(!__0||!__result||a==null||(a.inbox==null&&a.offlineJournal==null)||__instance==null)return;
        try {
            if(__instance.ItemGrid==null||__instance.ItemGrid.PlayerOwned||__instance.Parent.PlayerPlaced||string.IsNullOrEmpty(__instance.lootListName))return;
            var world=GameManager.Instance?.World;if(world==null||world.IsEditor()||world.GetPrimaryPlayer()==null)return;
            var p=__instance.ToWorldPos();
            string key=p.x+","+p.y+","+p.z;
            long id=a.inbox!=null?a.inbox.ClaimCache(key,Catalog.CacheBase,a.count,a.checkedIds):
                a.offlineJournal.ClaimCache(key,Catalog.CacheBase,2000,new long[0]);
            if(id!=0)Log.Out("[AP Survival] Cache discovered "+(id-Catalog.CacheBase));
        }catch(Exception e){a.status=e.Message;}
    }
    void Update(){
#if APSURVIVAL_QA
        QATick();
#endif
        if(Input.GetKeyDown(KeyCode.F8))open=!open;
        while(networkNotices.TryDequeue(out string notice)){
            banner=notice;bannerUntil=Time.realtimeSinceStartup+7f;
            recentNotices.Insert(0,notice);
            if(recentNotices.Count>8)recentNotices.RemoveAt(8);
            Log.Out("[AP Survival] "+notice);
            QueueRewardAudio(notice);
        }
        TickRewardAudio(); TickDeathLink();
        if(Time.realtimeSinceStartup>=nextOfflineScan){
            nextOfflineScan=Time.realtimeSinceStartup+2f;
            var localPlayer=GameManager.Instance?.World?.GetPrimaryPlayer();
            if(localPlayer!=null){foreach(int level in new[]{5,10,20,40})if(localPlayer.Progression.Level>=level)Check("Milestone: Level "+level);CheckCombatMilestones(localPlayer);}
        }
        if(session!=null&&!session.Socket.Connected)socketLost=true;
        if(sendTask!=null){
            if(sendTask.IsCompleted){
                if(sendTask.IsFaulted||sendTask.IsCanceled){var ignored=sendTask.Exception;socketLost=true;}
                else if(sendingGoal)goalSent=true;
                sendTask=null;
            }else if(Time.realtimeSinceStartup>=sendDeadline){socketLost=true;sendTask=null;}
        }
        if(socketLost){
            socketLost=false;var lost=session;session=null;sendTask=null;sendingGoal=false;
            if(lost!=null)try{lost.Socket.DisconnectAsync();}catch{}
            retryAt=Time.realtimeSinceStartup+5f;status="Connexion perdue : reconnexion automatique";
            Log.Out("[AP Survival] Transport lost; reconnect armed");
        }
        while(acknowledgements.TryDequeue(out var ack))
            if(ReferenceEquals(session,ack.Key)&&available.Contains(ack.Value))checkedIds.Add(ack.Value);
        if(session==null&&reconnectArmed&&Time.realtimeSinceStartup>=retryAt){ConnectCore(true);}
        if(session==null||inbox==null||Time.realtimeSinceStartup<next)return;
        next=Time.realtimeSinceStartup+2f;
        try {
            var all=session.Items.AllItemsReceived.ToArray();
            if(all.Length<received)throw new Exception("Received history shortened; reconnect");
            // Position in the complete ordered server history, not helper.Index.
            for(int i=received;i<all.Length;i++){
                if(!Catalog.Items.ContainsKey(all[i].ItemId))throw new Exception("Unknown item ID "+all[i].ItemId);
                bool fresh=inbox.Remember(i,all[i].ItemId);received=i+1;
                if(fresh){
                    string sender="Archipelago",itemName=Catalog.Items[all[i].ItemId];
                    try{sender=all[i].Player.Name??"Archipelago";itemName=all[i].ItemName??itemName;}catch{}
                    if(sender!=slot.Trim())networkNotices.Enqueue("RECU DE "+sender+" : "+itemName);
                }
            }
            
            
            TickTraps(); var pending=inbox.Checks().Where(id=>available.Contains(id)&&!checkedIds.Contains(id)).Take(128).ToArray();
            if(sendTask==null&&pending.Length>0)SendPacket(new LocationChecksPacket{Locations=pending});
            bool objectivesMet=goalGroups!=null&&(goalAny?goalGroups.Any(g=>g.All(checkedIds.Contains)):goalGroups.All(g=>g.All(checkedIds.Contains)));
            if(sendTask==null&&!goalSent&&inbox.HasItem(Catalog.Permit)&&objectivesMet){
                SendPacket(new StatusUpdatePacket{Status=ArchipelagoClientState.ClientGoal},true);
            }
        }catch(Exception e){status=e.Message;}
    }
    void Claim(int index){
        try {
            var player=GameManager.Instance?.World?.GetPrimaryPlayer();if(player==null)return;
            long id=inbox.Item(index);
            if(id==Catalog.Permit){inbox.Begin(index);inbox.Finish(index);return;} if(id==7100030)return;
            var value=ItemClass.GetItem(RewardNativeName(index,id),false);
            if(value==null||value.type<=0||value.ItemClass==null){status="Unknown game item; kept in inbox";return;}
            var inventory=LocalPlayerUI.GetUIForPlayer(player)?.xui?.PlayerInventory;
            if(inventory==null||player.IsDead())return;
            if(inventory.CountAvailableSpaceForItem(value)<1){status="Inventaire plein : recompense conservee";return;}
            inbox.Begin(index);
            // Never automatically replay an ambiguous inventory mutation.
            var stack=new ItemStack(value,1); int before=inventory.GetItemCount(value);
            bool added=inventory.AddItem(stack); int after=inventory.GetItemCount(value);
            if(added && stack.count==0 && after==before+1)inbox.Finish(index);
            else if(!added && stack.count==1 && after==before){inbox.ReturnUnapplied(index);status="Inventaire plein ou objet refuse : recompense conservee";}
            else {status="Delivery uncertain; item quarantined for review";}
        }catch(Exception e){status=e.Message;}
    }
    Vector2 scroll;
    void OnGUI(){
        if(Time.realtimeSinceStartup<bannerUntil && !string.IsNullOrEmpty(banner)){
            var style=new GUIStyle(GUI.skin.box){fontSize=22,wordWrap=true,alignment=TextAnchor.MiddleCenter};
            GUI.Box(new Rect(Screen.width/2f-330,75,660,85),banner,style);
        }
        if(!open)return;
        GUILayout.BeginArea(new Rect(30,40,470,Math.Min(650,Screen.height-60)),GUI.skin.box);
        GUILayout.Label("ARCHIPELAGO SURVIVAL | F8");
        GUILayout.Label(status);
        bool audioBefore=rewardAudioEnabled;
        rewardAudioEnabled=GUILayout.Toggle(rewardAudioEnabled,"Annonces vocales Archipelago");
        if(audioBefore!=rewardAudioEnabled&&boundIdentity!=null)SaveConnectionProfile(reconnectArmed);
        if(session==null){
            GUILayout.Label("Host");host=GUILayout.TextField(host);
            GUILayout.Label("Port");port=GUILayout.TextField(port);
            GUILayout.Label("Slot");slot=GUILayout.TextField(slot);
            GUILayout.Label("Password");password=GUILayout.PasswordField(password,'*');
            if(GUILayout.Button("Connect"))Connect();
            if(reconnectArmed&&GUILayout.Button("Annuler la reconnexion")){SaveConnectionProfile(false);Disconnect();}
        }else{
            GUILayout.Label("Checks: "+checkedIds.Count+"/"+available.Count+" | Received: "+received);
        int drops=available.Count(IsAirdropId);if(drops>0)GUILayout.Label("Airdrops: "+checkedIds.Count(IsAirdropId)+"/"+drops);
            if(goalGroups!=null)GUILayout.Label("Objectives: "+goalGroups.Count(g=>g.All(checkedIds.Contains))+"/"+goalGroups.Length+" ("+(goalAny?"ANY":"ALL")+")");
            if(GUILayout.Button("Disconnect")){SaveConnectionProfile(false);Disconnect();}
            if(inbox!=null){
                GUILayout.Label("Derniers echanges Multiworld");
                foreach(string notice in recentNotices.Take(3))GUILayout.Label(notice);
                GUILayout.Label("Recompenses disponibles : "+inbox.Pending().Count()+" | A verifier : "+inbox.UncertainCount);
                scroll=GUILayout.BeginScrollView(scroll);
                foreach(int i in inbox.Pending().Take(50).ToArray()){
                    long id=inbox.Item(i);string name;if(!Catalog.Items.TryGetValue(id,out name)||id==7100030)continue;
                    if(GUILayout.Button("#"+i+" "+name))Claim(i);
                }
                GUILayout.EndScrollView();
            }
        }
        if(GUILayout.Button("Hide (F8)"))open=false;
        GUILayout.EndArea();
    }
}
