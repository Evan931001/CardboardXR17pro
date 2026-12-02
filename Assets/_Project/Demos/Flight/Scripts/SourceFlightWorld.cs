using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static CardboardXR.Demos.Flight.SourceFlightPhysics;
namespace CardboardXR.Demos.Flight
{
    public sealed class SourceFlightWorld : MonoBehaviour
    {
        public Transform Aircraft,Body,Cowl,Prop,LeftAileron,RightAileron,Elevator,Rudder,LeftFlap,RightFlap;
        readonly List<Object> owned=new();
        readonly List<(Vector3 center,float radius,string name)> obstacles=new();
        readonly List<Transform> socks=new();
        readonly List<Transform> clouds=new();
        Material white,blue,red,dark,glass,shadowMaterial,discMaterial;Transform sky,sunGlow,shadow,disc,blade;
        Texture2D puffTexture;
        sealed class RandomSource { uint seed;public RandomSource(uint value){seed=value;}public float Next(){unchecked{seed+=0x6D2B79F5;uint t=(seed^(seed>>15))*(1|seed);t=(t+(t^(t>>7))*(61|t))^t;return (t^(t>>14))/4294967296f;}} }
        static float Hash(int x,int y){unchecked{uint h=(uint)(x*374761393+y*668265263);h=(h^(h>>13))*1274126177;h^=h>>16;return h/4294967296f;}}
        static float Noise(float x,float y){int xi=Mathf.FloorToInt(x),yi=Mathf.FloorToInt(y);float xf=x-xi,yf=y-yi,u=xf*xf*(3-2*xf),v=yf*yf*(3-2*yf);float a=Hash(xi,yi),b=Hash(xi+1,yi),c=Hash(xi,yi+1),d=Hash(xi+1,yi+1);return a+(b-a)*u+(c-a)*v+(a-b-c+d)*u*v;}
        static float Fbm(float x,float z){float s=0,a=.5f,f=1;for(int i=0;i<5;i++){s+=a*Noise(x*f,z*f);f*=2.03f;a*=.5f;x+=17.3f;z+=9.1f;}return s/.96875f;}
        public static float Ground(float x,float z)
        {
            float dz=z< -1000?-1000-z:z>1000?z-1000:0;
            float dzb=z< -10500?-10500-z:z>500?z-500:0;
            float m=Smooth(1500,6500,Mathf.Min(new Vector2(x,dz).magnitude,new Vector2(x-2500,dzb).magnitude));if(m<=0)return 30;
            float n=Fbm(x*.00018f+3.1f,z*.00018f+7.7f),h=n<.42f?30-(.42f-n)*260:30+1000*Mathf.Pow((n-.42f)/.35f,1.5f);
            h+=10*(Noise(x*.004f,z*.004f)-.5f)+3*(Noise(x*.02f,z*.02f)-.5f);return 30+m*(h-30);
        }
        Material Mat(string name,Color color){var m=new Material(Resources.Load<Shader>("SourceFlightSurface")){name=name,color=color};owned.Add(m);return m;}
        Transform Group(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        Transform Box(string name,Transform parent,Vector3 position,Vector3 scale,Material material,PrimitiveType type=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=Render(position);go.transform.localScale=scale;Destroy(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
        }
        Transform Cylinder(string name,Transform parent,Vector3 position,float top,float bottom,float height,Material mat,bool longitudinal=false)
        {
            const int n=20;var verts=new Vector3[(n+1)*2+2];var tris=new List<int>();
            for(int i=0;i<=n;i++){float a=i*Mathf.PI*2/n;verts[i*2]=new Vector3(Mathf.Cos(a)*bottom,-height/2,Mathf.Sin(a)*bottom);verts[i*2+1]=new Vector3(Mathf.Cos(a)*top,height/2,Mathf.Sin(a)*top);if(i<n){int k=i*2;tris.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});}}
            int bot=verts.Length-2,cap=verts.Length-1;verts[bot]=Vector3.down*height/2;verts[cap]=Vector3.up*height/2;
            for(int i=0;i<n;i++)tris.AddRange(new[]{bot,i*2,(i+1)*2,cap,(i+1)*2+1,i*2+1});
            var mesh=new Mesh{name=name};mesh.vertices=verts;mesh.triangles=tris.ToArray();mesh.RecalculateNormals();owned.Add(mesh);
            var t=Group(name,parent);t.localPosition=Render(position);if(longitudinal)t.localRotation=Quaternion.Euler(-90,0,0);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;return t;
        }
        public void Build()
        {
            white=Mat("Aircraft white",new Color(.945f,.945f,.933f));blue=Mat("Aircraft blue",new Color(.12f,.31f,.55f));red=Mat("Navigation red",new Color(.75f,.22f,.17f));dark=Mat("Rubber",new Color(.13f,.13f,.13f));glass=Mat("Glazing",new Color(.105f,.165f,.227f));
            Terrain();Airport(0,0);Airport(2500,-9500);Forest();BuildAircraft();
            var sun=Group("Flight sunlight",transform).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.05f;sun.color=new Color(1,.94f,.85f);sun.transform.rotation=Quaternion.LookRotation(-new Vector3(.45f,.62f,.5f));
            BuildClouds(new RandomSource(777));BuildSky();
        }
        void BuildClouds(RandomSource random)
        {
            var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);var pixels=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){float r=Vector2.Distance(new(x,y),new(64,64))/62;float alpha=r<.5f?Mathf.Lerp(.95f,.55f,r*2):Mathf.Lerp(.55f,0,Mathf.Clamp01((r-.5f)*2));pixels[y*128+x]=new Color(1,1,1,alpha*.88f);}texture.SetPixels(pixels);texture.Apply();owned.Add(texture);puffTexture=texture;
            var mat=new Material(Resources.Load<Shader>("SourceFlightCloud"));mat.mainTexture=texture;owned.Add(mat);
            for(int i=0;i<55;i++){float x=(float)(random.Next()-.5)*36000+1000,z=-5000+(float)(random.Next()-.5)*36000,y=1500+(float)random.Next()*900;int count=5+Mathf.FloorToInt(random.Next()*5);for(int j=0;j<count;j++){float r=300+(float)random.Next()*500;var t=Box("Cloud puff",transform,new(x+(float)(random.Next()-.5)*900,y+(float)(random.Next()-.3)*120,z+(float)(random.Next()-.5)*900),new(r*2.2f,r*1.1f,1),mat,PrimitiveType.Quad);clouds.Add(t);}}
        }
        public void PositionSky(Vector3 cameraPosition,Quaternion cameraRotation)
        {
            foreach(var cloud in clouds)cloud.localRotation=cameraRotation;
            sky.localPosition=cameraPosition;sunGlow.localPosition=cameraPosition+new Vector3(.45f,.62f,.5f).normalized*50000;sunGlow.localRotation=cameraRotation;
        }
        Material Transparent(string name,Color color,Texture texture=null){var mat=new Material(Resources.Load<Shader>("SourceFlightCloud")){name=name,color=color,mainTexture=texture?texture:Texture2D.whiteTexture};owned.Add(mat);return mat;}
        void BuildSky()
        {
            var mat=new Material(Resources.Load<Shader>("SourceFlightSky"));owned.Add(mat);
            sky=Box("Sky gradient",transform,Vector3.zero,Vector3.one*120000,mat,PrimitiveType.Sphere);
            sunGlow=Box("Sun glow",transform,Vector3.zero,new(9000,9000,1),Transparent("Sun glow",new(1,.94f,.75f,.85f),puffTexture),PrimitiveType.Quad);
            Cylinder("Destination B beacon",transform,new(2440,380,-8440),6,6,700,Transparent("Beacon",new(.25f,.88f,1,.35f)));
            discMaterial.mainTexture=puffTexture;
            shadowMaterial=Transparent("Aircraft shadow",new(0,0,0,.35f),puffTexture);shadow=Box("Ground shadow",transform,Vector3.zero,Vector3.one,shadowMaterial,PrimitiveType.Quad);shadow.localRotation=Quaternion.Euler(90,0,0);
        }
        void Terrain()
        {
            const int n=440;const float size=44000;var verts=new Vector3[(n+1)*(n+1)];var uv=new Vector2[verts.Length];var pixels=new Color[verts.Length];var indices=new int[n*n*6];
            for(int j=0;j<=n;j++)for(int i=0;i<=n;i++){int k=j*(n+1)+i;float x=-size/2+i*size/n,z=-5000-size/2+j*size/n,h=Ground(x,z);verts[k]=Render(new Vector3(x,h,z));uv[k]=new(i/(float)n,j/(float)n);float v=Noise(x*.012f,z*.012f),field=Mathf.Floor(Noise(x*.0016f+40,z*.0016f)*5)/5;pixels[k]=h<21.5f?new(.72f,.68f,.5f):h>950?new(.93f,.95f,.97f):h>800?new(.45f,.41f,.37f):h>400?new(.22f+v*.06f,.34f+v*.06f,.2f):new(.36f+field*.34f+v*.05f,.5f+field*.14f+v*.05f,.2f+field*.05f);if(i<n&&j<n){int a=(j*n+i)*6;indices[a]=k;indices[a+1]=k+1;indices[a+2]=k+n+1;indices[a+3]=k+1;indices[a+4]=k+n+2;indices[a+5]=k+n+1;}}
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32,name="Source heightfield"};mesh.vertices=verts;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();owned.Add(mesh);
            var tex=new Texture2D(n+1,n+1,TextureFormat.RGB24,false);tex.SetPixels(pixels);tex.Apply();owned.Add(tex);var mat=Mat("Terrain",Color.white);mat.mainTexture=tex;
            var t=Group("Terrain",transform);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            Box("Water",transform,new(0,20,-5000),new(size,.02f,size),Mat("Water",new(.18f,.43f,.62f)));
        }
        void Forest()
        {
            var random=new RandomSource(12345);float Next()=>random.Next();
            var vertices=new List<Vector3>();var indices=new List<int>();int count=0;
            for(int attempt=0;attempt<120000&&count<3500;attempt++)
            {
                float x=(Next()-.5f)*20000+1000,z=-4500+(Next()-.5f)*22000,h=Ground(x,z);
                if(h<23||h>520||Mathf.Abs(Ground(x+25,z)-h)>9||Mathf.Abs(Ground(x,z+25)-h)>9)continue;
                if(Mathf.Abs(x)<260&&z> -1260&&z<1260||Mathf.Abs(x-2500)<260&&z> -10760&&z< -8240||Mathf.Abs(x-2500)<230&&z> -10700&&z<700)continue;
                if(Next()>(Noise(x*.0012f+9,z*.0012f)>.5f?.95f:.05f))continue;
                float s=.7f+Next()*.9f,sy=s*(.9f+Next()*.4f);Next();Next();Next();int start=vertices.Count;
                vertices.Add(Render(new Vector3(x,h+15*sy,z)));
                for(int j=0;j<7;j++){float a=j*Mathf.PI*2/7;vertices.Add(Render(new Vector3(x+Mathf.Cos(a)*4.2f*s,h,z+Mathf.Sin(a)*4.2f*s)));}
                for(int j=0;j<7;j++)indices.AddRange(new[]{start,start+1+(j+1)%7,start+1+j});
                obstacles.Add((new(x,h+15*sy,z),4*s,"樹木"));count++;
            }
            var mesh=new Mesh{name="Source forest",indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();owned.Add(mesh);
            var forest=Group("Forest",transform);forest.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;forest.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat("Trees",new(.14f,.33f,.13f));
            for(int i=0;i<70;i++){float x=900+(Next()-.5f)*420,z=-700+(Next()-.5f)*420,w=8+Next()*8,d=8+Next()*8,h=4+Next()*6,t=Next();Box("Village house",transform,new(x,Ground(x,z)+h/2,z),new(w,h,d),Mat("House",new(.75f+t*.2f,.7f+t*.15f,.62f+t*.15f)));obstacles.Add((new(x,Ground(x,z)+h,z),Mathf.Max(w,d)/2+1,"房屋"));}
        }
        void Airport(float x,float z)
        {
            var asphalt=Mat("Runway",new(.23f,.24f,.26f));Box("Runway 36/18",transform,new(x,30.08f,z),new(45,.08f,2000),asphalt);
            Box("Apron",transform,new(x-110,30.07f,z+600),new(150,.07f,70),asphalt);Box("Taxiway",transform,new(x-52,30.07f,z+600),new(60,.07f,18),asphalt);
            for(int k=-1;k<=1;k+=2){Box("Edge line",transform,new(x+k*21,30.14f,z),new(.7f,.02f,2000),white);for(int j=0;j<35;j++)Box("Runway light",transform,new(x+k*24,30.3f,z-970+j*1940/34f),new(.7f,.5f,.7f),white);for(int i=0;i<8;i++)Box("Threshold",transform,new(x-18+i*5,30.15f,z+k*950),new(2,.02f,36),white);}
            for(int i=-850;i<900;i+=50)Box("Centerline",transform,new(x,30.15f,z+i),new(1,.02f,28),white);
            for(int side=-1;side<=1;side+=2){RunwayNumber(x,z+side*889,side,side==1?"36":"18");foreach(int lateral in new[]{-1,1})Box("Touchdown aiming point",transform,new(x+lateral*7,30.16f,z+side*507),new(2.8f,.01f,88),white);}
            foreach(var h in new[]{new Vector4(-100,580,34,11),new Vector4(-135,640,28,9),new Vector4(-95,640,26,9)}){Box("Hangar",transform,new(x+h.x,30+h.w/2,z+h.y),new(h.z,h.w,26),white);obstacles.Add((new(x+h.x,30+h.w,z+h.y),h.z/2+1,"機庫"));}
            Cylinder("Tower",transform,new(x-70,38,z+500),2.2f,3,16,white);Cylinder("Tower cab",transform,new(x-70,47.7f,z+500),4.5f,3.2f,3.5f,blue);obstacles.Add((new(x-70,50,z+500),5,"塔台"));
            Cylinder("Windsock pole",transform,new(x+40,33.5f,z+700),.15f,.15f,7,white);var sock=Cylinder("Windsock",transform,new(x+40,37,z+700),0,.8f,4,red);sock.localRotation=Quaternion.Euler(0,0,-90);socks.Add(sock);
        }
        void RunwayNumber(float x,float z,int facing,string number)
        {
            // Seven-segment paint keeps the runway numbers independent of OS fonts.
            int[] masks={0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d,0x07,0x7f,0x6f};
            var centers=new[]{new Vector2(0,-7),new Vector2(3.5f,-3.5f),new Vector2(3.5f,3.5f),new Vector2(0,7),new Vector2(-3.5f,3.5f),new Vector2(-3.5f,-3.5f),Vector2.zero};
            for(int digit=0;digit<2;digit++)for(int segment=0;segment<7;segment++)if((masks[number[digit]-'0']&(1<<segment))!=0){var c=centers[segment];bool horizontal=segment==0||segment==3||segment==6;Box("Runway number",transform,new(x+facing*((digit==0?-5:5)+c.x),30.17f,z+facing*c.y),horizontal?new Vector3(7,.01f,1.2f):new Vector3(1.2f,.01f,7),white);}
        }
        void BuildAircraft()
        {
            Aircraft=Group("Aircraft",transform);Body=Group("Exterior",Aircraft);Cowl=Group("Cockpit cowl",Aircraft);
            Cylinder("Fuselage",Body,new(0,.1f,1.4f),.62f,.2f,7,white,true);Cylinder("Nose",Body,new(0,0,-2.35f),.62f,.62f,1.4f,white,true);
            Box("Cabin glass",Body,new(0,.62f,-.5f),new(1.28f,.75f,2),glass);Box("Blue stripe",Body,new(0,.12f,1.2f),new(1.31f,.12f,6.6f),blue);
            Cylinder("Propeller hub",Body,new(0,0,-3.05f),.28f,.28f,.25f,dark,true);
            Box("High wing",Body,new(0,1.12f,-.3f),new(11,.13f,1.6f),white);Box("Wing stripe",Body,new(0,1.12f,-1.05f),new(11.02f,.04f,.3f),red);
for(int s=-1;s<=1;s+=2){var strut=Box("Wing strut",Body,new(s*2,.15f,-.3f),new(.07f,2,.14f),white);strut.localRotation=Quaternion.Euler(0,0,-s*.5f*Mathf.Rad2Deg);var ail=Group("Aileron",Body);ail.localPosition=Render(new Vector3(s*3.8f,1.12f,.5f));Box("Aileron surface",ail,new(0,0,.2f),new(2.6f,.06f,.4f),white);var flap=Group("Flap",Body);flap.localPosition=Render(new Vector3(s*1.7f,1.12f,.5f));Box("Flap surface",flap,new(0,0,.19f),new(2.4f,.06f,.38f),white);if(s<0){LeftAileron=ail;LeftFlap=flap;}else{RightAileron=ail;RightFlap=flap;}Box("Navigation light",Body,new(s*5.5f,1.12f,-.35f),new(.35f,.14f,.5f),s<0?red:Mat("Green navigation",new(.12f,1,.38f)));Box("Main gear",Body,new(s,-.75f,.2f),new(.1f,1.2f,.2f),dark).localRotation=Quaternion.Euler(0,0,-s*.5f*Mathf.Rad2Deg);Box("Wheel fairing",Body,new(s*1.25f,-1,.25f),new(.26f,.35f,.5f),white);var wheel=Cylinder("Main wheel",Body,new(s*1.25f,-1.23f,.25f),.22f,.22f,.17f,dark);wheel.localRotation=Quaternion.Euler(0,0,90);}
            Box("Nose gear",Body,new(0,-.85f,-1.55f),new(.1f,1,.16f),dark);Cylinder("Nose wheel",Body,new(0,-1.25f,-1.55f),.2f,.2f,.14f,dark).localRotation=Quaternion.Euler(0,0,90);
            Box("Horizontal stabilizer",Body,new(0,.35f,4.1f),new(3.6f,.09f,1),white);Box("Tail fin",Body,new(0,1,4),new(.09f,1.3f,1.2f),white);
            Elevator=Group("Elevator",Body);Elevator.localPosition=Render(new Vector3(0,.35f,4.6f));Box("Elevator surface",Elevator,new(0,0,.27f),new(3.5f,.06f,.55f),white);
            Box("Tail blue stripe",Body,new(0,1.55f,4),new(.1f,.4f,1.2f),blue);
            Rudder=Group("Rudder",Body);Rudder.localPosition=Render(new Vector3(0,1,4.6f));Box("Rudder surface",Rudder,new(0,0,.27f),new(.07f,1.25f,.55f),white);
            Prop=Group("Propeller",Aircraft);Prop.localPosition=Render(new Vector3(0,0,-3.25f));blade=Box("Blade",Prop,Vector3.zero,new(.14f,2,.035f),dark);Cylinder("Spinner",Prop,new(0,0,-.2f),0,.2f,.45f,white,true);discMaterial=Transparent("Propeller blur",new(.53f,.53f,.53f,0));disc=Box("Propeller disk",Prop,new(0,0,.02f),new(2,2,1),discMaterial,PrimitiveType.Quad);
            Box("Dashboard",Cowl,new(0,.28f,-1.15f),new(1.3f,.1f,1.2f),dark);Cylinder("Visible engine cowl",Cowl,new(0,-.05f,-2.2f),.5f,.62f,1.7f,white,true).localScale=new(1,.8f,1);Cowl.gameObject.SetActive(false);
        }
        public string Collision(Vector3 point){if(point.y-Ground(point.x,point.z)>60)return null;foreach(var o in obstacles)if(Mathf.Abs(point.x-o.center.x)<o.radius&&Mathf.Abs(point.z-o.center.z)<o.radius&&point.y<o.center.y)return o.name;return null;}
        public void Animate(SourceFlightPhysics s,float dt,bool cockpit)
        {
            Aircraft.SetLocalPositionAndRotation(Render(s.p),Render(s.q));Body.gameObject.SetActive(!cockpit);Cowl.gameObject.SetActive(cockpit);
            float rpm=s.engineOut?0:700+2000*s.thr,rpmRad=rpm*Mathf.PI/30;
            Prop.Rotate(0,0,rpm*6*dt);blade.gameObject.SetActive(rpmRad<150);discMaterial.color=new(.53f,.53f,.53f,Mathf.Clamp01(rpmRad/280)*.28f);
            foreach(var sock in socks)sock.localRotation=Quaternion.Euler(0,80,-90);
            float ground=Ground(s.p.x,s.p.z),height=Mathf.Max(0,s.p.y-ground),size=3.2f+height*.012f;shadow.localPosition=Render(new Vector3(s.p.x,ground+.25f,s.p.z));shadow.localRotation=Quaternion.Euler(90,s.hdg*Mathf.Rad2Deg,0);shadow.localScale=new(size*3.8f,size*1.8f,1);shadowMaterial.color=new(0,0,0,Clamp(.4f-height/1800,.05f,.4f));LeftAileron.localRotation=Quaternion.Euler(-s.aileron*.35f*Mathf.Rad2Deg,0,0);RightAileron.localRotation=Quaternion.Inverse(LeftAileron.localRotation);Elevator.localRotation=Quaternion.Euler(s.elevator*.4f*Mathf.Rad2Deg,0,0);Rudder.localRotation=Quaternion.Euler(0,-s.rudder*.4f*Mathf.Rad2Deg,0);LeftFlap.localRotation=RightFlap.localRotation=Quaternion.Euler(-s.flap*.65f*Mathf.Rad2Deg,0,0);
        }
        void OnDestroy(){foreach(var o in owned)if(o!=null)Destroy(o);}
    }
}
