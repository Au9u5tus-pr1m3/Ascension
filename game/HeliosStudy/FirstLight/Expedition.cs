using System.IO;
using System.Text.Json;
using Big=System.Numerics.BigInteger;

// No scene objects or rendering units in the ephemeris. Dates are elapsed
// Earth years from the Waking. X is galactic centre, Y north, -Z prograde.
internal sealed record Ephemeris(double Epoch,double Anchor,double AnchorYear,double YearsPerRadian,
    double Days,double Sun,double Cruise,double Offset,double FirstClosure,double WindowDays,
    double InitialBearing,double Early,double Urgent,double ThrottleDays,double HomeDaysPerSecond,
    double TransitDaysPerSecond,double SurveyDaysPerSecond,double ConfirmSeconds,double CrossingSeconds,
    int Seed);
internal readonly record struct Intercept(int Number,double Opened,double Left,double Ahead,
    double West,double North,double Range,double Approach,double Duration,double Azimuth,double Elevation){
    public double Budget=>Left-Duration;
}
internal sealed class Expedition {
    public readonly Ephemeris E;
    readonly List<double> ends=new(){0},angles=new(){0};
    // Extract base-ten digits lazily, including the initial 3.
    static IEnumerable<int> Pi(){
        Big q=1,r=0,t=1,k=1,n=3,l=3;
        while(true){
            if(4*q+r-t<n*t){
                yield return (int)n;
                (q,r,n)=(10*q,10*(r-n*t),10*(3*q+r)/t-10*n);
            }else{
                (q,r,t,k,n,l)=(q*k,(2*q+r)*l,t*l,k+1,(q*(7*k)+2+r*l)/(t*l),l+2);
            }
        }
    }
    readonly IEnumerator<int> digits=Pi().GetEnumerator();
    public Expedition(string path){
        E=JsonSerializer.Deserialize<Ephemeris>(File.ReadAllText(path));
        if(E==null||E.Days<=0||E.Cruise<=E.Sun||E.Offset<=0||
            E.ThrottleDays<=0||E.WindowDays<=0||E.Early<=E.Urgent||E.Urgent<=0||
            E.YearsPerRadian<=0||E.CrossingSeconds<=0)throw new InvalidDataException("Flight parameters");
        Ensure(6);
        double origin=ends[4]-E.FirstClosure;
        for(int i=0;i<ends.Count;i++)ends[i]-=origin;
    }
    void Ensure(int index){
        while(ends.Count<=index){
            digits.MoveNext();
            int d=digits.Current;
            // Round for display only, as in the worked calendar.
            ends.Add(ends[^1]+10*Math.Pow(12,d/9d));
            angles.Add(d*36);
        }
    }
    public double Year {get;private set;}
    public double Sol=>E.Anchor+(E.Epoch+Year-E.AnchorYear)/E.YearsPerRadian;
    public int First {get;private set;}=4;
    public double End(int i){Ensure(i);return ends[i];}
    public double Angle(int i){Ensure(i);return angles[i];}
    public double Opening(int i)=>End(i-3);
    public double Window(int i){
        double advance=(Angle(i)-Angle(4)+E.InitialBearing)/360-Year*E.Days/E.WindowDays;
        double delay=(advance-Math.Floor(advance))*E.WindowDays;
        return delay<.000001||delay>E.WindowDays-.000001?0:delay;
    }
    public Intercept Read(int i,double after=0){
        double left=End(i)-Year-after,theta=Angle(i)*Math.PI/180;
        double x=E.Offset*Math.Sin(theta),y=E.Offset*Math.Cos(theta),a=left*E.Sun;
        double r=Math.Sqrt(a*a+E.Offset*E.Offset);
        // Each burn averages half cruise speed. The total distance at
        // arrival is cruise * (t - one ramp), including eased braking.
        double ramp=E.ThrottleDays/E.Days;
        double A=E.Cruise*E.Cruise-E.Sun*E.Sun,B=a*E.Sun-ramp*E.Cruise*E.Cruise;
        double t=(Math.Sqrt(B*B+A*(r*r-Math.Pow(ramp*E.Cruise,2)))-B)/A;
        return new(i,Opening(i),left,a,x,y,r,Math.Atan2(E.Offset,a)*180/Math.PI,t,
            Window(i)*360/E.WindowDays,Math.Asin(y/r)*180/Math.PI);
    }
    public double Distance(double elapsed,double duration){
        double t=Math.Clamp(elapsed,0,duration),ramp=E.ThrottleDays/E.Days;
        // Integral of smoothstep(remaining / ramp). Both speed and
        // acceleration join continuously to coast and to the stationary gate.
        if(t>duration-ramp){
            double u=(duration-t)/ramp;
            return E.Cruise*(duration-ramp-ramp*u*u*u*(1-.5*u));
        }
        return E.Cruise*(t<ramp?t*t/(2*ramp):t-ramp*.5);
    }
    public string Advance(double delta){
        if(delta<0||!double.IsFinite(delta))throw new ArgumentOutOfRangeException();
        string warning=null;
        double to=Year+delta;
        for(int i=First;i<First+3;i++){
            double life=End(i)-Opening(i);
            foreach(double threshold in new[]{E.Early,E.Urgent}){
                double at=End(i)-threshold*life;
                if(Year<at&&to>=at)warning=$"Gate {i:00}    /    "+(threshold==E.Early?"Early warning":"Closure imminent");
            }
        }
        Year=to;
        while(Year>=End(First)){
            warning=$"Gate {First:00} closed    /    Gate {First+3:00} detected";
            First++;
        }
        return warning;
    }
}

