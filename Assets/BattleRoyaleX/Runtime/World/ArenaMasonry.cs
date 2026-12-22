using System.Collections.Generic;
using UnityEngine;

namespace BattleRoyaleX
{
    // A quadrant has two cover sockets. Bake the stonework, vegetation and jewels together.
    internal sealed class ArenaMasonry
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> indices = new List<int>();
        readonly List<Color> paint = new List<Color>();
        readonly List<Vector2> motion = new List<Vector2>();
        readonly System.Random rng;
        readonly Color stone, gem;
        static readonly Color Bronze = new Color(.48f,.255f,.083f);
        static readonly Color Shadow = new Color(.019f,.031f,.047f);
        static readonly Vector3 Up = Vector3.up;
        readonly int style;

        internal ArenaMasonry(int style)
        {
            this.style = style;
            rng = new System.Random(320 + style);
            stone = new [] {new Color(.14f,.21f,.21f), new Color(.195f,.19f,.28f), new Color(.26f,.192f,.16f)}[style];
            gem = new [] {new Color(.07f,.72f,.54f), new Color(.38f,.36f,.95f), new Color(1f,.42f,.073f)}[style];
        }

        float Range(float low, float high) => Mathf.Lerp(low,high,(float)rng.NextDouble());
        static Vector3 Ray(float angle) => new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));

        void Triangle(Vector3 a, Vector3 b, Vector3 c, Color col, float shine = 0, float wind = 0)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            for (int i=0; i<3; ++i)
            {
                indices.Add(n+i);
                paint.Add(col);
                motion.Add(new Vector2(i==2 ? wind : 0, shine));
            }
        }

        // Tapered, capped polygon with elliptical footprint.
        void Tier(Vector3 p,float x,float z,float h,float taper,Color col,int sides=8,float shine=0)
        {
            Vector3 top=p+Up*h;
            for(int i=0; i<sides; i++)
            {
                var a=Vector3.Scale(Ray(2*Mathf.PI*i/sides),new Vector3(x,0,z));
                var b=Vector3.Scale(Ray(2*Mathf.PI*(i+1)/sides),new Vector3(x,0,z));
                Triangle(p+a,top+a*taper,p+b,col,shine);
                if(taper<=0) continue;
                Triangle(p+b,top+a*taper,top+b*taper,col,shine);
                Triangle(top,top+b*taper,top+a*taper,col*1.08f,shine);
            }
        }

        void Plinth(Vector3 p, float h)
        {
            Tier(p,.78f,.78f,.29f,.88f,stone*.78f);
            Tier(p+Up*.29f,.59f,.59f,h-.49f,.81f,stone);
            Tier(p+Up*.36f,.62f,.62f,.08f,1,Bronze);
            Tier(p+Up*(h-.31f),.51f,.51f,.15f,1.28f,Bronze);
            Tier(p+Up*(h-.16f),.71f,.71f,.16f,1,stone);
            Tier(p+Up*h,.46f,.46f,.11f,.8f,Shadow);
            Tier(p+Up*(h+.11f),.19f,.19f,.29f,1.6f,gem*.64f,6,.34f);
            Tier(p+Up*(h+.4f),.304f,.304f,style==1 ? .94f : .46f,0,gem,6,.51f);
        }

        void Fern(Vector3 p, float size)
        {
            for(int i=0; i<11; ++i)
            {
                var axis=Ray(i*2.4f);
                var tip=p+(axis*Range(.25f,.8f)+Up*Range(.16f,.88f))*size;
                var mid=(tip+p)*.5f+Up*.13f*size;
                var side=Vector3.Cross(Up,axis)*.12f*size;
                Color green=Color.Lerp(new Color(.014f,.083f,.052f),new Color(.084f,.32f,.19f),Range(0,1));
                Triangle(p,mid+side,tip,green,0,.07f*size);
                Triangle(p,mid-side,tip,green*.74f,0,.07f*size);
            }
        }

        void Arch(Vector3 center,float radius,float thickness,Color col)
        {
            // Radial voussoirs sit in the vertical plane of the wall.
            Vector3 Point(float a,float r,float z) =>
                center + new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
            for(int i=0;i<13;i++)
            {
                float start=i*Mathf.PI/13f+.006f,end=(i+1)*Mathf.PI/13f-.006f;
                float outer=radius+thickness*(i==6 ? 1.45f:1);
                var color=i==6 ? Bronze : col*(i%2==0 ? .89f:1.06f);
                var a=Point(start,radius,-thickness);
                var b=Point(end,radius,-thickness);
                var c=Point(end,outer,-thickness);
                var d=Point(start,outer,-thickness);
                var span=Vector3.forward*thickness*2;
                Triangle(a,b,c,color); Triangle(a,c,d,color);
                Triangle(a+span,c+span,b+span,color); Triangle(a+span,d+span,c+span,color);
                Triangle(d,c,c+span,color); Triangle(d,c+span,d+span,color);
                Triangle(a,a+span,b,color); Triangle(b,a+span,b+span,color);
            }
        }

        void Landmark(Vector3 p)
        {
            if(style==0)
            {
                // Layered canopies beyond the playable edge.
                float h=Range(2.4f,3.6f);
                Tier(p,.47f,.45f,h,.55f,new Color(.13f,.077f,.053f),7);
                for(int i=0;i<8;i++)
                {
                    float size=Range(.84f,1.39f);
                    var twig=p+Ray(i*2.4f)*Range(.48f,1.6f)+Up*(h-.87f+i*.21f);
                    var green=Color.Lerp(new Color(.017f,.098f,.09f),new Color(.12f,.32f,.17f),i/8f);
                    Tier(twig,size,size*.82f,.73f,.56f,green,7);
                    Tier(twig-Up*.54f,size*.41f,size*.34f,.54f,2.44f,green*.67f,7);
                }
            }
            else if(style==1)
            {
                Plinth(p+Vector3.right*1.82f,3.1f);
                Plinth(p-Vector3.right*1.82f,3.1f);
                Arch(p+Up*2.75f,1.51f,.39f,stone);
                Arch(p+Up*2.75f,1.36f,.072f,gem);
                Tier(p+Up*2.23f,.045f,.045f,.72f,8,gem,5,.32f);
                Tier(p+Up*2.95f,.36f,.36f,.81f,0,gem,5,.43f);
            }
            else
            {
                for(int i=0;i<3;i++)
                {
                    var foot=p+Vector3.right*1.76f*(i-1);
                    int count=i==0 ? 7 : i==1 ? 3 : 5;
                    Tier(foot,.94f,.94f,.52f,.82f,stone);
                    for(int j=0;j<count;j++)
                        Tier(foot+Up*(.52f+j*.56f),.64f,.64f,.55f,.98f,stone*Range(.68f,1.1f),10);
                    Tier(foot+Up*(.52f+count*.56f),.66f,.66f,.19f,1.22f,Bronze);
                }
            }
        }

        void Cover(Vector3 center, float half, float h)
        {
            Tier(center+Up*.012f,half+.9f,1.67f,.003f,1,Shadow,12);
            Tier(center,half*1.13f,1.32f,.21f,1,stone*.59f);
            Tier(center+Up*.21f,half*1.07f,1.12f,h-.5f,.98f,stone,12);
            Tier(center+Up*(h-.34f),half*1.06f,1.14f,.09f,1,Bronze,12);
            Tier(center+Up*(h-.25f),half*1.08f,1.22f,.25f,.92f,stone*1.16f,12);
            Tier(center+Up*h,half*.64f,.65f,.04f,1,Shadow);
            Tier(center+Up*(h+.04f),half*.54f,.06f,.04f,1,gem,6,.25f);
            if(style==1)
            {
                Arch(center+Up*(h-.29f),half-.76f,.15f,stone);
                Tier(center+Up*(h+.07f),.23f,.23f,.87f,0,gem,6,.43f);
            }
            if(style==0)
                for(int i=-2;i<=2;i++) Fern(center+Up*h+Vector3.right*i*.46f,.9f);
            if(style==2)
                for(int i=-2;i<=2;i++)
                    Tier(center+Up*h+Vector3.right*i*.51f,.34f,.39f,i%2==0?.6f:.21f,.86f,stone,5);
            for(int side=-1; side<=1; side+=2)
            {
                Plinth(center+Vector3.right*(half-.49f)*side,h+.15f);
                for(int i=0;i<8;i++)
                {
                    var p=center+new Vector3(Range(-half,half),0,side*Range(.83f,1.2f));
                    float s=Range(.1f,.36f);
                    Tier(p,s,s*.81f,s,.59f,stone*Range(.52f,.94f),5);
                    if(style==0 || i%4==0) Fern(p,Range(.47f,1.19f));
                }
            }
        }

        internal Mesh BuildDistrict(bool royale=false)
        {
            if (royale)
            {
                for(int side=-1;side<=1;side+=2)
                for(int tuft=0;tuft<24;tuft++)
                {
                    var foot=new Vector3(Range(5.8f,10.1f),0,Range(-5.55f,-2.52f))*side;
                    if(tuft%4==0) Tier(foot,.37f,.31f,Range(.24f,.53f),.57f,stone*.82f,6);
                    Fern(foot,Range(.52f,1.18f));
                }
            }
            // Keep the cardinal and diagonal approaches clear, even after quarter turns.
            Cover(new Vector3(-8,0,4),1.8f,1.5f);
            Cover(new Vector3(8,0,-4),1.8f,1.5f);
            Landmark(new Vector3(5,0,11));
            Landmark(new Vector3(-5,0,-11));
            for (int i=0;i<14;i++)
            {
                var p=new Vector3(Range(2,8),0,Range(11.9f,13.3f)) * (i%2==0 ? 1 : -1);
                if(style==0) Fern(p,Range(.65f,1.58f));
                else if(style==1) Tier(p,.26f,.26f,Range(.41f,1.1f),0,gem*.68f,5,.22f);
                else Tier(p,.42f,.42f,Range(.25f,.59f),.72f,stone*.74f,6);
            }
            return Finish();
        }

        internal Mesh BuildRim()
        {
            for(int i=-15;i<=15;i++)
            {
                var p=new Vector3(i*3,0,45);
                Tier(p,2,.75f,.52f,.92f,stone);
                Tier(p+Up*.52f,1.62f,.49f,.085f,1,Bronze);
                if(i%3==0) Plinth(p,1.71f);
                else Fern(p,1.12f);
                var rock=p+Vector3.forward*Range(1.8f,3.8f)-Up*2.7f;
                Tier(rock,Range(2.1f,3.4f),3.6f,Range(2.4f,4.5f),.42f,stone*.45f,7);
            }
            for(int i=-2;i<=2;i++) Landmark(new Vector3(i*18,0,46.4f));
            return Finish();
        }

        internal Mesh Build()
        {
            Cover(new Vector3(9,0,9),2,2);
            Cover(new Vector3(0,0,18),2.5f,1.5f);
            for(int i=0;i<15;i++)
            {
                var p=new Vector3(i*3-21,0,22.48f);
                Tier(p,2.08f,.61f,.32f,.9f,stone*.75f);
                Tier(p+Up*(.32f+i*.0008f),1.61f,.42f,.044f,1,Bronze);
                if(i%3==1) Plinth(p,1.32f);
                else Fern(p,.79f);
            }
            for(int i=0;i<26;i++)
            {
                var p=new Vector3(Range(-21,21),-1.3f,Range(23.5f,27));
                float s=Range(.7f,2.35f);
                Tier(p,s,s*.86f,Range(1,3.5f),.47f,stone*.45f,6);
            }
            for(int i=0;i<22;i++)
            {
                var p=new Vector3(Range(6,20),0,Range(19.9f,21.6f));
                float s=Range(.26f,.92f);
                if(style==0) Fern(p,s*2);
                else if(style==1) Tier(p,s*.46f,s*.46f,s*2.6f,0,gem*.52f,5,.19f);
                else Tier(p,s,s,s*1.22f,.73f,stone*.87f,5);
            }
            Landmark(new Vector3(10,0,23.8f));
            Landmark(new Vector3(17,0,23.8f));
            return Finish();
        }

        Mesh Finish()
        {
            var mesh=new Mesh { name="Arcane district "+style };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices,0);
            mesh.SetColors(paint);
            mesh.SetUVs(0,motion);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
