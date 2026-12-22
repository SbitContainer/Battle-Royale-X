using System.Collections.Generic;
using UnityEngine;

namespace BattleRoyaleX
{
    [DisallowMultipleComponent]
    public sealed class CloneTeleportController : MonoBehaviour
    {
        readonly List<GameObject> clones = new List<GameObject>();
        CharacterRuntime runtime;
        float opensAt;
        float expiresAt;

        public Vector3 Center { get; private set; }
        public int Remaining => clones.Count;
        public const float CenterRadius = 1.2f, PathRadius = .6f;
        public const float CenterDamage = 16f, PathDamage = 5f;
        public AbilityDefinition Ability { get; private set; }
        public bool CanTeleport => Ability != null && Time.time >= opensAt && Time.time <= expiresAt && clones.Count > 0;

        public void Begin(CharacterRuntime source, AbilityDefinition ability)
        {
            Cancel();
            runtime = source;
            Ability = ability;
            Center = transform.position;
            opensAt = Time.time + Mathf.Max(0f, ability.secondActivationDelay);
            expiresAt = opensAt + Mathf.Max(0.2f, ability.secondActivationWindow);
            float distance = Mathf.Max(2f, ability.movementDistance);
            for (int i = 0; i < 3; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 120f, 0f) * runtime.Motor.Facing;
                GameObject clone = CreateProjection(runtime);
                clone.name = $"ArcaneClone_{i + 1}";
                clone.transform.position = Center;
                clone.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
                Collider collider = clone.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                clone.AddComponent<OwnedAbilityEffect>().Configure(runtime, ability);
                clone.AddComponent<ArcaneCloneMotion>().Configure(runtime, ability, direction,
                    runtime.Motor.BoundedDestination(Center + direction * distance));
                clones.Add(clone);
            }
        }

