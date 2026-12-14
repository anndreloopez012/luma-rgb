using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

// The receiving device, not a browser, chooses the single destination MAC.
// A phone can neither configure its receiver nor request an arbitrary URL from the PC.
internal sealed partial class HubServer
{
    internal static bool Receiver121(string address,string endpoint,out string prefix)
    {
        prefix=null;
        if(String.IsNullOrEmpty(endpoint)||endpoint.Length>212)return false;
        var m=Regex.Match(endpoint,@"\Ahttps://(?<ip>(?:[0-9]{1,3}\.){3}[0-9]{1,3})(?<path>:8790/luma/wake/|:8123/api/webhook/|/api/webhook/)(?<key>[A-Za-z0-9_-]{32,128})\z",RegexOptions.CultureInvariant);
        if(!m.Success||(m.Groups["path"].Value.StartsWith(":8790/")&&m.Groups["key"].Length!=43))return false;
        IPAddress host,other;
        if(!IPAddress.TryParse(address,out host)||!Local(host)||!IPAddress.TryParse(m.Groups["ip"].Value,out other)||
           !Local(other)||host.Equals(other)||other.ToString()!=m.Groups["ip"].Value||
           !host.GetAddressBytes().Take(3).SequenceEqual(other.GetAddressBytes().Take(3)))return false;
        var last=other.GetAddressBytes()[3];
        if(last==0||last==255)return false;
        prefix=endpoint.Substring(0,m.Groups["key"].Index);
        return true;
    }

    byte[] Entropy121(Phone p){return Encoding.UTF8.GetBytes("Luma.Wake.v1|"+Origin+"|"+p.Id);}
    string ReceiverValue121(Phone p)
    {
        if(p==null||(p.Access&32)==0||p.End<=DateTime.UtcNow.Ticks||String.IsNullOrEmpty(p.Receiver121))return null;
        try {
            byte[] data=ProtectedData.Unprotect(Convert.FromBase64String(p.Receiver121),Entropy121(p),DataProtectionScope.CurrentUser);
            try{
                string value=Encoding.ASCII.GetString(data),prefix;
                return Receiver121(WakeAddress,value,out prefix)?value:null;
            }finally{Array.Clear(data,0,data.Length);}
        }catch(CryptographicException){return null;}
         catch(FormatException){return null;}
    }

    internal object WakeGrant121(string id)
    {
        lock(gate){
            if(closed)return null;
            var p=devices.Find(a=>a.Id==id);
            var target=ReceiverValue121(p);
            if(target==null)return null;
            return new { endpoint=target, until=(p.End-621355968000000000L)/10000L };
        }
    }

    string allowed121="";
    void RebuildPolicy121()
    {
        lock(gate){
            var paths=devices.Select(ReceiverValue121).Where(a=>a!=null)
                .Select(a=>a.Substring(0,a.LastIndexOf('/')+1)).Distinct().ToArray();
            allowed121=paths.Length==0?"":" "+String.Join(" ",paths);
        }
    }
    internal string WakePolicy121 { get {lock(gate){return allowed121;}} }

    internal bool SetReceiver121(string id,int access,string url)
    {
        lock(gate){
            var p=devices.Find(a=>a.Id==id);
            if(closed||p==null||p.End<=DateTime.UtcNow.Ticks)return false;
            string old=p.Receiver121,stored=old,prefix;
            int previous=p.Access;
            if((access&32)==0||url=="")stored=null;
            else if(url!=null){
                if(!Receiver121(WakeAddress,url,out prefix))return false;
                var bytes=Encoding.ASCII.GetBytes(url);
                try{stored=Convert.ToBase64String(ProtectedData.Protect(bytes,Entropy121(p),DataProtectionScope.CurrentUser));}
                finally{Array.Clear(bytes,0,bytes.Length);}
            }
            p.Access=access&255;p.Receiver121=stored;
            try{Save();return true;} catch{p.Access=previous;p.Receiver121=old;RebuildPolicy121();throw;}
        }
    }
}
