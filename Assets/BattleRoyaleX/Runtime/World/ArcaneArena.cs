using System.Collections.Generic;
using UnityEngine;

namespace BattleRoyaleX
{
    // Four compatible quarter-turn sockets. Diagonal sectors carry their loot and vegetation.
    // The four gates on the axes rotate separately, keeping both flanks open.
    public sealed class ArcaneArena : MonoBehaviour
    {
        struct Anchor
        {
            public Transform target;
            public Vector3 position;
            public Quaternion rotation;
            public int sector;
        }

        readonly List<Anchor> anchors = new List<Anchor>();
        readonly Mesh[] modules = new Mesh[3];
        static readonly int[][] Layouts = {
            new [] {0,1,2,3}, new [] {1,3,0,2}, new [] {3,2,1,0}, new [] {2,0,3,1}
        };
        PrototypeCombatLabController lab;
        Material floor, masonry;
        public int Layout { get; private set; }
        public int DistrictCount { get; private set; }
        public const float ArrivalSeconds = 1.25f;

        void Start()
        {
            lab=GetComponent<PrototypeCombatLabController>();
            GameObject ground=GameObject.Find("Arena_Ground_45x45");
            if(!ground || !lab) { enabled=false; return; }
            var slate=Resources.Load<Shader>("ArenaStone");
            var walls=Resources.Load<Shader>("ArcaneMasonry");
            if(slate && slate.isSupported)
            {
                floor=new Material(slate);
                ground.GetComponent<Renderer>().sharedMaterial=floor;
            }
            foreach(var prop in FindObjectsByType<ArcaneDemoObject>()) Remember(prop.transform);
            foreach(var item in FindObjectsByType<WorldPickup>())
                if(item.name.StartsWith("Pickup_")) Remember(item.transform);
            if(!walls || !walls.isSupported) return;
            masonry=new Material(walls);
            string[] names={"Santuário Prismático","Ruínas de Ressonância","Jardim Arcano","Jardim Arcano"};
            int[] styles={1,2,0,0};
            for(int i=0;i<4;i++)
            {
                var sector=new GameObject(names[i],typeof(MeshFilter),typeof(MeshRenderer));
                sector.transform.SetParent(transform,false);
                sector.transform.SetPositionAndRotation(Vector3.zero,Turn(i));
                var style=styles[i];
                if(!modules[style]) modules[style]=new ArenaMasonry(style).Build();
                sector.GetComponent<MeshFilter>().sharedMesh=modules[style];
                var renderer=sector.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=masonry;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                Remember(sector.transform,i);
                DistrictCount++;
                var edge=new GameObject("Limite da arena",typeof(BoxCollider));
                edge.transform.SetParent(transform,false);
                edge.transform.SetPositionAndRotation(Turn(i)*new Vector3(0,2,23),Turn(i));
                edge.GetComponent<BoxCollider>().size=new Vector3(47,5,1);
            }
            foreach(var box in FindObjectsByType<BoxCollider>())
                if(box.name=="Arena_Obstacle") box.GetComponent<MeshRenderer>().forceRenderingOff=true;
        }

        static Quaternion Turn(int index) => Quaternion.Euler(0,90*index,0);

        void Remember(Transform target,int sector=-1)
        {
            Vector3 p=target.position;
            if(sector<0 && Mathf.Min(Mathf.Abs(p.x),Mathf.Abs(p.z))>=6)
                sector=p.x>0 ? (p.z>0?0:1) : (p.z>0?3:2);
            anchors.Add(new Anchor {target=target,position=p,rotation=target.rotation,sector=sector});
        }

        void Arrange(int layout)
        {
            foreach(var anchor in anchors)
            {
                if(!anchor.target) continue;
                int turns=anchor.sector<0 ? layout : Layouts[layout][anchor.sector]-anchor.sector;
                var rotation=Turn(turns);
                anchor.target.SetPositionAndRotation(rotation*anchor.position,rotation*anchor.rotation);
            }
            Layout=layout;
            Physics.SyncTransforms();
        }

        // Rows run north to south. Search only the requested cell, then the adjacent ring.
        bool Free(Vector3 p)
        {
            if(Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))>20) return false;
            foreach(var hit in Physics.OverlapCapsule(p-Vector3.up*.25f,p+Vector3.up*.3f,.71f))
            {
                if(hit.GetComponentInParent<CharacterRuntime>()) continue;
                if(!hit.isTrigger || hit.GetComponent<ArcaneDemoObject>() || hit.GetComponent<WorldPickup>()) return false;
            }
            return true;
        }

        bool FindPair(int cell,out Vector3 player,out Vector3 opponent)
        {
            Vector3 center=new Vector3(cell%3-1,0,1-cell/3)*13+Vector3.up;
            for(int step=0;step<=24;step++)
            {
                player=center+Quaternion.Euler(0,(step+Layout)*45,0)*Vector3.forward*(2*((step+7)/8));
                if(!Free(player)) continue;
                for(int i=0;i<8;i++)
                {
                    opponent=player+Quaternion.Euler(0,(i+cell+Layout)*45,0)*Vector3.forward*8;
                    if(Free(opponent)) return true;
                }
            }
            player=opponent=Vector3.zero;
            return false;
        }

        public bool Enter(int cell, CharacterRuntime controlled = null)
        {
            if(!lab || lab.Royale || !lab.playerSlot || !lab.fixedOpponent || !enabled || cell<0 || cell>=9) return false;
            int previous=Layout;
            Arrange((Layout+1)%Layouts.Length);
            if(!FindPair(cell,out var player,out var opponent))
            {
                Arrange(previous);
                return false;
            }
            bool swapped=controlled==lab.fixedOpponent;
            Arrive(swapped ? lab.fixedOpponent : lab.playerSlot,player,opponent);
            Arrive(swapped ? lab.playerSlot : lab.fixedOpponent,opponent,player);
            lab.ResetHealth();
            lab.ResetEnergy();
            lab.ResetCooldowns();
            Physics.SyncTransforms();
            return true;
        }

        internal static void Arrive(CharacterRuntime hero,Vector3 location,Vector3 other)
        {
            hero.ResetTransientState();
            if(hero.TryGetComponent<PrototypeTrainingBot>(out var bot)) bot.ResetAwareness();
            hero.Motor.Teleport(location);
            hero.Motor.FaceDirection((other-location).normalized);
            hero.State.SetInvulnerable(ArrivalSeconds);
            hero.State.ApplySkillLock(ArrivalSeconds);
            hero.State.ApplyBasicAttackLock(ArrivalSeconds);
        }

        void Update()
        {
            if(Time.timeScale>0 && Input.GetKeyDown(KeyCode.F7) && !lab.Royale) lab.StartRoyale(1);
            if(Time.timeScale>0 && Input.GetKeyDown(KeyCode.F6)) Enter((Layout*2+2)%9);
        }

        void OnDestroy()
        {
            foreach(var mesh in modules) if(mesh) Destroy(mesh);
            if(masonry) Destroy(masonry);
            if(floor) Destroy(floor);
        }
    }
}
