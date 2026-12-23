public partial class Helios {
    // Scale or shear anywhere up the chain stretches every vertex below it.
    float CheckBoneTransforms(int frame){
        if(!following||!android.Visible||!android.Scale.IsEqualApprox(S(SuitScale)))
            throw new Exception("Avatar unavailable or resized");
        float worst=0;
        for(int b=0;b<rests.Length;b++){
            T tr=Joint(b);
            var rest=rig.GetBoneRest(b);
            if(!tr.IsFinite())throw new Exception($"Nonfinite {rig.GetBoneName(b)} frame {frame}");
            if(b!=hips&&b!=chest&&(rig.GetBonePosePosition(b)-rest.Origin).Length()>.00001f)
                throw new Exception($"Joint offset drift {rig.GetBoneName(b)} frame {frame}");
            var basis=tr.Basis;
            float shear=Max(Abs(basis.X.Dot(basis.Y)),Max(Abs(basis.Y.Dot(basis.Z)),Abs(basis.Z.Dot(basis.X))));
            float error=Max((basis.Scale-V.One).Length(),shear);
            float local=(rig.GetBonePoseScale(b)-V.One).Length();
            if(local>.00002f||error>.0002f||basis.Determinant()<=0)
                throw new Exception($"Rig drift at {rig.GetBoneName(b)} frame {frame} local {local} global {error}");
            worst=Max(worst,Max(error,local));
        }
        return worst;
    }

    // Repeat the shrine view, then push against both sides of a passage.
    void LongPoseCheck(){
        const int hz=60,segment=20*hz,frames=5*60*hz;
        const float dt=1f/hz;
        float worst=0;
        int braced=0;
        for(int i=0;i<frames;i++){
            int section=(i/segment)%3;
            float angle=section==0?pi:section==1?-pi/2:pi/2;
            if(i%segment==0)MarkStart(section==0?lookup["shrine"].p:new V(0,0,19),angle,0,1.6f);
            V push=section==0?V.Zero:section==1?X:-X;
            timer=i*dt;
            yaw=angle+1.81f*Sin(i*.025f);
            pitch=.37f*Sin(i*.053f);
            DriveBody(push,1.34f,dt);
            Embody(dt);
            if(pressWall>.8f)braced++;
            if(i%8==0||i==frames-1)worst=Max(worst,CheckBoneTransforms(i));
        }
        if(braced<frames/2)throw new Exception("Missing wall contact during replay");
        GD.Print($"PASS {frames} frames at {hz} Hz, {braced} braced, {rests.Length} joints, peak scale/shear error {worst:F8}");
    }
}