        internal static GameObject CreateProjection(CharacterRuntime source)
        {
            SkinnedMeshRenderer[] skins = source.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (skins.Length == 0) return GameObject.CreatePrimitive(PrimitiveType.Capsule);
            // Shader.Find succeeds in the Editor even when that shader is absent from the Player.
            // Reuse the serialized Resources shader already included in Android, including its alpha blend.
            Shader shader = Resources.Load<Shader>("BRXCombatFx");
            if (shader == null)
            {
                Debug.LogWarning("[BRX CLONE] Missing Resources/BRXCombatFx; using visible capsule projection.");
                return GameObject.CreatePrimitive(PrimitiveType.Capsule);
            }
            GameObject projection = new GameObject("ArcaneProjection");
            projection.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            ArcaneProjectionResources resources = projection.AddComponent<ArcaneProjectionResources>();
            Material material = new Material(shader);
            material.SetColor("_Tint", new Color(0.15f, 0.85f, 1f, 0.38f));
            // Mode 1 supplies hologram colour/alpha independently of baked mesh vertex colours.
            material.SetFloat("_Mode", 1f);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            resources.material = material;
            foreach (SkinnedMeshRenderer skin in skins)
            {
                Mesh mesh = new Mesh(); skin.BakeMesh(mesh); resources.meshes.Add(mesh);
                GameObject part = new GameObject("Projected_" + skin.name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                part.transform.localScale = skin.transform.lossyScale;
                part.transform.SetParent(projection.transform, true);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                Material[] materials = new Material[Mathf.Max(1, mesh.subMeshCount)];
                for (int m = 0; m < materials.Length; m++) materials[m] = material;
                part.GetComponent<MeshRenderer>().sharedMaterials = materials;
                part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Outfit heads are static attachments, not part of the skinned clothing mesh.
            foreach (MeshFilter face in source.GetComponentsInChildren<MeshFilter>())
            {
                if (!face.name.StartsWith("Face_") || face.sharedMesh == null) continue;
                GameObject part = new GameObject("Projected_" + face.name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetPositionAndRotation(face.transform.position, face.transform.rotation);
                part.transform.localScale = face.transform.lossyScale;
                part.transform.SetParent(projection.transform, true);
                part.GetComponent<MeshFilter>().sharedMesh = face.sharedMesh;
                Material[] materials = new Material[Mathf.Max(1, face.sharedMesh.subMeshCount)];
                for (int m = 0; m < materials.Length; m++) materials[m] = material;
                part.GetComponent<MeshRenderer>().sharedMaterials = materials;
                part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return projection;
        }

        public bool TryTeleport(Vector3 desiredDirection)
        {
            if (!CanTeleport || runtime == null || runtime.Health == null || runtime.Health.IsDead) return false;
            desiredDirection.y = 0f;
            if (desiredDirection.sqrMagnitude < 0.001f) desiredDirection = runtime.Motor.Facing;
            GameObject best = Select(desiredDirection);
            if (!best) return false;
            Vector3 start = transform.position;
            Vector3 end = runtime.Motor.BoundedDestination(best.transform.position);
            if ((end - best.transform.position).sqrMagnitude > .04f) return false;
            runtime.Motor.Teleport(end);
            clones.Remove(best);
            Destroy(best);
            opensAt = Time.time + .18f;
            Strike(start, end);
            if (clones.Count == 0) Cancel();
            return true;
        }

        internal GameObject Select(Vector3 direction)
        {
            GameObject best = null;
            float score = float.NegativeInfinity;
            foreach (var clone in clones)
            {
                if (!clone) continue;
                Vector3 offset = clone.transform.position - transform.position;
                offset.y = 0;
                float dot = Vector3.Dot(direction.normalized, offset.normalized);
                if (dot <= score) continue;
                score = dot;
                best = clone;
            }
            return best;
        }

        // One victim registry per jump. The central strike takes precedence where the zones overlap.
        void Strike(Vector3 start, Vector3 end)
        {
            ArcaneLightning.Strike(start, end, Center, runtime.Elements.Rune(Ability.slot));
            var hit = new GameObject("EchoLightning").AddComponent<Hitbox>();
            hit.transform.position = Center;
            var packet = new DamagePacket(runtime, Ability, end - start)
            {
                attackKind = AttackKind.Area,
                damage = CenterDamage * runtime.Modifiers.damageMultiplier,
                knockback = 0, explosionRadius = 0
            };
            hit.Configure(runtime, packet, Vector3.one, .05f);
            hit.GetComponent<Collider>().enabled = false;
            foreach (var contact in Physics.OverlapSphere(Center, CenterRadius, ~0, QueryTriggerInteraction.Collide))
                hit.TryResolveHurtbox(contact.GetComponent<Hurtbox>());
            packet.damage = PathDamage * runtime.Modifiers.damageMultiplier;
            hit.UpdatePacket(packet);
            foreach (var contact in Physics.OverlapCapsule(start, end, PathRadius, ~0, QueryTriggerInteraction.Collide))
                hit.TryResolveHurtbox(contact.GetComponent<Hurtbox>());
        }

        void Update()
        {
            if (Ability != null && (Time.time > expiresAt || !runtime || runtime.Health.IsDead)) Cancel();
        }

        public void Cancel()
        {
            foreach (GameObject clone in clones) if (clone != null) Destroy(clone);
            clones.Clear();
            Ability = null;
            opensAt = expiresAt = 0f;
        }
    }

    // A visual decoy that advances and fires once. The projectile uses the normal combat resolver.
    public sealed class ArcaneCloneMotion : MonoBehaviour
    {
        CharacterRuntime owner;
        AbilityDefinition ability;
        Vector3 direction, start, destination;
        float bornAt;
        bool fired;

        public void Configure(CharacterRuntime source, AbilityDefinition definition, Vector3 forward, Vector3 endpoint)
        {
            owner = source; ability = definition; direction = forward.normalized; bornAt = Time.time;
            start = transform.position;
            destination = endpoint;
        }

        void Update()
        {
            if (owner == null || owner.Health == null || owner.Health.IsDead) { Destroy(gameObject); return; }
            float age = Time.time - bornAt;
            float t = Mathf.Clamp01(age / Mathf.Max(.01f, ability.secondActivationDelay * .9f));
            transform.position = Vector3.Lerp(start, destination, t * (2 - t));
            if (!fired && age >= 0.28f)
            {
                fired = true;
                owner.Abilities.SpawnCloneProjectile(ability, transform.position, direction);
            }
        }
    }

    // Projection has only rendered pose snapshots: no animator, scripts, hurtbox or hitbox copied from the owner.
    public sealed class ArcaneProjectionResources : MonoBehaviour
    {
        public Material material;
        public readonly List<Mesh> meshes = new List<Mesh>();
        void OnDestroy()
        {
            if (material != null) Destroy(material);
            foreach (Mesh mesh in meshes) if (mesh != null) Destroy(mesh);
        }
    }
}
