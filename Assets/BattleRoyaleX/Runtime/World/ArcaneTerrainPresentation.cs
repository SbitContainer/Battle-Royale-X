using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleRoyaleX
{
    // Shared geometry per terrain kind. Only touched objects need individual shader state.
    // No collision or gameplay state is authored here.
    public sealed class ArcaneTerrainPresentation : MonoBehaviour
    {
        Material surface, glints;
        static readonly Dictionary<ArcaneDemoKind, (Mesh mesh, Material material, int count)> shared = new();
        MaterialPropertyBlock interaction;
        Renderer original;
        ParticleSystem sparks;
        Color tint;
        ArcaneDemoKind kind;

        internal static ArcaneTerrainPresentation Attach(ArcaneDemoObject host, Renderer original)
        {
            Shader shader = Resources.Load<Shader>("ArcaneTerrain");
            if (!original || !shader || !shader.isSupported) return null;
            var child = new GameObject("Arcane terrain facets", typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(host.transform, false);
            var art = child.AddComponent<ArcaneTerrainPresentation>();
            art.kind = host.kind;
            art.original = original;
            art.tint = Colour(host.kind);
            if (!shared.TryGetValue(host.kind,out var group) || !group.mesh || !group.material)
            {
                var mat = new Material(shader) { name = "Arcane " + host.kind };
                mat.SetColor("_Tint", art.tint);
                mat.SetFloat("_Kind", (int)host.kind);
                group = (Geometry(host.kind),mat,0);
            }
            shared[host.kind]=(group.mesh,group.material,group.count+1);
            art.surface = group.material;
            child.GetComponent<MeshFilter>().sharedMesh = group.mesh;
            var renderer = child.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = art.surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Emitters are allocated on the first interaction.
            original.forceRenderingOff = true;
            return art;
        }

        static Color Colour(ArcaneDemoKind kind)
        {
            switch (kind)
            {
                case ArcaneDemoKind.PhaseWall: return new Color(.06f, .75f, 1f);
                case ArcaneDemoKind.PrismaticWall: return new Color(.64f, .32f, 1f);
                case ArcaneDemoKind.AmplificationBarrier: return new Color(1f, .27f, .14f);
                case ArcaneDemoKind.FragmentCrystal: return new Color(.12f, 1f, .81f);
                case ArcaneDemoKind.SpeedRune: return new Color(.41f, 1f, .18f);
                default: return new Color(.38f, .93f, .42f);
            }
        }

        void PrepareSparks()
        {
            Shader soft = Resources.Load<Shader>("ArcaneGlow");
            if (!soft || !soft.isSupported) return;
            glints = new Material(soft);
            var emitter = new GameObject("Contact sparks");
            emitter.transform.SetParent(transform, false);
            sparks = emitter.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 42;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var shape = sparks.shape;
            shape.enabled = false;
            var emission = sparks.emission;
            emission.enabled = false;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = glints;
        }

        internal void React(Vector3 position, Transform amplified = null)
        {
            Vector3 contact = transform.InverseTransformPoint(position);
            float along = kind == ArcaneDemoKind.AmplificationBarrier ? contact.x : contact.z;
            interaction ??= new MaterialPropertyBlock();
            interaction.SetVector("_Contact", new Vector4(along, contact.y, Time.time, 0));
            GetComponent<MeshRenderer>().SetPropertyBlock(interaction);
            if (!sparks) PrepareSparks();
            if (!sparks) return;
            for (int i = 0; i < 18; i++)
            {
                float angle = i * 2.399963f;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                sparks.Emit(new ParticleSystem.EmitParams {
                    position = position + radial * .09f,
                    velocity = radial * (.9f + .62f * (i % 4)) + Vector3.up * (.5f + .53f * (i % 6)),
                    startSize = .23f + .06f * (i % 3), startLifetime = .27f + .08f * (i % 5),
                    startColor = i % 3 == 0 ? Color.white : tint
                }, 1);
            }
            if (!amplified) return;
            // An amplified projectile owns its own short fiery wake until it despawns.
            var wake = new GameObject("Amplified wake");
            wake.transform.SetParent(amplified, false);
            var trail = wake.AddComponent<TrailRenderer>();
            trail.sharedMaterial = glints;
            trail.startWidth = .42f;
            trail.endWidth = .02f;
            trail.startColor = tint;
            trail.endColor = new Color(1f, .68f, .06f, 0f);
            trail.time = .12f;
            trail.minVertexDistance = .06f;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.textureMode = LineTextureMode.Stretch;
        }

        internal void ScatterLeaves(float duration)
        {
            interaction ??= new MaterialPropertyBlock();
            interaction.SetFloat("_RegrowAt", Time.time + duration);
            React(transform.position);
        }

        void OnDestroy()
        {
            if (original) original.forceRenderingOff = false;
            if (shared.TryGetValue(kind,out var group) && group.material == surface)
            {
                if (group.count>1) shared[kind]=(group.mesh,group.material,group.count-1);
                else { shared.Remove(kind); Destroy(group.mesh); Destroy(surface); }
            }
            if (glints) Destroy(glints);
        }

        static Mesh Geometry(ArcaneDemoKind kind)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                indices.Add(n); indices.Add(n+1); indices.Add(n+2);
                indices.Add(n); indices.Add(n+2); indices.Add(n+3);
            }
            if (kind == ArcaneDemoKind.ReactiveBush)
            {
                // Deterministic overlapping lance-shaped leaves. Never advance gameplay RNG.
                for (int i = 0; i < 120; i++)
                {
                    float angle = i * 2.399963f, r = Mathf.Sqrt(i / 120f);
                    Vector3 outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Vector3 side = Vector3.Cross(Vector3.up, outward) * (.045f + .012f * (i % 4));
                    Vector3 root = outward * (r * .27f) + Vector3.down * .5f;
                    Vector3 tip = outward * (.12f + r * .38f) + Vector3.up * (.45f - r*r*.48f - .035f*(i%5));
                    Vector3 mid = Vector3.Lerp(root, tip, .61f) + Vector3.up * .09f;
                    Quad(root, mid-side, tip, mid+side);
                }
            }
            else if (kind == ArcaneDemoKind.FragmentCrystal)
            {
                for (int i = 0; i < 7; i++)
                {
                    var tilt = Quaternion.Euler(0, i * 60f, i == 0 ? 0 : -32f);
                    Vector3 centre = i == 0 ? Vector3.zero : tilt * new Vector3(.26f,-.13f,0);
                    float radius = i == 0 ? .25f : .105f;
                    Vector3 top = centre + tilt * Vector3.up * radius * 2.4f;
                    Vector3 bottom = centre + tilt * Vector3.down * radius * 1.85f;
                    for (int j = 0; j < 6; j++)
                    {
                        Vector3 a = centre + tilt * Quaternion.Euler(0,j*60f,0) * Vector3.forward * radius;
                        Vector3 b = centre + tilt * Quaternion.Euler(0,(j+1)*60f,0) * Vector3.forward * radius;
                        Quad(a, bottom, b, top);
                    }
                }
            }
            else
            {
                Vector3 horizontal = (kind == ArcaneDemoKind.PhaseWall || kind == ArcaneDemoKind.PrismaticWall)
                    ? Vector3.forward * .5f : Vector3.right * .5f;
                bool rune = kind == ArcaneDemoKind.SpeedRune;
                Vector3 vertical = (rune ? Vector3.forward : Vector3.up) * .5f;
                Vector3 offset = rune ? Vector3.up * .4f : Vector3.zero;
                Quad(offset-horizontal-vertical, offset+horizontal-vertical, offset+horizontal+vertical, offset-horizontal+vertical);
            }
            var result = new Mesh { name = "Arcane " + kind };
            result.SetVertices(vertices);
            result.SetUVs(0, uv);
            result.SetTriangles(indices, 0);
            result.bounds = new Bounds(Vector3.zero, Vector3.one * 1.65f);
            return result;
        }
    }
}
