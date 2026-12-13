package app.lumahub.wake;

public final class TargetTest {
    static int n;
    static void check(boolean value) {
        n++;
        if (!value) throw new AssertionError("case " + n);
    }
    public static void main(String[] args) {
        String base = "luma://wake?mac=02%3Aab%3A00%3A3d%3A04%3A05&broadcast=";
        Target t = Target.parse(base+"192.168.8.255");
        check(t != null && t.mac.equals("02:AB:00:3D:04:05"));
        check(Target.PORT == 9 && Target.parse(t.link()) != null);
        check(t.matches(new byte[] {(byte)192,(byte)168,8,12},24));
        check(!t.matches(new byte[] {(byte)192,(byte)168,7,12},24));
        check(!t.matches(new byte[] {(byte)192,(byte)168,8,12},16));
        check(!t.matches(new byte[] {(byte)192,(byte)168,8,-1},24));
        check(!t.matches(new byte[16],24));
        byte[] p=t.packet();
        check(p.length==102);
        for(int i=0; i<6; i++)check(p[i]==-1);
        byte[] expected={2,(byte)0xab,0,0x3d,4,5};
        for(int i=6; i<102; i++)check(p[i]==expected[(i-6)%6]);
        for(String ip:new String[]{"10.0.0.255","172.16.0.255","172.31.255.255","192.168.0.255"})
            check(Target.parse(base+ip)!=null);
        for(String ip:new String[]{"10.0.1.0","10.0.0.1","192.168.08.255","10.0.256.255",
            "255.255.255.255","172.32.1.255","172.15.1.255","127.0.0.255","8.8.8.255",
            "example.com","::1","10.0.1.255#","10.0.1.255&port=7","10.0.1.255&mac=02:12:34:56:78:90"})
            check(Target.parse(base+ip)==null);
        for(String bad:new String[]{"http://wake","luma://wake/","luma://u@wake","luma://wake:9","luma://wake.invalid"})
            check(Target.parse(t.link().replace("luma://wake", bad))==null);
        for(String mac:new String[]{"00:00:00:00:00:00","FF:FF:FF:FF:FF:FF","01:02:03:04:05:06","02-AB-00-3D-04-05","04%253A01"})
            check(Target.parse(t.link().replace(t.mac,mac))==null);
        check(Target.parse("luma://wake?broadcast=10.0.0.255&mac=02:12:34:56:78:90")!=null);
        System.out.println("PASS Luma Wake Android | "+n+" checks, no socket opened");
    }
}
