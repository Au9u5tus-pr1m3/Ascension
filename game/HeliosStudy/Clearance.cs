public partial class Helios {
    // Reserve clearance for the eye and shoulders around equipment.
    // Use each module's local frame at bends and on ramps.
    readonly record struct Rack(V Centre,V Across,V Along,float Half,float Depth);
    readonly Dictionary<(int,int),List<Rack>> shoulders=new();
    void Reserve(Cut kind,int index,float width){
        float depth=kind switch{
            Cut.Collar or Cut.Crossing when index%3!=0=>1.273f-Min(.502f,.365f*width)-.057f,
            Cut.Honeycomb=>.753f,Cut.Bearing=>.781f,Cut.Fibres=>.802f,
            Cut.Archive=>.838f,Cut.Bus or Cut.Cooler=>.866f,_=>.844f};
        var rack=new Rack(frame.Origin,-frame.Basis.X,frame.Basis.Z,width*.5f,depth);
        int bx=Bucket(rack.Centre.X),bz=Bucket(rack.Centre.Z);
        for(int i=bx-1;i<=bx+1;i++)for(int j=bz-1;j<=bz+1;j++){
            if(!shoulders.TryGetValue((i,j),out var nearby))shoulders[(i,j)]=nearby=new();
            nearby.Add(rack);
        }
    }
    V BodySlide(V p){
        if(!shoulders.TryGetValue((Bucket(p.X),Bucket(p.Z)),out var nearby))return p;
        foreach(var rack in nearby){
            V d=p-rack.Centre;
            if(Abs(d.Y)>.74f||d.LengthSquared()>4.4f)continue;
            float along=Max(0,Abs(d.Dot(rack.Along))-rack.Half);
            float side=rack.Depth-d.Dot(rack.Across);
            if(side<-.08f||along>.386f)continue;
            float push=.386f-side-along*along*2.35f;
            if(push<=0)continue;
            var q=p-push*rack.Across;
            if(FloorAt(ref q))p=q;
        }
        return p;
    }
}
