using UnityEngine;

namespace BattleRoyaleX
{
    // Local VFX only. No shared material or skill data is modified when a kit changes.
    public sealed class ElementAura : MonoBehaviour
    {
        static readonly int affinity = Shader.PropertyToID("_Affinity");
        CharacterRuntime actor;
        LineRenderer[] ribbons;
        Material material;
        float started, shockRadius;

        public static void Tint(GameObject root, CharacterRuntime owner, AbilityDefinition skill)
        {
            if (owner && skill) Tint(root, owner.Elements.Rune(skill.slot));
        }

        public static void Tint(GameObject root, Element element)
        {
            if (element == Element.None) return;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.sharedMaterial || !renderer.sharedMaterial.HasProperty(affinity)) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor(affinity, ElementSet.Tint(element));
                renderer.SetPropertyBlock(block);
            }
        }

        public static void Shock(Vector3 center, float radius)
        {
            var fx = new GameObject("Choque elemental").AddComponent<ElementAura>();
            fx.transform.position = center;
            fx.shockRadius = radius;
            fx.started = Time.time;
            Destroy(fx.gameObject, .53f);
        }

        void Awake() => actor = GetComponent<CharacterRuntime>();

        void Build(int count)
        {
            material = new Material(Resources.Load<Shader>("ArcaneGlow"));
            material.SetFloat("_Shape",1);
            ribbons = new LineRenderer[count];
            for (int i=0;i<count;i++)
            {
                var line = ribbons[i] = new GameObject("Corona").AddComponent<LineRenderer>();
                line.transform.SetParent(transform,false);
                line.useWorldSpace = false;
                line.sharedMaterial = material;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = i<2 ? 49 : 12;
            }
        }

        void LateUpdate()
        {
            bool burst = shockRadius>0;
            var set = actor ? actor.Elements : null;
            var viewer = SmokeVisibility.LocalPlayer;
            bool visible = burst || (set && (set.FullAttack || set.FullDefense) && !actor.Health.IsDead &&
                !actor.Abilities.IsExecutionHidden && (!viewer || viewer==actor ||
                !SmokeField.BlocksSight(viewer.transform.position,transform.position)));
            if (!visible)
            {
                if (ribbons!=null) foreach (var line in ribbons) line.enabled=false;
                return;
            }
            if (ribbons==null) Build(burst ? 14 : 6);
            float age = burst ? Mathf.Clamp01((Time.time-started)/.53f) : 0;
            float wave = 1-Mathf.Pow(1-age,4);
            for(int i=0;i<ribbons.Length;i++)
            {
                bool outer = i%2==0;
                var line = ribbons[i];
                line.enabled = burst || (outer ? set.FullAttack : set.FullDefense);
                if(!line.enabled) continue;
                var color = burst ? (outer ? new Color(.29f,.8f,1) : new Color(1,.43f,.09f)) :
                    ElementSet.Tint(outer ? set.Weapon : set.Armor);
                bool loop = i<2;
                float phase = i*2.4f + (burst ? 0 : Time.time*(outer?3:-3));
                color.a = burst ? 1-age : loop ? .75f : .63f+.31f*Mathf.Sin(phase*7);
                line.startColor = color;
                line.endColor = Color.Lerp(color,new Color(1,1,1,color.a),.46f);
                line.widthMultiplier = burst ? (loop?.28f:.17f)*(1-age) : loop?.18f:.086f;
                for(int j=0;j<line.positionCount;j++)
                {
                    float t = j/(line.positionCount-1f);
                    float jitter = Mathf.Sin(j*37.1f+Mathf.Floor(Time.time*19)+i)*Mathf.Sin(t*Mathf.PI);
                    float a = phase+(loop ? t*2*Mathf.PI : .11f*jitter+(burst?0:t*.84f));
                    float radius = burst ? shockRadius*wave*(loop ? (outer ? 1:.77f) : .22f+t*.78f) :
                        (outer?.89f:.73f)+(loop ? 0 : .115f*jitter);
                    float y = burst ? (loop ? -.53f+age*.48f : t*.89f+.27f*jitter) :
                        loop ? -.63f+.16f*Mathf.Sin(a*2+Time.time*4) : -.7f+t*1.65f;
                    line.SetPosition(j,new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius));
                }
            }
        }

        void OnDestroy() { if (material) Destroy(material); }
    }
}
