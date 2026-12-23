public partial class Helios {
    // The report, sentence and candidate words always reference the same scene.
    readonly record struct Utterance(string Report,int[] Tokens,int[] Choices);
    static readonly string[] lexicon={"water","boat","dawn","stone","leave","build","share","trade","peace","return"};
    static readonly Utterance[] phrases={
        new("At dawn a stone boat touches water.",new[]{2,1,0},new[]{0,3,1,2}),
        new("A stone boat leaves at dawn.",new[]{3,1,4},new[]{3,4,2,1}),
        new("Crews build a boat to share water.",new[]{5,1,6},new[]{0,6,5,1}),
        new("At dawn they trade water and return.",new[]{7,0,9},new[]{7,9,2,0}),
        new("A boat returns in peace at dawn.",new[]{1,9,8},new[]{9,2,8,1})
    };
    string Token(SurveyWorld p,int i){
        if(p.Glossary.Contains(i))return lexicon[i];
        int index=(i*17+p.Seed%49)%49;
        return new[]{"vu","li","za","oi","tu","en","xa"}[index/7]+new[]{"mai","sei","la","te","ko","io","zu"}[index%7];
    }
    string Phrase(SurveyWorld p)=>string.Join("    ",phrases[p.Record].Tokens.Select(i=>Token(p,i)));
    Order[] SignalOrders(){
        var p=Focus;
        if(!p.Intelligent)return new[]{new Order("No source identified","Try radio, heat and night-side lights",false)};
        if(p.Understanding>=surveyRules.Handover)return new[]{new Order("Thinkers translating","Progress continues on the mission clock",false)};
        if(recording!=null)return new[]{new Order("Receiving    /    "+recording.Name,$"{signalLeft:N1} days left",false)};
        if(p.Record<0||p.Attempts<=0||phrases[p.Record].Tokens.All(p.Glossary.Contains)){
            bool passive=p.Carrier;
            if(!passive&&p.Society==2)return new[]{new Order("Locate a carrier","Complete a radio pass on this planet",false)};
            return new[]{new Order(passive?"Record passive radio":"Deploy vibration probe",
                $"{surveyRules.SignalDays} d    /    "+(passive?"Remain hidden":"2 fuel    /    +12 detection"))};
        }
        return phrases[p.Record].Choices.Select(i=>new Order(lexicon[i],p.Glossary.Contains(i)?"Translated":"Try this meaning",!p.Glossary.Contains(i))).ToArray();
    }
    (string,string,string,string) SignalContext(){
        var p=Focus;
        return ("Understand    /    "+p.Understanding.ToString("P0"),p.Record<0?p.Verdict:Phrase(p),
            p.Record<0?"A quiet band alone cannot rule out life.":phrases[p.Record].Report,
            p.Understanding>=surveyRules.Handover?"Translation handed to the thinkers.":p.Record<0?"Identify a source to collect a signal.":$"Tries left  {p.Attempts}   /   Thinkers at {surveyRules.Handover:P0}");
    }
    void SignalChoice(int choice){
        var p=Focus;
        if(p.Record<0||p.Attempts<=0||phrases[p.Record].Tokens.All(p.Glossary.Contains)){
            if(!p.Carrier){
                if(!Spend(2))return;
                Expose(p,12);
            }
            recording=p;signalLeft=surveyRules.SignalDays;row=0;return;
        }
        var phrase=phrases[p.Record];
        int word=phrase.Choices[choice];p.Attempts--;
        if(phrase.Tokens.Contains(word)){
            string symbol=Token(p,word);p.Glossary.Add(word);
            Alert(p.Understanding>=surveyRules.Handover?"Thinkers have taken over translation":symbol+"    /    "+lexicon[word]);
        }else Alert("No match    /    "+p.Attempts+" tries left");
        row=0;
    }
    void SignalStep(double days){
        foreach(var p in worlds)if(p.Understanding>=surveyRules.Handover)p.Assisted+=days/1800;
        if(recording==null||(signalLeft-=days)>0)return;
        var source=recording;recording=null;
        // Repeat a missed phrase until the core nouns are understood.
        int limit=source.Glossary.Count<3?1:source.Glossary.Count<5?3:phrases.Length;
        int next=Enumerable.Range(0,limit).FirstOrDefault(i=>phrases[i].Tokens.Any(k=>!source.Glossary.Contains(k)));
        if(!source.Records.Contains(next))source.Records.Add(next);
        source.Record=next;source.Attempts=surveyRules.Tries;
        if(station==Station.Signals)row=0;
        Alert(source.Name+"    /    Transmission received");
    }
}
