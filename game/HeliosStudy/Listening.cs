public partial class Helios {
    bool listening;
    int track;
    AudioStreamPlayer recorder;
    AudioStreamMP3[] samples;
    void SetupPlayer(){
        samples=Enumerable.Range(1,4).Select(i=>new AudioStreamMP3{
            Data=FileAccess.GetFileAsBytes("res://Models/Mira"+i+".mp3")
        }).ToArray();
        if(samples.Any(clip=>clip.GetLength()<=0))throw new Exception("Invalid voice sample");
        recorder=new AudioStreamPlayer{Stream=samples[0],VolumeDb=-4};
        AddChild(recorder);
    }
    void Librarian(bool sit){
        listening=sit;route=null;walk=replyTime=0;
        if(sit){
            feet=lookup["cabin"].p;
            bare=false;yaw=pi/2+ReclineYaw+.091f;pitch=-.127f;
        }else{
            recorder.StreamPaused=false;recorder.Stop();yaw=lookup["cabin"].angle;pitch=-.094f;
        }
    }
    void PlaySample(){
        if(lumenOpening)return;
        recorder.StreamPaused=false;recorder.Stream=samples[track];recorder.Play();
    }
    bool PlayerKey(Key k){
        if(!listening||paused)return false;
        switch(k){
            case Key.E:case Key.Escape:Librarian(false);return true;
            case Key.R:case Key.V:case Key.G:case Key.B:Librarian(false);return false;
            case Key.W:case Key.Up:case Key.Down:case Key.S:lookup["cabin"].on=!Status("cabin");return true;
            case Key.Left:case Key.A:case Key.Right:case Key.D:
                track=(track+(k is Key.Left or Key.A?-1:1)+samples.Length)%samples.Length;
                PlaySample();return true;
            case Key.Enter:case Key.Space:
                if(recorder.StreamPaused)recorder.StreamPaused=false;
                else if(recorder.Playing)recorder.StreamPaused=true;
                else PlaySample();
                return true;
        }
        return false;
    }
    void PlayerPanel(){
        var bar=new Rect2(504,750,592,113);
        overlay.DrawRect(bar,new Color("0b0f14ee"));
        if(lumenOpening){
            TxtNav("LUMEN    /    PRIVATE ARCHIVE",528,792,18,Gold);
            TxtNav(pad?"Sealed       D-pad   Shade       A   Stand":"Sealed       W   Shade       E   Stand",528,833,18,Paper);
            return;
        }
        float progress=recorder.GetPlaybackPosition()/(float)samples[track].GetLength();
        void Caption(string word,float x,float y,int size,Color ink)=>overlay.DrawString(code,new(x,y),word,HorizontalAlignment.Left,-1,size,ink);
        Caption("MIRA  /  PROLOGUE SAMPLE   0"+(track+1)+" / 04",528,783,18,Gold);
        string act=recorder.StreamPaused?"Resume":recorder.Playing?"Pause":"Play";
        Caption((pad?"X":"SPACE")+"  "+act,936,783,16,Paper);
        overlay.DrawRect(new Rect2(529,802,541,2),new Color("44505a"));
        overlay.DrawRect(new Rect2(529,802,541*Sat(progress),2),Gold);
        Caption(pad?"D-pad  Select / Shade      A  Stand":"Left / Right   Select      W   Shade      E   Stand",529,838,16,Paper);
    }
}

