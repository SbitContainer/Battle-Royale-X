using UnityEngine;

namespace BattleRoyaleX
{
    // Local geometry only. Damage is resolved by ArcherDistanceDamage.
    public sealed class ArcaneLightning : MonoBehaviour
    {
        Material glow;
        Color tint;

        public static void Arrow(GameObject projectile, Element element, float width)
        {
            var fx = projectile.AddComponent<ArcaneLightning>();
            fx.Init(element, new Color(1, .56f, .12f));
            for (int side = -1; side <= 1; side++)
            {
                float edge = side * width * .5f;
                fx.Line(new[] { new Vector3(edge, 0, -3.6f), new Vector3(edge, 0, -.6f), Vector3.forward * .7f },
                    side == 0 ? .7f : .26f, fx.tint);
            }
            fx.Line(new[] { Vector3.back * 3f, Vector3.forward * .8f }, .14f, Color.white);
        }

        void Init(Element element, Color fallback)
        {
            tint = element == Element.None ? fallback : ElementSet.Tint(element);
            glow = new Material(Resources.Load<Shader>("ArcaneGlow"));
            glow.SetFloat("_Shape", 1);
        }

        void Line(Vector3[] points, float width, Color color)
        {
            var line = new GameObject("Fulgor").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = false;
            line.sharedMaterial = glow;
            line.startColor = line.endColor = color;
            line.widthMultiplier = width;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnDestroy() { if (glow) Destroy(glow); }
    }
}
