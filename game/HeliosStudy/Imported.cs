public partial class Helios {
    // Reuse the same instanced mesh and PBR surfaces for repeat installations.
    readonly Dictionary<string,Node3D> fittings=new();
    Node3D Astra(string id,V location,float angle,float scale){
        Node3D obj;
        if(fittings.TryGetValue(id,out var master)){
            obj=(Node3D)master.Duplicate();
        }else{
            using var doc=new GltfDocument();using var state=new GltfState();
            if(doc.AppendFromFile("res://Models/"+id+".glb",state)!=Error.Ok)throw new Exception(id);
            obj=(Node3D)doc.GenerateScene(state);
            foreach(MeshInstance3D item in obj.FindChildren("*","MeshInstance3D",true,false)){
                var mesh=item.Mesh;
                for(int i=0;i<mesh.GetSurfaceCount();i++){
                    if(mesh.SurfaceGetMaterial(i) is not StandardMaterial3D m)continue;
                    string key=m.ResourceName.ToLowerInvariant();
                    if(key=="glass"){
                        m.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
                        m.AlbedoColor=new Color(.78f,.89f,.94f,.15f);m.Roughness=.12f;
                        continue;
                    }
                    if(key.StartsWith("display")&&(m.EmissionTexture??m.AlbedoTexture)!=null){
                        m.AlbedoTexture=m.EmissionTexture??m.AlbedoTexture;
                        m.AlbedoColor=Colors.White;m.EmissionEnabled=false;
                        m.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;
                        continue;
                    }
                    int tint=key switch{
                        "silver"=>Steel,"steel"=>Tin,"graphite"=>Iron,"rubber" or "black"=>Black,
                        "iron"=>Plate,"ivory" or "shell"=>Ivory,"bronze"=>Bronze,"gold"=>Bronze,"copper"=>Copper,
                        "ochre" or "amber" or "dim"=>Yellow,"dark"=>Black,"vent"=>Void,
                        "cyan"=>Blue,"white"=>Lamp,_=>Ink};
                    var material=ShaderAt("machined");
                    material.SetShaderParameter("grain",dust);
                    material.SetShaderParameter("finish",palette[tint]);
                    material.SetShaderParameter("matte",key is "rubber" or "shell" or "ivory" or "ochre");
                    material.SetShaderParameter("glow",key switch{"white"=>1.9f,"cyan"=>1.48f,"amber"=>2.8f,"dim"=>.51f,_=>0f});
                    item.SetSurfaceOverrideMaterial(i,material);
                }
            }
            fittings.Add(id,obj);
        }
        obj.Transform=frame*new T(ry(angle).Scaled(S(scale)),location);
        host.AddChild(obj);
        return obj;
    }
    void ImportedBench(string id){
        if(id=="crawler")RepairNursery();
        if(id=="archive"){
            foreach(int s in sides)Astra("06_Archive_Rack",new(.342f*s,1.011f,2.987f),pi,.588f);
            Line(new(.026f,1.022f,2.603f),new(.026f,2.439f,2.603f),.022f,Steel);
            Animate(new(.032f,1.709f,2.59f),t=>Shift(Y*(.523f*Sin(t*.63f)*(1-Value(id)))-Z*.088f*Value(id)),()=>{
                B(0,0,0,.115f,.147f,.108f,Ivory);
                B(-.157f,0,0,.379f,.056f,.068f,Steel);
                B(-.285f,0,-.041f,.096f,.017f,.018f,Honey);
            });
        }
        if(id=="power"){
            Astra("07_Power_Isolator",new(0,1.013f,2.949f),pi,.887f);
            Animate(new(-.231f,1.076f,2.549f),t=>Spin(rx(-.871f*Value(id))),()=>{
                foreach(int s in sides){
                    Disc(X*s*.274f,X,.063f,.059f,Bronze);
                    B(s*.274f,.127f,0,.047f,.291f,.049f,Steel);
                }
                Disc(Y*.261f,X,.039f,.615f,Black);
                Disc(Y*.261f,X,.041f,.313f,Yellow);
            });
        }
    }
}
