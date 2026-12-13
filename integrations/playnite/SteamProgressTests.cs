// Synthetic, offline caches. No local accounts or game data are needed.
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public sealed partial class LumaCollections {
    static void CheckStat(bool value,string name){if(!value)throw new Exception(name);}
    static byte[] Sample(string value){return Encoding.UTF8.GetBytes(value.Replace("|","\0").Replace("~","\u0008"));}
    static byte[] BadgeBytes(int width,int height,bool png){
        var pixels=new byte[width*height*4];
        var image=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,pixels,width*4);
        BitmapEncoder encoder=png?(BitmapEncoder)new PngBitmapEncoder():new JpegBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using(var buffer=new MemoryStream()){encoder.Save(buffer);return buffer.ToArray();}
    }
    [STAThread]public static void Main(){
        byte[] schema=Sample("|12||stats||1||bits||0||display||name|\u0001spanish|La cumbre|~~~|1||display||name|\u0001english|Hidden|~\u0001hidden|1|~~~~~~~");
        byte[] data=Sample("|cache||1|\u0002data|\u0001|||~~~");
        var game=ParseStatCache(schema,data,"12");
        CheckStat(game!=null&&game.Rows.Count==2&&game.Total==2&&game.Unlocked==1,"counts");
        CheckStat(game.Rows[0].Name=="La cumbre"&&game.Rows[0].Unlocked&&game.Rows[1].Hidden&&game.Rows[1].Name!="Hidden","language, hidden");
        CheckStat(ParseStatCache(schema,data,"13")==null,"identifier");
        byte[] empty=Sample("|cache|~~");
        CheckStat(ParseStatCache(schema,empty,"12")==null&&ParseStatCache(schema,empty,"12",2).Unlocked==0,"known zero");
        CheckStat(ParseStatCache(schema,null,"12",2).Rows.Count==2&&ParseStatCache(schema,null,"12",3)==null,"verified zero without state");
        var unknown=ParseStatCache(schema,empty,"12",0,null,true);
        CheckStat(unknown.Unknown&&unknown.Total==2&&unknown.Rows[1].Hidden,"missing progress remains unknown");
        CheckStat(new TrophyStats{Total=2,Unknown=true}.Caption=="— / 2","avoid a false zero");
        bool rejected=false;
        try{ParseStatCache(new byte[]{0,2},data,"12");}catch(InvalidDataException){rejected=true;}
        CheckStat(rejected,"truncated");
        string raw="[[\"achievements\",{\"data\":{\"nTotal\":44,\"nAchieved\":10,\"vecHighlight\":[{\"strID\":\"a\",\"strName\":\"Test\",\"bAchieved\":true},{\"strID\":\"a\",\"strName\":\"Test\"}]}}]]";
        var partial=ParseLibraryAwards(Encoding.UTF8.GetBytes(raw));
        CheckStat(partial.Total==44&&partial.Unlocked==10&&partial.Rows.Count==1,"summary and deduplication");
        CheckStat(ParseLibraryAwards(Encoding.UTF8.GetBytes(raw.Replace(":44,",":4,")))==null,"invalid counts");
        CheckStat(ReadLocalSteam(Guid.Empty,"12")==null&&ReadLocalSteam(SteamLibraryId,"../12")==null,"guard");
        const string icon="https://shared.steamstatic.com/community_assets/images/apps/12/A3_DOORS.jpg";
        var details=Encoding.UTF8.GetBytes(raw.Replace("\"Test\",\"bAchieved\":true","\"Test\",\"bAchieved\":true,\"strImage\":\""+icon+"\",\"flAchieved\":12.5"));
        var preview=ParseLibraryAwards(details,"12");
        CheckStat(preview.Rows[0].Icon==icon&&preview.Rows[0].GlobalPercent==12.5,"summary art and rarity");
        CheckStat(ParseLibraryAwards(details,"13").Rows[0].Icon=="","other app icon");
        var poster=Sample("|12||stats||1||bits||0|\u0001name|a||display|\u0001icon|A3_DOORS.jpg|\u0001icon_gray|gray.png|\u0001name|Capitán|~~|1||display|\u0001name|secret|\u0001icon|hidden.jpg|\u0001hidden|1|~~~~~~~");
        var art=ParseStatCache(poster,data,"12",0,preview);
        CheckStat(art.Rows[0].Icon==icon&&art.Rows[0].GlobalPercent==12.5,"schema icon and summary matched by API ID");
        CheckStat(art.Rows[1].Hidden&&art.Rows[1].Icon==""&&art.Rows[1].GlobalPercent==0,"no spoiler art");
        CheckStat(ParseStatCache(poster,empty,"12",2).Rows[0].Icon.EndsWith("/gray.png"),"pending art");
        foreach(string bad in new[]{icon+"?credential=private",icon+"#url",icon.Replace("https:","http:"),
            icon.Replace(".com/",".com.evil/"),icon.Replace(".com/",".com@else.test/"),icon.Replace("12/","12/../"),
            icon.Replace("12/","12/%2f"),icon.Replace(".jpg",".svg"),"file:///tmp/p.png",icon+"\n"})
            CheckStat(AwardArt.Canonical(bad)=="","URL rejected");
        CheckStat(AwardArt.Canonical(icon)==icon&&AwardArt.Canonical(icon,"123")=="","same game only");
        CheckStat(AwardArt.Load(icon,new CancellationToken(true)).Result==null,"cancelled request");
        CheckStat(AwardArt.Load("https://example.invalid/x.jpg",CancellationToken.None).Result==null,"no arbitrary requests");
        foreach(bool isPng in new[]{true,false}){
            var decoded=AwardArt.Decode(BadgeBytes(256,256,isPng));
            CheckStat(decoded!=null&&decoded.IsFrozen&&decoded.PixelWidth==144,"decode and downsample");
        }
        CheckStat(AwardArt.Decode(BadgeBytes(1025,300,true))==null&&AwardArt.Decode(BadgeBytes(16,100,true))==null,"dimensions");
        CheckStat(AwardArt.Decode(new byte[512*1024+1])==null&&AwardArt.Decode(new byte[300])==null,"size and signature");
        Console.WriteLine("PASS Steam achievements · local binary, summary, zero, hidden, malformed data");
        Console.WriteLine("PASS official badge URLs, API IDs, artwork limits, PNG/JPEG, unknown state and privacy");
    }
}
