using System;
using System.IO;
using System.Text;
using UnityEngine;
public sealed partial class SurvivalClient {
    AudioSource rewardVoice;
    AudioClip voiceSent,voiceReceived;
    bool rewardAudioEnabled=true,playSent,playReceived;
    float nextVoice; int voicePlayedReceived;
    AudioClip LoadRewardVoice(string name){
        using(var stream=typeof(SurvivalClient).Assembly.GetManifestResourceStream("APSurvival."+name+".wav")){
            if(stream==null)throw new IOException("Missing embedded voice "+name);
            using(var r=new BinaryReader(stream)){
                if(Encoding.ASCII.GetString(r.ReadBytes(4))!="RIFF")throw new IOException("RIFF");
                r.ReadUInt32();
                if(Encoding.ASCII.GetString(r.ReadBytes(4))!="WAVE")throw new IOException("WAVE");
                int rate=0,channels=0,bits=0,format=0;byte[] data=null;
                while(stream.Position+8<=stream.Length){
                    string tag=Encoding.ASCII.GetString(r.ReadBytes(4));int size=r.ReadInt32();
                    if(size<0||stream.Position+size>stream.Length)throw new IOException("Invalid WAV chunk");
                    long end=stream.Position+size;
                    if(tag=="fmt "&&size>=16){format=r.ReadUInt16();channels=r.ReadUInt16();rate=r.ReadInt32();r.ReadInt32();r.ReadUInt16();bits=r.ReadUInt16();}
                    else if(tag=="data"){data=r.ReadBytes(size);}
                    stream.Position=Math.Min(stream.Length,end+(size&1));
                }
                if(format!=1||channels!=1||bits!=16||rate<8000||rate>48000||data==null||data.Length%2!=0||data.Length>480000)throw new IOException("Unsupported voice format");
                var samples=new float[data.Length/2];
                for(int i=0;i<samples.Length;i++)samples[i]=BitConverter.ToInt16(data,i*2)/32768f;
                var clip=AudioClip.Create(name,samples.Length,1,rate,false);
                if(!clip.SetData(samples,0)){UnityEngine.Object.Destroy(clip);throw new IOException("AudioClip.SetData");}
                return clip;
            }
        }
    }
    void InitRewardAudio(){
        try{
            voiceSent=LoadRewardVoice("reward-sent");voiceReceived=LoadRewardVoice("reward-received");
            rewardVoice=gameObject.AddComponent<AudioSource>();rewardVoice.playOnAwake=false;
            rewardVoice.spatialBlend=0f;rewardVoice.volume=1f;
            Log.Out("[AP Survival] French reward voice ready");
        }catch(Exception e){Log.Warning("[AP Survival] Voice unavailable: "+e.Message);}
    }
    void QueueRewardAudio(string notice){
        if(!rewardAudioEnabled)return;
        if(notice.StartsWith("ENVOYE A ",StringComparison.Ordinal))playSent=true;
        else if(notice.StartsWith("RECU DE ",StringComparison.Ordinal))playReceived=true;
    }
    void TickRewardAudio(){
        if(!rewardAudioEnabled){playSent=playReceived=false;return;}
        if(rewardVoice==null||rewardVoice.isPlaying||Time.realtimeSinceStartup<nextVoice)return;
        AudioClip clip=null;
        if(playSent){playSent=false;clip=voiceSent;}
        else if(playReceived){playReceived=false;clip=voiceReceived;if(clip!=null)voicePlayedReceived++;}
        if(clip!=null){rewardVoice.PlayOneShot(clip);nextVoice=Time.realtimeSinceStartup+2f;}
    }
    void DisposeRewardAudio(){
        if(rewardVoice!=null)rewardVoice.Stop();
        if(voiceSent!=null)UnityEngine.Object.Destroy(voiceSent);
        if(voiceReceived!=null)UnityEngine.Object.Destroy(voiceReceived);
    }
}
