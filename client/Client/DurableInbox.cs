using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;

internal sealed class DurableInbox {
    readonly string path;
    Dictionary<long,string> checkIndex;
    Dictionary<long,string> IndexChecks(){
        if(checkIndex==null){checkIndex=new Dictionary<long,string>();foreach(var f in Directory.GetFiles(path,"*.check"))checkIndex.Add(long.Parse(Path.GetFileNameWithoutExtension(f),CultureInfo.InvariantCulture),File.ReadAllText(f));}
        return checkIndex;
    }
    internal DurableInbox(string root,string identity,string save) {
        using(var sha=SHA256.Create()) {
            path=Path.Combine(root,BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(identity))).Replace("-",""));
        }
        Directory.CreateDirectory(path);
        string binding=Path.Combine(path,"save.txt");
        if(!File.Exists(binding)) AtomicCreate(binding,save);
        if(File.ReadAllText(binding)!=save) throw new InvalidOperationException("This slot is bound to another local save.");
    }
    internal static void AtomicCreate(string dst,string value) {
        string tmp=dst+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                var bytes=Encoding.UTF8.GetBytes(value);
                f.Write(bytes,0,bytes.Length);f.Flush(true);
            }
            File.Move(tmp,dst);
        } finally {if(File.Exists(tmp))File.Delete(tmp);}
    }
    string Entry(int index,string state) {return Path.Combine(path,index.ToString("D9",CultureInfo.InvariantCulture)+"."+state);}
    internal bool Remember(int index,long item) {
        if(index<0)throw new ArgumentOutOfRangeException("index");
        string value=item.ToString(CultureInfo.InvariantCulture);
        foreach(var state in new[]{"pending","claiming","done"}) {
            string f=Entry(index,state);
            if(!File.Exists(f))continue;
            if(File.ReadAllText(f)!=value)throw new InvalidDataException("Received item history mismatch at "+index);
            return false;
        }
        AtomicCreate(Entry(index,"pending"),value);return true;
    }
    internal IEnumerable<int> Pending() {return Directory.GetFiles(path,"*.pending").Select(f=>int.Parse(Path.GetFileNameWithoutExtension(f),CultureInfo.InvariantCulture)).OrderBy(i=>i);}
    internal int UncertainCount {get{return Directory.GetFiles(path,"*.claiming").Length;}}
    internal long Item(int index) {return long.Parse(File.ReadAllText(Entry(index,"pending")),CultureInfo.InvariantCulture);}
    internal int RewardOrdinal(int index,long id) {
        if(index<0)throw new ArgumentOutOfRangeException("index");
        string expected=id.ToString(CultureInfo.InvariantCulture);int n=0;
        for(int i=0;i<=index;i++)foreach(var state in new[]{"pending","claiming","done"}) {
            var f=Entry(i,state);if(!File.Exists(f))continue;
            if(File.ReadAllText(f)==expected)n++;break;
        }
        return n;
    }
    internal bool HasItem(long id) {
        string expected=id.ToString(CultureInfo.InvariantCulture);
        return new[]{"pending","claiming","done"}.Any(s=>Directory.GetFiles(path,"*."+s).Any(f=>File.ReadAllText(f)==expected));
    }
    internal void Begin(int index) {File.Move(Entry(index,"pending"),Entry(index,"claiming"));}
    internal void Finish(int index) {File.Move(Entry(index,"claiming"),Entry(index,"done"));}
    internal void ReturnUnapplied(int index) {File.Move(Entry(index,"claiming"),Entry(index,"pending"));}
    internal int RecordHordeDay(int day) {
        if(day<1)throw new ArgumentOutOfRangeException("day");
        string file=Path.Combine(path,day.ToString(CultureInfo.InvariantCulture)+".horde");
        if(!File.Exists(file))AtomicCreate(file,"native blood moon survival");
        return Directory.GetFiles(path,"*.horde").Length;
    }
    string Check(long id) {return Path.Combine(path,id.ToString(CultureInfo.InvariantCulture)+".check");}
    internal void RecordCheck(long id,string key) {
        string file=Check(id);
        if(!File.Exists(file))AtomicCreate(file,key);
        else if(File.ReadAllText(file)!=key)throw new InvalidDataException("Check collision");
        if(checkIndex!=null)checkIndex[id]=key;
    }
    internal long[] Checks() {return IndexChecks().Keys.ToArray();}
    internal KeyValuePair<long,string>[] CheckEntries() {return IndexChecks().OrderBy(x=>x.Key).ToArray();}
    internal void ImportDiscoveries(DurableInbox source,long cacheBase,int cacheCount,IEnumerable<long> allowed,IEnumerable<long> serverChecked) {
        var permitted=new HashSet<long>(allowed);
        var acknowledged=new HashSet<long>(serverChecked);
        foreach(var entry in source.CheckEntries()) {
            if(entry.Key>cacheBase&&entry.Key<=cacheBase+2000) {
                ClaimCache(entry.Value,cacheBase,cacheCount,acknowledged);
            } else if(entry.Key>Catalog.AirdropBase&&entry.Key<=Catalog.AirdropBase+Catalog.MaxAirdrops) {
                ClaimCache(entry.Value,Catalog.AirdropBase,permitted.Count(id=>id>Catalog.AirdropBase&&id<=Catalog.AirdropBase+Catalog.MaxAirdrops),acknowledged);
            } else if(permitted.Contains(entry.Key)&&!acknowledged.Contains(entry.Key)) {
                RecordCheck(entry.Key,entry.Value);
            }
        }
    }
    internal long ClaimCache(string key,long start,int count,IEnumerable<long> serverChecked) {
        var existing=IndexChecks();
        var used=new HashSet<long>(serverChecked);
        foreach(var entry in existing)
            if(entry.Key>start && entry.Key<=start+count){var prior=entry.Value;if(prior==key||prior.StartsWith(key+":",StringComparison.Ordinal))return 0;}
        for(int i=1;i<=count;i++) {
            long id=start+i;
            if(existing.ContainsKey(id)||used.Contains(id))continue;
            RecordCheck(id,key);return id;
        }
        return 0;
    }
}
