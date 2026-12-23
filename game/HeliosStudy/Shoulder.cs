public partial class Helios {
    bool thirdPerson=true;
    float zoom=2.914f,swap=1,shoulder,boom,followFov,aimLevel;
    bool resetBoom;
    float liveZoom,focusHand;
    void ResetBoom(){
        liveZoom=zoom;focusHand=0;
        resetBoom=true;shoulder=swap*.369f;aimLevel=feet.Y;followFov=55;
    }
    void ViewSwitch(){
        thirdPerson=!thirdPerson;
        if(!thirdPerson)following=false;
        ResetBoom();
    }
    // Sweep from the player, not the previous camera location. This prevents
    // a lateral pan from cutting through the inside of a 90-degree bend.
    float Sweep(V delta,out float floor){
        V point=feet;
        floor=feet.Y;
        V rim=delta.Normalized().Cross(Y)*.046f;
        int n=Math.Max(1,(int)Ceiling(delta.Length()/.044f));
        for(int i=1;i<=n;i++){
            point=feet+delta*(i/(float)n);point.Y=floor;
            var pad=rim*Smooth(delta.Length()*i/n/.571f);
            var a=point+pad;var b=point-pad;
            if(!FloorAt(ref point)||Abs(point.Y-floor)>.253f||
                i>2&&(!FloorAt(ref a)||!FloorAt(ref b))||
                (point.X< -22.23f&&Abs(point.Z-40)<.58f&&feet.X> -22.23f))return (i-1f)/n;
            floor=point.Y;
        }
        return 1;
    }
    void ShoulderCamera(float dt){
        float speed=previousSpeed;
        var axes=ry(yaw);
        float sprint=Smooth((speed-1.83f)/1.29f);
        float crowd=Smooth((feet.Z-14)*.47f);
        float look=Math.Clamp(pitch,-1.31f,1.24f);
        liveZoom=Mathf.Lerp(liveZoom,zoom,Ease(dt,10));
        focusHand=Mathf.Lerp(focusHand,GesturePose,Ease(dt,12));
        float lift=1.087f+.045f*crowd+.331f*Smooth((2.4f-liveZoom)/1.43f);
        float len=liveZoom+.21f*sprint-.18f*crowd;
        float desiredSide=swap*(.586f-.196f*crowd);
        len=Mathf.Lerp(len,Min(len,1.74f),focusHand);
        desiredSide=Mathf.Lerp(desiredSide,.46f,focusHand);
        // A narrow doorway can accept the centre line but reject the offset.
        // Collapse the offset first, then pull in the boom if necessary.
        float flat=len*Cos(look);
        V ray=axes.Z*flat;
        float middle=Sweep(ray,out _);
        float edge=Sweep(ray+axes.X*desiredSide,out _);
        if(middle*flat<1.81f&&edge+.05f>=middle)desiredSide=swap*.488f;
        bool cross=false;
        if(Max(middle,edge)<.64f){
            float other=Sweep(ray-axes.X*desiredSide,out _);
            if(other>Max(edge,middle)+.23f){
                desiredSide=-desiredSide;edge=other;cross=true;
            }
        }
        if(edge+.075f<middle)desiredSide*=Smooth(edge/Max(.01f,middle));
        shoulder=Mathf.Lerp(shoulder,desiredSide,Ease(dt,edge<middle?19:6.5f));
        if(cross&&shoulder*desiredSide<0)shoulder=desiredSide*.77f;
        V sight=ray+axes.X*shoulder;
        float allowed=Sweep(sight,out var floor);
        if(allowed+.16f<middle){
            shoulder*=.32f;sight=ray+axes.X*shoulder;
            allowed=Sweep(sight,out floor);
        }
        float across=Smooth((2.39f-flat*allowed)/1.42f);
        // Keep the player out of the sightline at a console or short bulkhead.
        // Only expand toward the shoulder if the entire diagonal is clear.
        if(across>.001f&&flat*allowed>.37f){
            V inner=ray*allowed;
            float shift=Mathf.Lerp(shoulder*allowed,Mathf.Clamp(shoulder*1.44f,-.525f,.525f),across);
            V proposed=inner+axes.X*shift;
            float room=Sweep(proposed,out float level);
            if(room>.85f){
                flat*=allowed;len*=allowed;ray=inner;
                sight=proposed;allowed=room;floor=level;
            }
        }
        float length=sight.Length();
        float limit=allowed*length;
        // Stop inward motion on the first blocked frame. Only the return
        // spring is damped, so even a sprint cannot force the lens into a wall.
        boom=resetBoom?limit:Min(limit,Mathf.Lerp(boom,limit,Ease(dt,6.8f)));
        float fraction=boom/Max(.01f,length);
        if(fraction<allowed-.01f)Sweep(sight*fraction,out floor);
        aimLevel=Mathf.Lerp(aimLevel,feet.Y,Ease(dt,17));
        float close=1-Smooth((flat*fraction-.33f)/1.09f);
        float y=Mathf.Lerp(aimLevel+lift,feet.Y+1.664f,Max(close,across*.86f))-Sin(look)*len*fraction;
        float top=feet.Z<14.1f&&feet.Z+sight.Z*fraction<14.1f?4.4f:2.126f;
        y=Math.Clamp(y,floor+.18f,floor+top);
        float pitchAim=Atan2(Mathf.Lerp(aimLevel+lift,feet.Y+1.664f,across*.86f)-y,Max(.02f,ray.Dot(axes.Z)*fraction));
        float tracking=Mathf.Lerp(pitchAim,look,close);
        camera.Position=feet+sight*fraction+Y*(y-feet.Y);
        camera.Rotation=new(tracking,yaw,0);
        float next=54.5f+.96f*crowd+5.25f*sprint+9.1f*close;
        followFov=resetBoom?next:Mathf.Lerp(followFov,next,Ease(dt,6.4f));
        camera.Fov=followFov;
        float fade=1-Smooth((boom-.365f)/.30f);
        android.Visible=fade<.997f;
        foreach(var mesh in skinParts)mesh.Transparency=fade;
        resetBoom=false;
    }
    // Keep the door open while the trailing camera is still in its track.
    float CabinOpening(){
        float open=DoorClearance(feet);
        if(!following||!Following||Abs(feet.Z-46.5f)>3.2f||Abs(feet.X+18.656f)>4.7f)return open;
        float a=feet.X+18.656f,b=camera.Position.X+18.656f;
        if(a*b<0)return 1;
        return Max(open,DoorClearance(camera.Position));
    }
}
