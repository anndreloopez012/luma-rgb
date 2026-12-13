using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

partial class Motor
{
    // The first six SDK versions addressed controllers by array index. Since
    // protocol 6 the IDs returned beside the count are stable for a connection.
    // https://codeberg.org/OpenRGB/OpenRGB/src/tag/release_1.1/Documentation/OpenRGBSDK.md
    internal sealed class Changed66 : IOException
    {
        internal Changed66() : base("OpenRGB cambió la lista de dispositivos. Actualizando las luces…") { }
    }
    int version66;
    int[] addresses66;
    internal bool Pending66 { get { return !offline && c.Available > 0; } }
    internal bool Legacy66 { get { return version66 < 6; } }

    // SDK 6 replies are interleaved with ACKs, scan progress and asynchronous
    // LED updates. A count request itself produces an ACK. Never send another
    // request just to drain notifications or normal frames cause a feedback loop.
    // https://codeberg.org/OpenRGB/OpenRGB/src/tag/release_1.1/NetworkProtocol.h
    internal void Drain66()
    {
        if(Pending66)Receive66(0,-1);
    }
    BinaryReader Receive66(int id,int op)
    {
        int budget=8*1024*1024;
        for(int packets=0;op>=0||Pending66;packets++){
            if(packets>=1024||r.ReadInt32()!=0x4247524f)
                throw new IOException("OpenRGB no envió una respuesta válida.");
            int dev=r.ReadInt32(),code=r.ReadInt32(),n=r.ReadInt32();
            if(n<0||n>4000000||n>budget)
                throw new IOException("Longitud de mensaje de OpenRGB no válida.");
            budget-=n;
            // Discard this connection rather than send to superseded IDs.
            if(code==100||code==103)throw new Changed66();
            if(code==10){
                if(n!=8)throw new IOException("Confirmación de OpenRGB incompleta.");
                int request=r.ReadInt32(),status=r.ReadInt32();
                if(status==4)throw new Changed66(); // unknown device ID
                if(status!=0)throw new IOException("OpenRGB rechazó la operación "+request+" (estado "+status+").");
                continue;
            }
            byte[] body=r.ReadBytes(n);
            if(body.Length!=n)throw new EndOfStreamException();
            if(op>=0&&code==op&&dev==id)
                return new BinaryReader(new MemoryStream(body));
            // Reason zero is a color echo. Mode, visibility or layout changes
            // can invalidate the map even if the device ID stays the same.
            if(code==1150&&(n<8||BitConverter.ToInt32(body,4)!=0))throw new Changed66();
        }
        return null;
    }
    internal void OpenStable66(bool ram=false,int port=16842)
    {
        Open(ram,port,true);
        // A USB device can appear or disappear while we read descriptions.
        // Check every ID before publishing the inventory or the first frame.
        Count();
    }
    internal bool NeedsReopen66()
    {
        // Index-based servers cannot distinguish swaps with equal counts.
        if(offline||Legacy66)return true;
        Count(); // Throws Changed66 if any address changed.
        return false;
    }

    internal static string Capability66(Accessory d)
    {
        if(d==null||d.Count<=0||d.Count>512)return "config";
        if(d.Zoned60)return "zone";
        if(d.Direct)return "direct";
        return d.Manual?"manual":"config";
    }
    internal static string Label66(Accessory d)
    {
        if(Indicator66(d))return "Indicador de estado";
        switch(Capability66(d)){
            case "zone":return "Zonas de Luma";
            case "direct":return "RGB en vivo";
            case "manual":return "Mapa manual";
            default:return "Solo configuración";
        }
    }

