using System;
using System.IO;
using UnityEngine;
public sealed partial class SurvivalClient {
    DurableInbox offlineJournal;
    float nextOfflineScan;
    string SaveKey(){return GamePrefs.GetString(EnumGamePrefs.GameWorld)+"|"+GamePrefs.GetString(EnumGamePrefs.GameName);}
    void InitOfflineJournal(){
#if !APSURVIVAL_QA
        try{
            var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"APSurvival","offline");
            var save=SaveKey();
            offlineJournal=new DurableInbox(root,save,save);
        }catch(Exception e){Log.Error("[AP Survival] Offline journal: "+e.Message);status=e.Message;}
#endif
    }
    void BindSaveIdentity(string identity){
#if !APSURVIVAL_QA
        string file=Path.ChangeExtension(ConnectionProfilePath(),".binding");
        if(!File.Exists(file)){
            // Migrate the identity of an existing 0.2.0 profile if it was previously connected.
            var profile=ConnectionProfilePath();
            if(File.Exists(profile)){
                var old=Newtonsoft.Json.JsonConvert.DeserializeObject<ConnectionProfile>(File.ReadAllText(profile));
                if(old!=null&&!string.IsNullOrEmpty(old.Identity)&&old.Identity!=identity)
                    throw new InvalidOperationException("Cette sauvegarde appartient a une autre seed. Creez une nouvelle partie.");
            }
            DurableInbox.AtomicCreate(file,identity);
        }
        if(File.ReadAllText(file)!=identity)throw new InvalidOperationException("Cette sauvegarde appartient a une autre seed. Creez une nouvelle partie.");
#endif
    }
}
