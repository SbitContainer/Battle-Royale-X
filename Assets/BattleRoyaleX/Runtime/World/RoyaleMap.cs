using System.Collections.Generic;
using UnityEngine;

namespace BattleRoyaleX
{
    // Nine regions, each containing nine 30 m modules. Meshes and item definitions are shared by all instances.
    public sealed class RoyaleMap : MonoBehaviour
    {
        public const int Count = 81;
        public const float Width = 270;
        public const float RefillSeconds = 60;
        public const int LootCount = Count*4;
        readonly Transform[] tiles = new Transform[Count];
        readonly List<(Vector3 point, float due)> respawns = new List<(Vector3,float)>();
        readonly Dictionary<(int,int,Element),ItemDefinition> items = new Dictionary<(int,int,Element),ItemDefinition>();
        static readonly string[] names = {"Jardim","Santuário","Ruínas"};
        readonly Material[] floors = new Material[3];
        readonly List<Mesh> geometry = new List<Mesh>();
        readonly List<WorldPickup> drops = new List<WorldPickup>();
        readonly List<ItemDefinition> supplies = new List<ItemDefinition>();
        static readonly int[] styles = {0,1,2,2,0,1,1,2,0};
        static readonly Vector3[] sockets = {
            new Vector3(-9,0,-4), new Vector3(9,0,4), new Vector3(4,0,-9),
            new Vector3(-4,0,9), new Vector3(4,0,0), new Vector3(-11,0,8),
            new Vector3(12,0,-7), new Vector3(-4,0,-6), new Vector3(12,0,6), new Vector3(-11,0,-6)
        };
        Material stone;
        RoyaleMatch match;
        static readonly int[] feet = {
            Shader.PropertyToID("_Foot0"), Shader.PropertyToID("_Foot1"),
            Shader.PropertyToID("_Foot2"), Shader.PropertyToID("_Foot3")
        };
        static readonly int[] strides = { 1, 5, 7, 2 };
        bool warning;
        float changeAt;
        int zoneIndex;
        public int Layout { get; private set; } = -1;
        public const float Radius = 8;
        public const float Period = 32;
        public Vector3 Zone { get; private set; }
        public float Remaining => Mathf.Max(0, changeAt-Time.time);
        public Transform Tile(int index) => tiles[index];