    internal static bool Indicator66(Accessory d)
    {
        // A receiver and its mouse can each expose this same status LED.
        return d!=null&&d.Type60==Mouse60&&d.Count<=1&&
            System.Text.RegularExpressions.Regex.IsMatch(d.Name??"", @"\bG604\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    void Negotiate66()
    {
        using(var answer=Packet(0,40,BitConverter.GetBytes(6),true)){
            int supported=answer.ReadInt32();
            if(supported<0||answer.BaseStream.Position!=answer.BaseStream.Length)
                throw new IOException("Versión del protocolo de OpenRGB no válida.");
            version66=Math.Min(6,supported);
        }
    }
    int ReadAddresses66(BinaryReader b)
    {
        int n=b.ReadInt32();
        if(n>80||n<0||b.BaseStream.Length!=4+(version66>=6?n*4:0))
            throw new IOException("Tabla de dispositivos de OpenRGB no válida.");
        var next=new int[n];
        for(int i=0;i<n;i++)next[i]=version66<6?i:b.ReadInt32();
        if(next.Any(x=>x<0)||next.Distinct().Count()!=n)
            throw new IOException("La tabla de OpenRGB tiene identificadores inválidos o repetidos.");
        if(addresses66!=null&&!addresses66.SequenceEqual(next))throw new Changed66();
        addresses66=next;
        return n;
    }
    static void Skip66(BinaryReader b,int size)
    {
        if(size<0||size>b.BaseStream.Length-b.BaseStream.Position)throw new EndOfStreamException();
        b.BaseStream.Position+=size;
    }
    void Mode66(BinaryReader b,out string name,out int flags,out int colors)
    {
        name=Str(b);
        if(version66<6)Skip66(b,4);
        flags=b.ReadInt32();
        Skip66(b,version66>=3?36:24);
        colors=b.ReadInt32();
        Skip66(b,4*b.ReadUInt16());
    }
    void Zone66(BinaryReader b)
    {
        Skip66(b,b.ReadUInt16());Skip66(b,16);Skip66(b,b.ReadUInt16());
        if(version66<4)return;
        int segments=b.ReadUInt16();
        for(int j=0;j<segments;j++){
            Skip66(b,b.ReadUInt16());Skip66(b,12);
            if(version66>=6){Skip66(b,b.ReadUInt16());Skip66(b,4);}
        }
        if(version66>=5)Skip66(b,4);
        if(version66<6)return;
        Skip66(b,4);
        int modes=b.ReadUInt16();
        string name;int flags,colors;
        for(int i=0;i<modes;i++)Mode66(b,out name,out flags,out colors);
        Skip66(b,b.ReadUInt16());
    }

    // A salted-by-model digest stays local. Never publish raw serials/paths.
    internal static string AccessoryKey66(int port,string name,int type,int leds,string serial,string location)
    {
        string model=port+"-"+name+"-"+leds+"-";
        string sn=(serial??"").Trim().ToUpperInvariant();
        if(sn=="N/A"||sn=="NONE"||sn=="UNKNOWN"||sn.All(ch=>ch=='0'||ch=='-'))sn="";
        string address=(location??"").Trim().ToUpperInvariant();
        if(sn==""&&address=="")return model+"0";
        string identity=sn!=""?"serial:"+sn:"location:"+address;
        using(var sha=SHA256.Create()){
            byte[] data=sha.ComputeHash(Encoding.UTF8.GetBytes(type+"|"+model+identity));
            return model+BitConverter.ToString(data,0,12).Replace("-","");
        }
    }
    internal void Disambiguate66()
    {
        foreach(var d in Devices.Where(Indicator66))d.Direct=d.Manual=false;
        foreach(var clash in Devices.GroupBy(d=>d.Key).Where(g=>g.Count()>1)){
            // A controller may report the same placeholder serial for several
            // channels. A distinct SDK location is then required for routing.
            foreach(var d in clash)d.Key=AccessoryKey66(d.Port,d.Name,d.Type60,d.Count,null,d.Location60);
        }
        foreach(var clash in Devices.GroupBy(d=>d.Key).Where(g=>g.Count()>1)){
            foreach(var d in clash){
                d.Direct=d.Manual=false;
                d.Key+="-ambiguous-"+d.Id;
            }
        }
    }
}

partial class Luz
{
    // The old schema did not store serial numbers or HID locations. Only
    // migrate known, uniquely matching model/type/LED layouts. Never use a
    // previous SDK position to select between two identical accessories.
    internal static string LegacyKeyboard66(IEnumerable<Motor.Accessory> devices)
    {
        const string name="Logitech G915TKL Wireless RGB Mechanical Gaming Keyboard";
        var candidates=devices.Where(x=>x.Port==16842&&x.Name==name&&x.Count==95).ToArray();
        return candidates.Length==1&&candidates[0].Type60==Motor.Keyboard60&&candidates[0].Direct?
            candidates[0].Key:null;
    }
    void MigrateKeyboard66(Motor primary)
    {
        const string old="16842-Logitech G915TKL Wireless RGB Mechanical Gaming Keyboard-95-0";
        if(!linked.Contains(old))return;
        string key=LegacyKeyboard66(primary.Devices);
        if(key==null||key==old)return;
        var changes=new Dictionary<string,int>(accents51);
        foreach(var item in accents51){
            if(item.Key!=old&&!item.Key.StartsWith(old+"#",StringComparison.Ordinal))continue;
            string target=key+item.Key.Substring(old.Length);
            if(!changes.ContainsKey(target))changes[target]=item.Value;
        }
        accents51=changes;
        linked=linked.Select(value=>value==old?key:value).Distinct().ToArray();
    }
    internal string RgbSignature66()
    {
        return string.Join("|",found.Select(d=>d.Key+":"+Motor.Capability66(d)+":"+d.Mode62+":"+linked.Contains(d.Key)))
            +"/"+string.Join(",",counts)+"/"+string.Join(",",memoryCounts60)+"/"+sdkStatus;
    }

    // The window thread only signals the worker. All OpenRGB work stays off
    // the UI thread. Re-open the SDK connection, never restart the hardware bus.
    internal void RefreshRgb66()
    {
        rescan=true;
        wake.Set();
    }
    // A virtual pad also announces itself as HID when a game starts. Keep
    // established RGB sessions and frame caches if the SDK table is unchanged.
    int probe66;
    void ProbeRgb66()
    {
        System.Threading.Interlocked.Exchange(ref probe66,1);
        wake.Set();
    }
    void DropExtra66()
    {
        if(extra!=null)extra.Dispose();
        extra=null;nextScan=0;
    }
    Motor ConnectAtStartup66(bool starting)
    {
        if(!starting)return Connect();
        var clock=System.Diagnostics.Stopwatch.StartNew();
        int delay=180;
        // Wait only while the bundled server is actually starting. The first
        // successful read becomes the live connection; no extra scan occurs.
        while(!stop){
            var candidate=Connect();
            if(!candidate.offline||clock.ElapsedMilliseconds>=8000)return candidate;
            candidate.Dispose();
            wake.WaitOne(delay);
            delay=Math.Min(1000,delay*2);
        }
        return new Motor{offline=true};
    }
    bool Reconnect66(Motor primary)
    {
        bool probe=System.Threading.Interlocked.Exchange(ref probe66,0)!=0;
        if(rescan){
            rescan=false;
            DropExtra66();
            if(SeparateRam51){
                if(ram!=null)ram.Dispose();
                ram=null;retryRam=0;
            }
            return true;
        }
        if(probe){
            nextScan=0; // revalidate the optional external endpoint too
            if(primary.NeedsReopen66())return true;
        }
        primary.Drain66();
        return false;
    }
}
