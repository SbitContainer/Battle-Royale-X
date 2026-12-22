using System.Collections.Generic;
using UnityEngine;

namespace BattleRoyaleX
{
    // Nine sockets of 30 m. Meshes and item definitions are shared by all instances.
    public sealed class RoyaleMap : MonoBehaviour
    {
        readonly Transform[] tiles = new Transform[9];
        readonly Material[] floors = new Material[3];
        readonly List<Mesh> geometry = new List<Mesh>();
        readonly List<WorldPickup> drops = new List<WorldPickup>();
        readonly ItemDefinition[,] variations = new ItemDefinition[4,6];
        readonly ItemDefinition[] universal = new ItemDefinition[4];
        readonly List<ItemDefinition> supplies = new List<ItemDefinition>();
        static readonly int[] styles = {0,1,2,2,0,1,1,2,0};
        static readonly Vector3[] sockets = {
            new Vector3(-9,0,-4), new Vector3(9,0,4), new Vector3(4,0,-9),
            new Vector3(-4,0,9), new Vector3(4,0,0), new Vector3(-11,0,8),
            new Vector3(11,0,-8), new Vector3(-4,0,-6)
        };
        Material stone;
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
            ground.transform.localScale=new Vector3(9,1,9);
            PrepareItems();
            stone=new Material(Resources.Load<Shader>("ArcaneMasonry"));
            var region = new Mesh[3];
            var rim = new Mesh[3];
            for (int s=0;s<3;s++)
            {
                floors[s]=new Material(Resources.Load<Shader>("ArenaStone"));
                floors[s].SetFloat("_District",s);
                region[s]=new ArenaMasonry(s).BuildDistrict();
                rim[s]=new ArenaMasonry(s).BuildRim();
                geometry.Add(region[s]); geometry.Add(rim[s]);
            }
            for (int side=0;side<4;side++)
            {
                var boundary=Piece(transform,"Limite BR",rim[side%3],stone);
                boundary.localRotation=Quaternion.Euler(0,side*90,0);
                Block(boundary,new Vector3(0,2,45.5f),new Vector3(92,6,1));
            }
            for (int i=0;i<9;i++)
            {
                int style=styles[i];
                var tile=tiles[i]=Piece(transform,new[]{"Jardim","Santuário","Ruínas"}[style],region[style],stone);
                var slab=Piece(tile,"Piso",ground.GetComponent<MeshFilter>().sharedMesh,floors[style]);
                slab.localScale=new Vector3(3,1,3);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    Block(tile,new Vector3(8*sign,.75f,-4*sign),new Vector3(3.6f,1.5f,2));
                    Block(tile,new Vector3(5*sign,1,11*sign),new Vector3(style==0?1.3f:4.6f,2,1.4f));
                }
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
                ArcaneDemoKind.SpeedRune => new Vector3(3,.12f,3),
                ArcaneDemoKind.FragmentCrystal => Vector3.one*1.6f,
                _ => new Vector3(4.5f,2.65f,.37f)
            };
            var prop=ArcaneDemoObject.Create("BR_"+kind,kind,sockets[n]+Vector3.up*
                (kind==ArcaneDemoKind.SpeedRune?.08f:kind==ArcaneDemoKind.FragmentCrystal?1:scale.y*.5f),scale,true);
            prop.transform.SetParent(tile,false);
        }

        void PrepareItems()
        {
            var lab=GetComponent<PrototypeLabController>();
            foreach (var item in GetComponent<AirdropManager>().itemPool)
                if(item && item.kind!=ItemKind.Variation && item.kind!=ItemKind.BackpackUpgrade) supplies.Add(item);
            for (int v=0;v<6;v++)
            {
                int slot=1+v/2, index=1+v%2;
                if (v<4)
                {
                    var rune=universal[v]=ScriptableObject.CreateInstance<ItemDefinition>();
                    rune.kind=ItemKind.Variation;
                    rune.displayName="Skill "+slot+(index==1?" B":" C");
                    rune.itemId="BR_Rune_"+v;
                }
                for (int hero=0;hero<4;hero++)
                {
                    var item=variations[hero,v]=ScriptableObject.CreateInstance<ItemDefinition>();
                    item.variationAbility=lab.DefinitionFor((CharacterClass)hero).GetVariant((AbilitySlot)slot,index);
                    item.kind=ItemKind.Variation;
                    item.displayName=item.variationAbility.displayName;
                    item.itemId="BR_"+item.variationAbility.abilityId;
                }
            }
        }

        public ItemDefinition Resolve(CharacterClass role,int index) => variations[(int)role,index];

        public void ArrangeNext()
        {
            Layout=(Layout+1)%4;
            foreach (var drop in drops) if(drop) { drop.gameObject.SetActive(false); Destroy(drop.gameObject); }
            drops.Clear();
            for (int i=0;i<9;i++)
            {
                int socket=(i*strides[Layout]+Layout*2)%9;
                var tile=tiles[i];
                tile.SetPositionAndRotation(new Vector3(socket%3-1,0,1-socket/3)*30,
                    Quaternion.Euler(0,90*((i+Layout)%4),0));
                foreach(var arc in tile.GetComponentsInChildren<ArcaneDemoObject>()) arc.ResetForMatch();
                Spawn(tile.TransformPoint(new Vector3(3.5f,.25f,7.8f)),(i+Layout)%4);
                if (supplies.Count>0) Spawn(tile.TransformPoint(new Vector3(-2.9f,.25f,-8.4f)),-1,supplies[(i+Layout)%supplies.Count]);
                if (i<8) Spawn(tile.TransformPoint(new Vector3(11,.25f,2.8f)),-1,variations[i/2,4+i%2]);
            }
            Physics.SyncTransforms();
            zoneIndex=0;
            SetZone();
        }

        WorldPickup Spawn(Vector3 position,int rune,ItemDefinition supply=null)
        {
            var obj=new GameObject("BR_Loot");
            obj.transform.SetParent(transform,false);
            obj.transform.position=position;
            var sphere=obj.AddComponent<SphereCollider>();
            sphere.radius=1.25f; sphere.center=Vector3.up*.55f;
            var pickup=obj.AddComponent<WorldPickup>();
            pickup.item=rune>=0 ? universal[rune] : supply;
            if (rune>=0) { pickup.adaptiveMap=this; pickup.adaptiveIndex=rune; }
            drops.Add(pickup);
            return pickup;
        }

        public void TryCombatDrop(Vector3 point)
        {
            point.y=0;
            if (!GrantsDrop(point, Random.value)) return;
            drops.RemoveAll(p=>!p);
            if (drops.Count>=34) return;
            Spawn(point+Vector3.up*.25f,Random.Range(0,4));
        }

        internal bool GrantsDrop(Vector3 ground, float roll) =>
            (ground-Zone).sqrMagnitude <= Radius*Radius && roll < .5f;

        void SetZone()
        {
            Zone = zoneIndex%2==0 ? Vector3.zero :
                Quaternion.Euler(0,(Layout+zoneIndex/2)*90,0)*Vector3.forward*30;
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
            if (Remaining<=0) { zoneIndex++; SetZone(); }
            else if(!warning && Remaining<5) { warning=true; PaintZone(1); }
        }

        void OnDestroy()
        {
            foreach(var obj in geometry) Destroy(obj);
            foreach(var mat in floors) if(mat) Destroy(mat);
            foreach(var item in universal) if(item) Destroy(item);
            foreach(var item in variations) if(item) Destroy(item);
            if(stone) Destroy(stone);
        }
    }
}
