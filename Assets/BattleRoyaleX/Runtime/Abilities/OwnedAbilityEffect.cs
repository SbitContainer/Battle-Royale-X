using UnityEngine;

namespace BattleRoyaleX
{
    public sealed class OwnedAbilityEffect : MonoBehaviour
    {
        public CharacterRuntime Owner { get; private set; }
        public AbilityDefinition Ability { get; private set; }

        public void Configure(CharacterRuntime owner, AbilityDefinition ability)
        {
            Owner = owner;
            Ability = ability;
        }

        void Start()
        {
            if (Ability == null) return;
            if (Owner && Owner.gameObject!=gameObject) ElementAura.Tint(gameObject,Owner,Ability);
            if (Owner && Ability.slot == AbilitySlot.BasicAttack && GetComponent<ProjectileHitboxMover>())
                RangedSkillRibbons.BasicTrail(this);
            if (Ability.visualProfile == null) return;
            // Travessia has a physical dagger presentation; don't overlay the legacy rune projectile.
            if (Ability.behavior == AbilityBehavior.DaggerTeleport && GetComponent<AssassinDaggersPresentation>() != null) return;
            AbilityVisualProfile profile = Ability.visualProfile;
            bool projectile = GetComponent<ProjectileHitboxMover>() != null;
            bool field = GetComponent<SlowField>() != null || GetComponent<PullField>() != null ||
                GetComponent<ArcherProximityTrap>() != null || GetComponent<ArcherArrowRain>() != null ||
                GetComponent<AreaCastPresentation>() != null;
            GameObject prefab = projectile ? profile.projectilePrefab : field ? profile.areaPrefab : null;
            if (prefab == null) return;
            GameObject visual = Instantiate(prefab, transform);
            ElementAura.Tint(visual, Owner, Ability);
            visual.name = "AbilityPresentation";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            if (field)
            {
                visual.transform.position = new Vector3(transform.position.x, 0.06f, transform.position.z);
                float radius = Mathf.Max(0.5f, Ability.fieldRadius > 0f ? Ability.fieldRadius : Ability.explosionRadius);
                visual.transform.localScale = Vector3.one * radius;
            }
            else
            {
                visual.transform.localScale *= profile.visualScale;
                if (TryGetComponent<ProjectileInteractionState>(out var state) && state.fragmented)
                    visual.transform.localScale = new Vector3(.29f,.29f,.54f);
                if (Ability.behavior == AbilityBehavior.ComboProjectileUltimate)
                {
                    bool slow = GetComponent<ProjectileHitboxMover>().speed < Ability.projectileSpeed;
                    visual.transform.localScale = slow ? Vector3.one * 2.4f : new Vector3(0.55f, 0.55f, 3.5f);
                }
            }
        }
    }
}
