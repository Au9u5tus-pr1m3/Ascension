using System.IO;
using System.Text.Json;

// Rules for the inverse universe. The SkyIndex supplies identifiers and
// physical hints only. Weather, signals and organisms are fiction.
internal sealed record Scenario(int Gate,string Name,int Climate,int Society);
internal sealed record FieldRules(int Fleet,int[] PassDays,int[] PassFuel,int RoundTripFuel,int Reserve,
    int FlightDays,int ReportDays,int LabDays,int SignalDays,int IntegrationDays,int RebuildCost,
    int DangerLimit,double Handover,int Tries,int LostCarefulMax,Scenario[] Worlds){
    public static FieldRules Load(string root){
        var f=JsonSerializer.Deserialize<FieldRules>(File.ReadAllText(Path.Combine(root,"fieldwork.json")));
        if(f==null||f.PassDays.Length!=4||f.PassFuel.Length!=4||f.PassDays.Any(x=>x<=0)||f.PassFuel.Any(x=>x<=0)
          ||f.Fleet<1||f.FlightDays<=0||f.ReportDays<=0||f.LabDays<=0||f.SignalDays<=0||f.IntegrationDays<=0
          ||f.Tries<1||f.DangerLimit<=0||f.Reserve<1||f.Handover<=0||f.Handover>1)
            throw new InvalidDataException("Invalid fieldwork rules");
        return f;
    }
}
internal sealed class SurveyWorld{
    public readonly string Name;
    public readonly int Climate,Society,Seed;
    public readonly bool Life,Gas;
    public int Mask,Exposure;
    public bool Seen;
    public bool Passed(int i)=>(Mask&(1<<i))!=0;
    public bool Carrier=>Society==2&&Passed(2);
    public bool Intelligent=>Seen||Carrier||Society==2&&(Passed(1)||Passed(3))||Society==1&&Passed(3);
    public bool Blind=>!Passed(2)&&!Passed(3);
    public readonly bool[] Worked=new bool[3];
    public readonly HashSet<int> Glossary=new();
    public readonly List<int> Records=new();
    public int Attempts,Record=-1;
    public double Assisted;
    public double Understanding=>Math.Min(.96,Glossary.Count/10d+Assisted);
    public SurveyWorld(string name,SkyIndex.World body,Scenario special,int seed){
        Name=name;Seed=seed;
        if(special!=null){
            Climate=special.Climate;Society=special.Society;Life=true;return;
        }
        Gas=body.radius_e>2.3;
        Climate=Gas?4:body.eq_temp_k>360?3:body.eq_temp_k<205?0:seed%3;
        Life=!Gas&&Climate!=3&&body.eq_temp_k is not <145&&seed%4!=0;
        Society=Life&&seed%3==0?1+seed%2:0;
    }
    public string Finding(int layer)=>!Passed(layer)?"Unknown":layer switch{
        0=>Gas?"Hydrogen bands, jet storms":Life?"Oxygen imbalance, possible life":"Thin gas, no clear marker",
        1=>Society==2?"Industrial heat grid":Climate switch{0=>"Warm vents under ice",1=>"Mild volcanic shallows",2=>"Temperate river valleys",3=>"Molten surface",_=>"Turbulent bands"},
        2=>Carrier?"Modulated artificial carrier":"No carrier in this band",
        _=>Society switch{1=>"Repeated groups of hearth fires",2=>"Connected city lights",_=>"No settlement lights resolved"}
    };
    public string Verdict=>Intelligent?(Carrier?"Intelligence   /   Radio confirmed":Society==2?"Intelligence   /   Industry":"Settlements   /   Check vibrations"):
        Passed(2)&&Passed(3)&&Passed(1)?"No evidence of technology":Passed(2)?"Radio quiet   /   Inconclusive":"Intelligence   /   Unknown";
    public string Site(int i)=>(Climate switch{
        0=>new[]{"Tidal basin","Vent field","Ice margin"},
        1=>new[]{"Sheltered lagoon","Caldera shelf","Storm coast"},
        2=>new[]{"River delta","Rift valley","High plateau"},
        _=>new[]{"Lava plain","Crater rim","Ash ridge"}
    })[i];
    public string Sample(int i)=>(Climate switch{
        0=>new[]{"Tidal colony","Vent colony","Ice colony"},
        1=>new[]{"Reef strands","Plume colony","Drifting spores"},
        _=>new[]{"Delta lattice","Rift bloom","Ridge threads"}
    })[i];
    public string Hazard(int i)=>i switch{
        0=>Passed(0)?Climate==3?"Ash storm":"Calm winds":"Weather unknown",
        1=>Passed(1)?Climate==0?"Steam jets":"Seismic activity":"Heat unknown",
        _=>Passed(0)?Climate==0?"Ice storm":"High winds":"Weather unknown"
    };
    // No hidden roll. Each decision previews the exact stress after the push.
    public int Risk(int i,int taken)=>new[]{12,35,60}[i]+(Climate==3?22:0)+
        (Passed(i==1?1:0)?0:20)+taken*28;
}
internal enum LegState { Descending, Reporting, Sampling, Holding, Returning }
internal sealed class Party{
    public SurveyWorld Planet;
    public int Site,Count,ID;
    public LegState State;
    public double Left,Duration;
    public float Travel=>Duration==0?1:Math.Clamp(1-(float)(Left/Duration),0,1);
    public void Start(LegState state,int days){
        State=state;Left=Duration=days;
    }
}
internal sealed record Specimen(string Source,string Label,bool Unstable){
    public bool Tested;
    public string Record=>Source+"   /   "+Label;
    public int Reading(int i)=>i==2?3:i==0?Unstable?2:3:Unstable?8:4;
    public string Pattern=>!Tested?"Unread":$"Peaks   {Reading(0)}   {Reading(1)}   {Reading(2)}";
}
internal sealed class Cradle{
    public readonly Queue<Specimen> Incoming=new();
    public readonly List<Specimen> Cleared=new();
    public bool Sealed;
    public int Load=>Incoming.Count+Cleared.Count;
    public void Seal(){Sealed=true;Cleared.Clear();Incoming.Clear();}
}
