using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

partial class Luz {
    // Portable files cannot contain a registry list, local paths, pairing records,
    // audio endpoints, calibrations or executable commands. Only import this DTO.
    sealed class Trip125{
        public int version=1;
        public string palette,icons,desktop;
        public Smart115.Book games;
        public AudioProfiles113.Scene[] mixes;
    }
    static Trip125 Pack125(Backup80 src,string palette,string icons){
        var audio=src.audio==null?new AudioProfiles113.Store():AudioProfiles113.Decode119(src.audio);
        var book=src.games==null?new Smart115.Book():new JavaScriptSerializer().Deserialize<Smart115.Book>(src.games);
        var scenes=audio.saved.Select(a=>new AudioProfiles113.Scene{id=a.id,name=a.name,dsp=new Dsp115.Settings{bands=a.dsp.bands,automatic=a.dsp.automatic}}).ToArray();
        book.rules=book.rules.Where(r=>r.key=="all-games"||r.key.StartsWith("pn")).ToArray();
        foreach(var r in book.rules)if(!scenes.Any(a=>a.id==r.audio))r.audio="";
        return new Trip125{desktop=src.desktop,palette=palette,icons=icons,games=book,mixes=scenes};
    }
    static Trip125 Read125(string json){
        if(json==null||json.Length>1800000||json.IndexOf("__type",StringComparison.OrdinalIgnoreCase)>=0)throw new InvalidDataException();
        var p=new JavaScriptSerializer{RecursionLimit=16}.Deserialize<Trip125>(json);
        if(p==null||p.version!=1||ParseLook62(p.palette)==null||!IconOk62(p.icons)||Decode60(p.desktop)==null||
            !Smart115.Valid(p.games)||p.mixes==null||p.mixes.Length>24||
            p.mixes.Any(m=>!AudioProfiles113.Valid(m)||m.main!=""||m.targets.Length!=0||m.rules.Length!=0||m.dsp.trim.Count!=0)||
            p.mixes.Select(m=>m.id).Distinct().Count()!=p.mixes.Length)throw new InvalidDataException();
        foreach(var r in p.games.rules){
            if((r.key!="all-games"&&!r.key.StartsWith("pn"))||r.audio!=""&&!p.mixes.Any(m=>m.id==r.audio))throw new InvalidDataException();
            if(r.light!="")Scene.Decode(r.light);
        }
        return p;
    }
    // Match titles only when unique. Never replace a local device route or local rule.
    static string Merge125(Trip125 p,Backup80 local,ConsoleLibrary80.Catalog catalog){
        var audio=local.audio==null?new AudioProfiles113.Store():AudioProfiles113.Decode119(local.audio);
        var sounds=audio.saved.ToList();
        int added=0,rules=0;
        foreach(var m in p.mixes){
            if(sounds.Count==24||sounds.Any(a=>a.id==m.id||String.Equals(a.name,m.name,StringComparison.OrdinalIgnoreCase)))continue;
            sounds.Add(m);added++;
        }
        var book=local.games==null?new Smart115.Book{enabled=p.games.enabled}:new JavaScriptSerializer().Deserialize<Smart115.Book>(local.games);
        foreach(var source in p.games.rules){
            var r=source.Copy();
            if(r.key!="all-games"&&!catalog.items.ContainsKey(r.key)){
                var matches=catalog.items.Where(item=>String.Equals(item.Value.name,r.title,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
                if(matches.Length!=1)continue;
                r.key=matches[0].Key;
            }
            if(book.rules.Length==512||book.rules.Any(it=>it.key==r.key))continue;
            if(!sounds.Any(m=>m.id==r.audio))r.audio="";
            book=book.With(r,false);rules++;
        }
        if(added>0){audio.saved=sounds.ToArray();local.audio=Json4(audio);}
        if(rules>0)local.games=Json4(book);
        local.desktop=p.desktop;
        local.values.RemoveAll(i=>i.name=="Look62");
        local.values.Add(new Saved80{name="Look62",text=p.palette+"|"+p.icons});
        Validate119(local);
        return "Se reemplazarán el Deck de PC y la paleta. Se añadirán "+rules+" de "+p.games.rules.Length+
            " reglas y "+added+" de "+p.mixes.Length+" perfiles de audio. Los perfiles nuevos usan la salida del sistema. Se omiten duplicados y juegos sin coincidencia única.";
    }
    // Versioned encrypt-then-MAC envelope. Password is never stored on disk.
    static byte[] TripBytes125(byte[] input,string pass,bool seal){
        if(input==null||input.Length>2097152||String.IsNullOrWhiteSpace(pass)||pass.Length<12||pass.Length>160)throw new InvalidDataException();
        var header=Encoding.ASCII.GetBytes("LUMATR01");
        var salt=new byte[16];var iv=new byte[16];
        if(seal){using(var rng=RandomNumberGenerator.Create()){rng.GetBytes(salt);rng.GetBytes(iv);}}
        else{
            if(input.Length<88||(input.Length-72)%16!=0||!header.SequenceEqual(input.Take(8)))throw new InvalidDataException();
            Buffer.BlockCopy(input,8,salt,0,16);Buffer.BlockCopy(input,24,iv,0,16);
        }
        using(var kdf=new Rfc2898DeriveBytes(pass,salt,600000,HashAlgorithmName.SHA256))
        using(var cipher=Aes.Create()){
            var key=kdf.GetBytes(32);
            try{
                using(var expand=new HMACSHA256(key))
                using(var mac=new HMACSHA256(expand.ComputeHash(new byte[]{2}))){
                    cipher.Key=expand.ComputeHash(new byte[]{1});cipher.IV=iv;cipher.Mode=CipherMode.CBC;cipher.Padding=PaddingMode.PKCS7;
                    if(seal){
                        using(var enc=cipher.CreateEncryptor()){
                            var msg=header.Concat(salt).Concat(iv).Concat(enc.TransformFinalBlock(input,0,input.Length)).ToArray();
                            return msg.Concat(mac.ComputeHash(msg)).ToArray();
                        }
                    }
                    int n=input.Length-32;
                    var expected=mac.ComputeHash(input,0,n);
                    int diff=0;for(int i=0;i<32;i++)diff|=expected[i]^input[n+i];
                    if(diff!=0)throw new InvalidDataException();
                    using(var dec=cipher.CreateDecryptor())return dec.TransformFinalBlock(input,40,n-40);
                }
            }finally{Array.Clear(key,0,key.Length);}
        }
    }
    async void Transfer125(){
        using(var view=TransferView125()){
            if(standalone57)view.ShowDialog(this);else await Page57(view,125);
        }
    }
    Form TransferView125(){
        var view=new StudioForm117{Text="Luma · Cambiar de PC"};
        view.Paint+=(o,e)=>{
            var c=e.Graphics;
            Studio117.Heading(c,0xe8b7,"Cambiar de PC",255,651);
            Studio117.Plate(c,new Rectangle(4,83,372,450),Studio117.Tint(card,lav,18),bg,A(100,lav),21);
            Studio117.Badge(c,0xe7f4,38,122,61,lav,27);Studio117.Badge(c,0xe950,276,122,61,mint,27);
            Ribbon56(c,108,154,160,29,lav,mint,.3);
            Studio117.Text(c,"Tu espacio viaja contigo",new Rectangle(33,203,313,58),24,white,true);
            Studio117.Text(c,"Lleva el Deck de PC, los colores, los iconos, los perfiles de juego y la ecualización a otro equipo.",new Rectangle(33,264,311,101),17,Studio117.Dim,false,false,true);
            Studio117.Text(c,"Los vínculos móviles, altavoces y calibraciones se quedan en esta PC. Gestiona los archivos de juego en Partidas.",new Rectangle(33,389,309,109),15,mint,false,false,true);
            Studio117.Text(c,"Frase para proteger el archivo",new Rectangle(408,100,452,42),21,white,true);
            Studio117.Text(c,"Usa 12 caracteres o más. Guárdala aparte. Luma no puede recuperarla.",new Rectangle(409,151,450,54),16,Studio117.Dim,false,false,true);
            Studio117.Plate(c,new Rectangle(408,224,462,58),card,card,stroke,13);
        };
        new StudioButton117(view,"Volver",725,9,143,43,view.Close);
        var password=new TextBox{Bounds=new Rectangle(427,238,421,34),AccessibleName="Frase del archivo",BackColor=card,ForeColor=white,Font=new Font("Segoe UI",18,GraphicsUnit.Pixel),MaxLength=160,UseSystemPasswordChar=true,BorderStyle=BorderStyle.None};
        view.Controls.Add(password);
        var reveal=new CheckBox{Text="Mostrar frase",Bounds=new Rectangle(411,290,270,37),ForeColor=Studio117.Dim};
        reveal.CheckedChanged+=delegate{password.UseSystemPasswordChar=!reveal.Checked;};view.Controls.Add(reveal);
        var hint=Label51(view,"Importa solo tus propios archivos. Podrás revisar el resumen antes de confirmar.",410,413,455,111,16,false);
        var save=new StudioButton117(view,"Exportar mi espacio",408,344,226,54,()=>{}){BackColor=Studio117.Tint(card,lav,34)};
        var open=new StudioButton117(view,"Importar archivo",644,344,226,54,()=>{});
        bool busy=false;
        view.FormClosing+=(o,e)=>{if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
        Action<bool> start=async export=>{
            if(busy)return;
            var pass=password.Text;
            if(pass.Trim().Length<12){hint.Text="Elige una frase de al menos 12 caracteres.";password.Focus();return;}
            using(FileDialog picker=export?(FileDialog)new SaveFileDialog{FileName="Mi espacio.lumax",OverwritePrompt=true}:new OpenFileDialog()){
                picker.Filter="Espacio de Luma (*.lumax)|*.lumax";picker.DefaultExt="lumax";
                if(picker.ShowDialog(view)!=DialogResult.OK)return;
                var path=picker.FileName;password.Clear();busy=true;save.Enabled=open.Enabled=false;hint.Text="Comprobando el archivo…";
                try{
                    CheckPath119(path);
                    if(export){
                        var json=Json4(Pack125(Capture80(),LookCode62(look62),icons62));Read125(json);
                        var bytes=await Task.Run(()=>TripBytes125(Encoding.UTF8.GetBytes(json),pass,true));
                        if(view.IsDisposed)return;
                        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try{
                            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
                            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                        }finally{if(File.Exists(tmp))File.Delete(tmp);}
                        hint.Text="Archivo cifrado guardado. En la otra PC abre Cambiar de PC y elige Importar archivo.";
                    }else{
                        if(new FileInfo(path).Length>2097152||File.Exists(Pending80))throw new InvalidDataException();
                        var p=await Task.Run(()=>Read125(Encoding.UTF8.GetString(TripBytes125(File.ReadAllBytes(path),pass,false))));
                        if(view.IsDisposed)return;
                        var snap=Capture80();
                        // A portable import must never roll back subsequent local player activity.
                        snap.players=snap.previews=null;snap.panorama=null;
#if LUMA_PARITY
                        snap.library181=null;
#endif
                        string summary=Merge125(p,snap,ConsoleLibrary80.Read());
                        if(MessageBox.Show(view,summary+"\n\nSe guardará una copia local. ¿Importar al reiniciar Luma?","Luma · Vista previa",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){hint.Text="Cancelado. No se aplicó ningún cambio.";return;}
                        Snapshot80();
                        var file=StoreSnapshot125(snap);
                        Atomic60(Pending80,Path.GetFileName(file));
                        hint.Text="Preparado. Sal de Luma desde la bandeja y vuelve a abrirla para completar el cambio.";
                    }
                }catch{if(!view.IsDisposed)hint.Text="No se pudo completar. Revisa la frase, el archivo, la carpeta y si queda una restauración pendiente.";}
                finally{busy=false;if(!view.IsDisposed)save.Enabled=open.Enabled=true;}
            }
        };
        save.Click+=delegate{start(true);};open.Click+=delegate{start(false);};
        return view;
    }
}
