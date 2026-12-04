using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using Newtonsoft.Json;
using UnityEngine;
public sealed partial class SurvivalClient {
    bool reconnectArmed;
    volatile bool socketLost;
    float retryAt;
    string boundIdentity;
    sealed class ConnectionProfile {
        public string Host="",Port="",Slot="",Identity="";
        public bool AutoConnect=false;
        public bool Audio=true;
    }
    string ConnectionProfilePath(){
        var save=GamePrefs.GetString(EnumGamePrefs.GameWorld)+"|"+GamePrefs.GetString(EnumGamePrefs.GameName);
        string key;
        using(var sha=SHA256.Create())key=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(save))).Replace("-","");
        var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"APSurvival","profiles");
        Directory.CreateDirectory(dir);return Path.Combine(dir,key+".json");
    }
    void SaveConnectionProfile(bool auto){
#if !APSURVIVAL_QA
        try{
            var path=ConnectionProfilePath();
            var data=new ConnectionProfile{Host=host,Port=port,Slot=slot,Identity=boundIdentity,AutoConnect=auto&&string.IsNullOrEmpty(password),Audio=rewardAudioEnabled};
            var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            File.WriteAllText(tmp,JsonConvert.SerializeObject(data));
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }catch(Exception e){Log.Warning("[AP Survival] Profile: "+e.GetType().Name);}
#endif
    }
    void LoadConnectionProfile(){
        try{
            var path=ConnectionProfilePath();if(!File.Exists(path))return;
            var data=JsonConvert.DeserializeObject<ConnectionProfile>(File.ReadAllText(path));
            if(data==null||string.IsNullOrWhiteSpace(data.Host)||string.IsNullOrWhiteSpace(data.Slot))return;
            host=data.Host;port=data.Port;slot=data.Slot;boundIdentity=data.Identity;
            rewardAudioEnabled=data.Audio;reconnectArmed=data.AutoConnect&&!string.IsNullOrEmpty(boundIdentity);retryAt=Time.realtimeSinceStartup+5f;
        }catch(Exception e){Log.Warning("[AP Survival] Profile: "+e.GetType().Name);}
    }
}