// Load the archived catalogues as supplied. Nullable coordinates remain
// searchable in the index but are never plotted at an invented origin.
internal sealed class SkyIndex {
    public sealed record Entry(string Name,string Family,string Type,double? Distance,
        double X,double Y,double Z,string[] Planets,string Method,string Alias,bool Located);
    public sealed record World(double? radius_e,double? mass_e,double? eq_temp_k,int? disc_year);
    public readonly Dictionary<string,World> Worlds=new();
    public readonly List<Entry> Local=new(),Deep=new();
    public readonly Dictionary<string,int> Hosts=new();
    public SkyIndex(string root){
        void Read(string name,Action<JsonElement> add){
            using var file=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root,"data",name+".json")));
            foreach(var item in file.RootElement.EnumerateArray())add(item);
        }
        Read("exoplanets",j=>Worlds.Add(j.GetProperty("name").GetString(),j.Deserialize<World>()));
        void Load(string file,string family,bool distant=false){
            var list=distant?Deep:Local;
            Read(file,j=>{
                string Get(string key)=>j.TryGetProperty(key,out var v)?v.GetString():null;
                double? Num(string key)=>j.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():null;
                string name=Get("host")??Get("name");
                if(file=="host_systems")Hosts[name]=list.Count;
                var planets=j.TryGetProperty("planets",out var pl)?pl.Deserialize<string[]>():Array.Empty<string>();
                bool has=Num("x")!=null&&Num("y")!=null&&Num("z")!=null;
                list.Add(new(name,family,Get("st_spectype")??Get("spectype")??Get("type")??Get("kind"),
                    Num(distant?"dist_mpc":"dist_pc"),Num("x")??0,Num("y")??0,Num("z")??0,
                    planets,Get("dist_src"),Get("common")??Get("alt"),has));
            });
        }
        Load("host_systems","NASA EXOPLANET ARCHIVE");
        Load("stars","HYG    /    4.1");
        Load("galaxies","OPENNGC    /    NED",true);
        Load("clusters","LARGE SCALE STRUCTURE",true);
    }
    public int Echo(int gate,int seed){
        if(gate==4)return Hosts["TRAPPIST-1"];
        if(gate==5)return Hosts["Kepler-186"];
        if(gate==6)return Hosts["TOI-700"];
        int index=new System.Random(unchecked(seed+gate*937)).Next(Hosts.Count);
        while(!Local[index].Located)index=(index+1)%Hosts.Count;
        return index;
    }
}