        public void Build()
        {
            match=GetComponent<RoyaleMatch>();
            GetComponent<AirdropManager>().enabled = false;
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.parent == transform && (child.name=="Limite da arena" ||
                    child.name=="Santuário Prismático" || child.name=="Ruínas de Ressonância" ||
                    child.name=="Jardim Arcano")) child.gameObject.SetActive(false);
            foreach (var box in FindObjectsByType<BoxCollider>())
                if (box.name=="Arena_Obstacle") box.gameObject.SetActive(false);
            foreach (var arc in FindObjectsByType<ArcaneDemoObject>()) arc.gameObject.SetActive(false);
            foreach (var item in FindObjectsByType<WorldPickup>()) item.gameObject.SetActive(false);
            foreach (var group in FindObjectsByType<ChoicePickupGroup>()) group.gameObject.SetActive(false);
            GameObject.Find("Arena_Visuals")?.SetActive(false);
            var ground=GameObject.Find("Arena_Ground_45x45");
            ground.GetComponent<Renderer>().enabled=false;
            ground.transform.localScale=new Vector3(27,1,27);
            foreach (var item in GetComponent<AirdropManager>().itemPool)
                if(item && !WorldPickup.IsPotion(item) && item.kind!=ItemKind.Variation && item.kind!=ItemKind.BackpackUpgrade) supplies.Add(item);
            stone=new Material(Resources.Load<Shader>("ArcaneMasonry"));
            var region = new Mesh[3];
            var rim = new Mesh[3];
            for (int s=0;s<3;s++)
            {
                floors[s]=new Material(Resources.Load<Shader>("ArenaStone"));
                floors[s].SetFloat("_District",s);
                region[s]=new ArenaMasonry(s).BuildDistrict(true);
                rim[s]=new ArenaMasonry(s).BuildRim();
                geometry.Add(region[s]); geometry.Add(rim[s]);
            }
            for (int side=0;side<4;side++)
            {
                var rotation=Quaternion.Euler(0,side*90,0);
                for(int n=-1;n<=1;n++)
                {
                    var boundary=Piece(transform,"Limite BR",rim[side%3],stone);
                    boundary.localPosition=rotation*new Vector3(n*90,0,90);
                    boundary.localRotation=rotation;
                    Block(boundary,new Vector3(0,2,45.5f),new Vector3(92,6,1));
                }
            }
            for (int i=0;i<Count;i++)
            {
                int style=styles[(i+i/9)%9];
                var tile=tiles[i]=Piece(transform,names[style],region[style],stone);
                var slab=Piece(tile,"Piso",ground.GetComponent<MeshFilter>().sharedMesh,floors[style]);
                slab.localScale=new Vector3(3,1,3);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    Block(tile,new Vector3(8*sign,2,-4*sign),new Vector3(3.95f,4,2.3f));
                    Block(tile,new Vector3(5*sign,2,11*sign),new Vector3(style==0?1.3f:4.8f,4,1.4f));
                }
                PlaceTerrain(tile,8,ArcaneDemoKind.ReactiveBush);
                PlaceTerrain(tile,9,ArcaneDemoKind.ReactiveBush);
                for (int n=0;n<6;n++) PlaceTerrain(tile,n,(ArcaneDemoKind)n);
                PlaceTerrain(tile,6,style==0 ? ArcaneDemoKind.ReactiveBush :
                    style==1 ? ArcaneDemoKind.PrismaticWall : ArcaneDemoKind.FragmentCrystal);
                PlaceTerrain(tile,7,style==0 ? ArcaneDemoKind.SpeedRune :
                    style==1 ? ArcaneDemoKind.PhaseWall : ArcaneDemoKind.AmplificationBarrier);
            }
        }

        static Transform Piece(Transform root,string name,Mesh mesh,Material material)
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(root,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj.transform;
        }

        static void Block(Transform root,Vector3 center,Vector3 size)
        {
            var block=root.gameObject.AddComponent<BoxCollider>();
            block.center=center; block.size=size;
        }

        static void PlaceTerrain(Transform tile,int n,ArcaneDemoKind kind)
        {
            Vector3 scale = kind switch {
                ArcaneDemoKind.ReactiveBush => new Vector3(3,2,3),
                ArcaneDemoKind.PhaseWall => new Vector3(.37f,1.3f,4.5f),
                ArcaneDemoKind.PrismaticWall => new Vector3(.37f,2.65f,4.5f),
                ArcaneDemoKind.SpeedRune => new Vector3(3,.12f,3),
                ArcaneDemoKind.FragmentCrystal => Vector3.one*1.6f,
                _ => new Vector3(4.5f,2.65f,.37f)
            };
            var prop=ArcaneDemoObject.Create("BR_"+kind,kind,sockets[n]+Vector3.up*
                (kind==ArcaneDemoKind.SpeedRune?.08f:kind==ArcaneDemoKind.FragmentCrystal?1:scale.y*.5f),scale,true);
            prop.transform.SetParent(tile,false);
            if(kind==ArcaneDemoKind.PrismaticWall)
                Block(tile, new Vector3(sockets[n].x,2,sockets[n].z), new Vector3(.3f,4,scale.z));
        }

        internal ItemDefinition Item(int type, Element element, int hero=-1)
        {
            var key=(type,hero,element);
            if(items.TryGetValue(key,out var existing)) return existing;
            var item=ScriptableObject.CreateInstance<ItemDefinition>();
            items.Add(key,item);
            item.itemId="BR_"+type+"_"+hero+"_"+element;
            item.element=element;
            item.kind= type==6 ? ItemKind.Weapon : type==7 ? ItemKind.Armor : ItemKind.Variation;
            string label=type==6 ? "Arma" : type==7 ? "Armadura" : "S"+(1+type/2)+(type%2==0?" B":" C");
            if(hero>=0)
            {
                var def=GetComponent<PrototypeLabController>().DefinitionFor((CharacterClass)hero);
                item.variationAbility=def.GetVariant((AbilitySlot)(1+type/2),1+type%2);
                label=item.variationAbility.displayName;
            }
            item.displayName=label+" • "+ElementSet.Label(element);
            return item;
        }

        public void ArrangeNext()
        {
            Layout=(Layout+1)%4;
            respawns.Clear();
            foreach (var drop in drops) if(drop) { drop.gameObject.SetActive(false); Destroy(drop.gameObject); }
            drops.Clear();
            for (int i=0;i<Count;i++)
            {
                int region=i/9, socket=(i*strides[Layout]+Layout*2+region)%9;
                var center=new Vector3(region%3-1,0,1-region/3)*90;
                var tile=tiles[i];
                tile.SetPositionAndRotation(center+new Vector3(socket%3-1,0,1-socket/3)*30,
                    Quaternion.Euler(0,90*((i+Layout)%4),0));
                foreach(var arc in tile.GetComponentsInChildren<ArcaneDemoObject>()) arc.ResetForMatch();
                int seed=i+Layout;
                Spawn(tile.TransformPoint(new Vector3(3.5f,.25f,7.8f)),seed%4);
                Spawn(tile.TransformPoint(new Vector3(-2.9f,.25f,-8.4f)),8+seed);
                Spawn(tile.TransformPoint(new Vector3(11,.25f,2.8f)),4+seed%2,seed/2%4);
                Spawn(tile.TransformPoint(new Vector3(-5,.25f,2)),6+(seed+region)%2);
            }
            Physics.SyncTransforms();
            zoneIndex=0;
            SetZone();
        }

        WorldPickup Spawn(Vector3 position,int type,int hero=-1,bool renewable=true)
        {
            var obj=new GameObject("BR_Loot");
            obj.transform.SetParent(transform,false);
            obj.transform.position=position;
            var sphere=obj.AddComponent<SphereCollider>();
            sphere.radius=1.25f; sphere.center=Vector3.up*.55f;
            var pickup=obj.AddComponent<WorldPickup>();
            if(type>=8 && supplies.Count>0) pickup.item=supplies[(type-8)%supplies.Count];
            else
            {
                if(type>=8) type=6;
                pickup.item=Item(type,(Element)Random.Range(1,5),hero);
                if(type<4) { pickup.adaptiveMap=this; pickup.adaptiveIndex=type; }
            }
            if(renewable) pickup.refill=this;
            drops.Add(pickup);
            return pickup;
        }

        internal void Collected(WorldPickup pickup)
        {
            if (drops.Remove(pickup))
                respawns.Add((pickup.transform.position,Time.time+RefillSeconds));
        }

        internal void Refill(float now)
        {
            for(int i=respawns.Count-1;i>=0;i--)
            {
                var entry=respawns[i];
                if(now<entry.due) continue;
                respawns.RemoveAt(i);
                int type=Random.Range(0,8+supplies.Count);
                Spawn(entry.point,type,type==4||type==5?Random.Range(0,4):-1);
            }
        }

        public void TryCombatDrop(Vector3 point)
        {
            point.y=0;
            if (!GrantsDrop(point, Random.value)) return;
            drops.RemoveAll(p=>!p);
            if (drops.Count+respawns.Count>=LootCount+8) return;
            Spawn(point+Vector3.up*.25f,Random.Range(0,4),-1,false);
        }

        internal bool GrantsDrop(Vector3 ground, float roll) =>
            (ground-Zone).sqrMagnitude <= Radius*Radius && roll < .5f;

        void SetZone()
        {
            Zone = zoneIndex%2==0 ? Vector3.zero :
                Quaternion.Euler(0,(Layout+zoneIndex/2)*90,0)*Vector3.forward*90;
            changeAt=Time.time+Period;
            warning=false;
            PaintZone(0);
        }

        void PaintZone(float warn)
        {
            foreach(var floor in floors) floor.SetVector("_RoyaleZone",new Vector4(Zone.x,Zone.z,Radius,warn));
        }

        void Update()
        {
            Refill(Time.time);
            if (Remaining<=0) { zoneIndex++; SetZone(); }
            else if(!warning && Remaining<5) { warning=true; PaintZone(1); }
        }

        void LateUpdate()
        {
            // Four inexpensive contact shadows on the floor. Respect stealth and occlusion.
            if (!match || !match.Human) return;
            for(int i=0;i<4;i++)
            {
                var actor=match.Actor(i);
                var p=actor.transform.position;
                var viewer=match.Human;
                bool hidden=actor.Health.IsDead || actor!=viewer && (actor.Abilities.IsExecutionHidden ||
                    SmokeField.BlocksSight(viewer.transform.position,p));
                var mark=new Vector4(p.x,p.z,hidden?0:1,0);
                foreach(var floor in floors) floor.SetVector(feet[i],mark);
            }
        }

        void OnDestroy()
        {
            foreach(var obj in geometry) Destroy(obj);
            foreach(var mat in floors) if(mat) Destroy(mat);
            foreach(var item in items.Values) if(item) Destroy(item);
            if(stone) Destroy(stone);
        }
    }
}
