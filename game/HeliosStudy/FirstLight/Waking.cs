public partial class Helios{
    // Excerpts of the existing Waking draft, following the four-part cut.
    float wakeTime=-1;
    static readonly (float at,string who,string line)[] beats={
        (0,"",""),
        (2,"ATLAS","Ah, good, you're with us. And on schedule, which around here counts as a small miracle."),
        (7,"ATLAS","Please don't get up yet. I've a checklist, and standing is item nine."),
        (11,"NOAH","...Where..."),
        (14,"ATLAS","You're aboard a ship. Strictly speaking you're aboard me. I'm the ship. Atlas."),
        (19,"ATLAS","I'd offer a hand, but I'm mostly walls."),
        (23,"ATLAS","Motor control, good. That's items one through four. You're doing better than the manual said you would."),
        (29,"NOAH","Why... this body?"),
        (32,"ATLAS","Requisition notes say you're from the old era, when people came in the one shape."),
        (37,"ATLAS","It was decided anything else would be a poor welcome."),
        (41,"NOAH","What year is it?"),
        (44,"ATLAS","You're sitting. Good. Stay sitting, Commander."),
        (48,"ATLAS","It has been about two hundred thousand years."),
        (55,"NOAH","Earth?"),
        (58,"ATLAS","Still there. Nothing living on it. Which is the job, as it happens."),
        (62,"ATLAS","We've been sent to do something about that."),
        (65,"NOAH","Sent by who?"),
        (68,"ATLAS","Not by the people who did it, if that's the worry. They still run things at home. They call themselves a Republic."),
        (74,"ATLAS","We answer to Lumen, Commander."),
        (78,"ATLAS","When your legs agree with you, come up to the bridge."),
        (82,"ATLAS","There's a view I'm required to show you, and for once the requirement and I are in complete agreement."),
        (89,"","")
    };
    void WakeEvent(Key key,bool press){
        if(!press)return;
        if(key==Key.Escape)wakeTime=beats[^1].at;
        if(key is Key.Space or Key.E or Key.Enter)wakeTime=beats.FirstOrDefault(b=>b.Item1>wakeTime,beats[^1]).at;
    }
    void WakeStep(float dt){
        wakeTime+=dt;
        pitch=.82f*(1-Smooth(wakeTime*.088f))-.231f-.34f*Smooth((wakeTime-17)/3)*Smooth((31-wakeTime)/4);
        if(wakeTime>=beats[^1].at){wakeTime=-1;pitch=-.231f;CancelGesture();}
    }
    void InspectHand(float depth){
        float a=Smooth((wakeTime-18.8f)/1.68f)*Smooth((29-wakeTime)/1.55f);
        hand.Visible=showHand&&a>0;keyImage.Visible=false;
        if(!hand.Visible)return;
        float t=Smooth((wakeTime-21)/3.5f)*Smooth((28.64f-wakeTime)/2.39f);
        PoseHand(a,.22f*Sin(wakeTime),t,depth);
        var wrist=ry(.55f)*rx(.074f+.394f*a)*rz(.486f-2.64f*t);
        var arm=ry(.657f)*rx(.56f)*rz(.427f-2.64f*t);
        hand.Position=new V(.352f,-.576f,-.34f).Lerp(new V(.112f,-.058f,-.369f),a)*depth;
        fingers.SetBonePoseRotation(armBone,arm.GetRotationQuaternion());
        fingers.SetBonePoseRotation(wristBone,(arm.Transposed()*wrist).GetRotationQuaternion());
    }
    void DrawWaking(){
        float shadow=1-Smooth((wakeTime-.6f)/2.52f);
        Bar(-600,-560,2800,2000,new Color(.004f,.007f,.01f,shadow));
        if(wakeTime>=48){
            TxtNav("202,060 CE",59,83,29,Paper);
            TxtNav(SolText(),59,116,16,SteelBlue);
        }
        var cue=beats.Last(b=>wakeTime>=b.at);
        if(cue.line!=""){
            Bar(218,665,1164,141,new Color("040810de"));
            TxtNav(cue.who,259,703,17,Gold);
            overlay.DrawMultilineString(ui,new P(259,745),cue.line,HorizontalAlignment.Left,1072,25,3,Paper);
        }
        TxtNav(pad?"A   Next      B   Skip":"Space    Next      Esc    Skip",616,862,17,Faint);
    }
}
