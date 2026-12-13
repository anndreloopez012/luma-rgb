// Synthetic, offline caches. No local accounts or game data are needed.
using System;
using System.IO;
using System.Text;

public sealed partial class LumaCollections {
    static void CheckStat(bool value,string name){if(!value)throw new Exception(name);}
    static byte[] Sample(string value){return Encoding.UTF8.GetBytes(value.Replace("|","\0").Replace("~","\u0008"));}
    public static void Main(){
        byte[] schema=Sample("|12||stats||1||bits||0||display||name|\u0001spanish|La cumbre|~~~|1||display||name|\u0001english|Hidden|~\u0001hidden|1|~~~~~~~");
        byte[] data=Sample("|cache||1|\u0002data|\u0001|||~~~");
        var game=ParseStatCache(schema,data,"12");
        CheckStat(game!=null&&game.Rows.Count==2&&game.Total==2&&game.Unlocked==1,"counts");
        CheckStat(game.Rows[0].Name=="La cumbre"&&game.Rows[0].Unlocked&&game.Rows[1].Hidden&&game.Rows[1].Name!="Hidden","language, hidden");
        CheckStat(ParseStatCache(schema,data,"13")==null,"identifier");
        byte[] empty=Sample("|cache|~~");
        CheckStat(ParseStatCache(schema,empty,"12")==null&&ParseStatCache(schema,empty,"12",2).Unlocked==0,"known zero");
        bool rejected=false;
        try{ParseStatCache(new byte[]{0,2},data,"12");}catch(InvalidDataException){rejected=true;}
        CheckStat(rejected,"truncated");
        string raw="[[\"achievements\",{\"data\":{\"nTotal\":44,\"nAchieved\":10,\"vecHighlight\":[{\"strID\":\"a\",\"strName\":\"Test\",\"bAchieved\":true},{\"strID\":\"a\",\"strName\":\"Test\"}]}}]]";
        var partial=ParseLibraryAwards(Encoding.UTF8.GetBytes(raw));
        CheckStat(partial.Total==44&&partial.Unlocked==10&&partial.Rows.Count==1,"summary and deduplication");
        CheckStat(ParseLibraryAwards(Encoding.UTF8.GetBytes(raw.Replace(":44,",":4,")))==null,"invalid counts");
        CheckStat(ReadLocalSteam(Guid.Empty,"12")==null&&ReadLocalSteam(SteamLibraryId,"../12")==null,"guard");
        Console.WriteLine("PASS Steam achievements · local binary, summary, zero, hidden, malformed data");
    }
}
