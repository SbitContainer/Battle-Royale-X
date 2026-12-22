using UnityEngine;

namespace BattleRoyaleX
{
    // Local geometry only. Damage is resolved by CloneTeleportController and ArcherDistanceDamage.
    public sealed class ArcaneLightning : MonoBehaviour
    {
        Material glow;
        Color tint;
        float born;
        bool pulse;
        LineRenderer[] strands;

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

        public static void Strike(Vector3 start, Vector3 end, Vector3 center, Element element)
        {
            var fx = new GameObject("Raio dos Ecos").AddComponent<ArcaneLightning>();
            fx.Init(element, new Color(.42f, .32f, 1f));
            fx.pulse = true;
            var floor = Vector3.down * .72f;
            fx.Bolt(center + floor, center + Vector3.up * 8, .84f, 20);
            fx.Bolt(start + floor, end + floor, .33f, 18);
            int count = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(start, end)), 2, 9);
            for (int i = 1; i <= count; ++i)
            {
                Vector3 p = Vector3.Lerp(start, end, (float)i / count);
                fx.Bolt(p + floor, p + Vector3.up * (1.3f + .55f * Mathf.Sin(i * 4)), .21f, 7);
            }
            var ring = new Vector3[41];
            for (int i = 0; i < ring.Length; ++i)
                ring[i] = center + floor + Quaternion.Euler(0, 9 * i, 0) * Vector3.right * CloneTeleportController.CenterRadius;
            fx.Line(ring, .34f, fx.tint);
            fx.strands = fx.GetComponentsInChildren<LineRenderer>();
            Destroy(fx.gameObject, .44f);
        }

        void Init(Element element, Color fallback)
        {
            born = Time.time;
            tint = element == Element.None ? fallback : ElementSet.Tint(element);
            glow = new Material(Resources.Load<Shader>("ArcaneGlow"));
            glow.SetFloat("_Shape", 1);
        }

        void Bolt(Vector3 from, Vector3 to, float width, int steps)
        {
            var points = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float phase = 31 * t + from.x + from.z;
                points[i] = Vector3.Lerp(from, to, t) + Mathf.Sin(Mathf.PI * t) * width * .52f *
                    new Vector3(Mathf.Sin(phase), Mathf.Cos(phase * 1.23f), Mathf.Cos(phase * .7f));
            }
            Line(points, width * 1.75f, tint);
            Line(points, width * .34f, Color.white);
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

        void Update()
        {
            if (!pulse) return;
            float age = Time.time - born;
            float opacity = Mathf.Clamp01(1 - age / .44f) * (.84f + .16f * Mathf.Cos(age * 64));
            foreach (var line in strands)
            {
                Color c = line.startColor;
                c.a = opacity;
                line.startColor = line.endColor = c;
            }
        }

        void OnDestroy() { if (glow) Destroy(glow); }
    }
}
