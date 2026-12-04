using System;
using System.IO;
using System.Linq;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;

static class Program {
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);Console.WriteLine("PASS "+msg);}
 static void Main(){
  var path=Path.Combine(Path.GetTempPath(),"APSurvival-tests-"+Guid.NewGuid());
  try{
   var a=new DurableInbox(path,"seed|0|1","save");
   for(int i=0;i<1000;i++)a.Remember(i,7100001);
   Assert(a.Pending().Count()==1000,"1000 distinct server indices");
   a.Begin(0);a.Finish(0);a.Begin(1);
   var b=new DurableInbox(path,"seed|0|1","save");
   for(int i=0;i<1000;i++)b.Remember(i,7100001);
   Assert(b.Pending().Count()==998,"replayed history creates no duplicates");
   Assert(b.UncertainCount==1,"interrupted claim stays quarantined");
   try{b.Remember(0,7100002);throw new Exception("missing check");}catch(InvalidDataException){Console.WriteLine("PASS changed history rejected");}
   var other=new DurableInbox(path,"seed2|0|1","save");
   Assert(!other.Pending().Any(),"separate seed isolated");
   try{new DurableInbox(path,"seed|0|1","other save");throw new Exception("missing check");}catch(InvalidOperationException){Console.WriteLine("PASS different save rejected");}
   Assert(b.ClaimCache("chest A",7120000,60,new long[]{7120001})==7120002,"server checked IDs skipped");
   Assert(b.ClaimCache("chest A",7120000,60,new long[0])==0,"repeat chest no check");
   Assert(b.ClaimCache("chest B",7120000,60,new long[]{7120001})==7120003,"new chest new ID");
   var c=new DurableInbox(path,"seed|0|1","save");
   Assert(c.ClaimCache("chest B",7120000,60,new long[0])==0,"loot persisted after restart");
     var epic=new DurableInbox(path,"epic|0|1","save");
   epic.RecordCheck(7120001,"1,2,3:old-loot");
   Assert(epic.ClaimCache("1,2,3",7120000,2000,new long[0])==0,"legacy coordinate dedup");
   for(int i=2;i<=2000;i++)if(epic.ClaimCache("pos-"+i,7120000,2000,new long[0])!=7120000+i)throw new Exception("epic cache allocation "+i);
   Assert(epic.Checks().Length==2000&&epic.ClaimCache("overflow",7120000,2000,new long[0])==0,"2000 cache IDs unique and bounded");
   var epicReload=new DurableInbox(path,"epic|0|1","save");
   Assert(epicReload.Checks().Length==2000&&epicReload.ClaimCache("pos-2000",7120000,2000,new long[0])==0,"2000 cache checks survive restart");
   var retry=new DurableInbox(path,"full|0|1","save");retry.Remember(0,7100001);retry.Begin(0);retry.ReturnUnapplied(0);
   Assert(retry.Pending().Count()==1&&retry.UncertainCount==0,"known unapplied reward remains pending");
     var offline=new DurableInbox(path,"offline","testsave");
   offline.RecordCheck(7110014,"Milestone: Survive First Horde Night");
   offline.ClaimCache("before-login",7120000,2000,new long[0]);
   offline.ClaimCache("second-offline",7120000,2000,new long[0]);
   var live=new DurableInbox(path,"bound","testsave");
   live.ClaimCache("before-login",7120000,60,new long[]{7120001});
   var allowed=Enumerable.Range(1,60).Select(i=>7120000L+i).Concat(new[]{7110014L}).ToArray();
   live.ImportDiscoveries(offline,7120000,60,allowed,new long[]{7120001});
   Assert(live.Checks().Length==3&&live.Checks().Contains(7110014),"offline one-time event and distinct caches imported");
   live.ImportDiscoveries(offline,7120000,60,allowed,new long[]{7120001});
   Assert(live.Checks().Length==3,"offline replay does not duplicate checks");
   var afterRestart=new DurableInbox(path,"offline","testsave");
   afterRestart.ClaimCache("third-offline",7120000,2000,new long[0]);
   live.ImportDiscoveries(afterRestart,7120000,60,allowed,new long[]{7120001});
   Assert(live.Checks().Length==4,"offline discoveries survive restart and merge once");
  }finally{Directory.Delete(path,true);}
 }
 // Compile-only verification of the MultiClient.Net APIs used by the new client.
 static void ApiProbe(ArchipelagoSession s,LoginSuccessful ok){
   var d=ok.SlotData;int x=Convert.ToInt32(d["protocol"]);string seed=s.RoomState.Seed;var team=ok.Team;var slot=ok.Slot;
   var all=s.Items.AllItemsReceived.ToArray();foreach(var i in all){long id=i.ItemId;}
   foreach(long id in s.Locations.AllLocations){} foreach(long id in s.Locations.AllLocationsChecked){}
   s.Locations.CompleteLocationChecks(new long[]{1});s.SetGoalAchieved();
 }
}
