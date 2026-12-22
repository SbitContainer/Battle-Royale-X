using UnityEngine;

namespace BattleRoyaleX
{
    public struct DamagePacket
    {
        public CharacterRuntime source;
        public AttackKind attackKind;
        public Element element;
        public float elementBonus;
        public float damage;
        public float knockback;
        public bool clashable;
        public bool blockable;
        public bool parryable;
        public bool reflectable;
        public bool nullifiable;
        public float clashDamageFactor;
        public bool canDestroyMagicalProjectiles;
        public bool interceptable;
        public float interceptDamageReduction;
        public bool destroyWhenIntercepted;
        public bool wasIntercepted;
        public float attackInteractionCooldown;
        public float explosionRadius;
        public Vector3 direction;
        public AbilityDefinition ability;
        public bool isCounter;

        public DamagePacket(CharacterRuntime source, AbilityDefinition ability, Vector3 direction)
        {
            this.source = source;
            this.ability = ability;
            element = source && source.Elements ? source.Elements.Rune(ability.slot) : Element.None;
            elementBonus = source && source.Elements && ability.slot != source.Elements.DefenseSlot ?
                source.Elements.Bonus(element) : 0;
            isCounter = false;
            attackKind = ability.attackKind;
            damage = ability.damage * (source != null ? source.Modifiers.damageMultiplier : 1f);
            knockback = ability.knockback;
            clashable = ability.clashable;
            blockable = ability.blockable;
            parryable = ability.parryable;
            reflectable = ability.reflectable;
            nullifiable = ability.nullifiable;
            clashDamageFactor = ability.clashDamageFactor;
            canDestroyMagicalProjectiles = ability.canDestroyMagicalProjectiles;
            interceptable = ability.interceptable || (ability.tags & AbilityTags.Interceptable) != 0;
            interceptDamageReduction = Mathf.Clamp01(ability.interceptDamageReduction);
            destroyWhenIntercepted = ability.destroyWhenIntercepted;
            wasIntercepted = false;
            attackInteractionCooldown = ability.attackInteractionCooldown;
            explosionRadius = ability.explosionRadius;
            this.direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
        }
    }
}
