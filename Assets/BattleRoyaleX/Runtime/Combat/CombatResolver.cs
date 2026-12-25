using System.Collections.Generic;
using UnityEngine;

namespace BattleRoyaleX
{
    public static class CombatResolver
    {
        const string AttackNullifyMagicKey = "AttackNullifyMagic";

        public static void ResolveAttack(Hitbox hitbox, Hurtbox hurtbox)
        {
            if (hitbox == null || hurtbox == null || hitbox.Owner == null || hurtbox.Owner == null) return;
            CharacterRuntime attacker = hitbox.Owner;
            CharacterRuntime target = hurtbox.Owner;
            if (attacker.TeamId == target.TeamId || SmokeField.PreventsAttack(attacker)) return;

            CombatOutcome outcome = target.Defense.ResolveIncoming(hitbox.Packet, out float finalDamage);
            Vector3 eventPos = hurtbox.transform.position;

            switch (outcome)
            {
                case CombatOutcome.Dodged:
                    CombatEvents.Raise(new CombatEventData(CombatEventKind.Dodge, eventPos, attacker, target,
                        ability: hitbox.Packet.ability, direction: hitbox.Packet.direction));
                    if (hitbox.Packet.blockable && hitbox.Packet.attackKind == AttackKind.Physical)
                        target.Abilities.TryDefensiveRedirect(attacker, false);
                    return;

                case CombatOutcome.Parried:
                    attacker.Abilities.InterruptOffensiveAction();
                    attacker.State.ApplyStagger(0.10f / Mathf.Max(0.1f, attacker.Modifiers.staggerResistanceMultiplier));
                    // The Warrior earns a short manual counter opportunity. Pressing guard never deals damage by itself.
                    if (target.Definition != null && target.Definition.characterClass == CharacterClass.Warrior)
                        target.Abilities.GrantCounterOpportunity(target.Defense.ActiveAbility);
                    CombatEvents.Raise(new CombatEventData(CombatEventKind.Parry, eventPos, target, attacker,
                        ability: target.Defense.ActiveAbility, direction: -hitbox.Packet.direction));
                    hitbox.Cancel();
                    if (hitbox.Packet.attackKind == AttackKind.Physical)
                        target.Abilities.TryDefensiveRedirect(attacker, true);
                    return;

                case CombatOutcome.Nullified:
                    CombatEvents.Raise(new CombatEventData(CombatEventKind.Nullify, eventPos, target, attacker));
                    hitbox.Cancel();
                    return;

                case CombatOutcome.Reflected:
                    CombatEvents.Raise(new CombatEventData(CombatEventKind.Reflect, eventPos, target, attacker));
                    DamagePacket reflectedPacket = hitbox.Packet; reflectedPacket.source = target;
                    attacker.Defense.ResolveIncoming(reflectedPacket, out float reflectedDamage);
                    bool reflectedDeath = ApplyDamage(attacker, reflectedDamage);
                    if (reflectedDeath)
                        RaiseDeath(target, attacker, eventPos, hitbox.Packet.ability, -hitbox.Packet.direction);
                    hitbox.Cancel();
                    return;

                case CombatOutcome.Blocked:
                    bool blockedDeath = ApplyDamage(target, finalDamage);
                    if (target.Defense.ActiveAbility != null && target.Defense.ActiveAbility.counterOnBlock)
                        target.Abilities.GrantCounterOpportunity(target.Defense.ActiveAbility);
                    CombatEvents.Raise(new CombatEventData(CombatEventKind.Block, eventPos, attacker, target, finalDamage,
                        target.Defense.ActiveAbility, direction: hitbox.Packet.direction));
                    if (blockedDeath)
                        RaiseDeath(attacker, target, eventPos, hitbox.Packet.ability, hitbox.Packet.direction);
                    break;

                default:
                    bool hitDeath = ApplyDamage(target, finalDamage);
                    CombatEvents.Raise(new CombatEventData(CombatEventKind.Hit, eventPos, attacker, target, finalDamage,
                        hitbox.Packet.ability, direction: hitbox.Packet.direction));
                    if (hitDeath)
                        RaiseDeath(attacker, target, eventPos, hitbox.Packet.ability, hitbox.Packet.direction);
                    break;
            }

            if ((outcome == CombatOutcome.Hit || outcome == CombatOutcome.Blocked) && hitbox.Packet.ability != null &&
                hitbox.Packet.ability.skillLockOnHit > 0f)
                target.State.ApplySkillLock(hitbox.Packet.ability.skillLockOnHit);
            if ((outcome == CombatOutcome.Hit || outcome == CombatOutcome.Blocked) && hitbox.Packet.ability != null &&
                (hitbox.Packet.ability.behavior == AbilityBehavior.Repulsion ||
                hitbox.Packet.ability.behavior == AbilityBehavior.WarriorShieldCharge) && finalDamage > 0f)
                target.ApplyMovementSlow(1f - Mathf.Clamp01(hitbox.Packet.ability.slowPercent),
                    Mathf.Max(0.1f, hitbox.Packet.ability.fieldDuration));

            Vector3 pushDirection = hitbox.Packet.direction;
            if (hitbox.Packet.isCounter)
            {
                Vector3 away = target.transform.position - attacker.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude > 0.001f) pushDirection = away.normalized;
            }
            bool basic = hitbox.Packet.ability != null && hitbox.Packet.ability.slot == AbilitySlot.BasicAttack;
            if (!basic && finalDamage > 0f && hitbox.Packet.knockback > 0f && target.Motor != null)
                target.Motor.ApplyImpulse(pushDirection,
                    hitbox.Packet.knockback * (outcome == CombatOutcome.Blocked ? 0.25f : 1f), hitbox.Packet.isCounter ? 0.28f : 0.12f);
            if (hitbox.Packet.isCounter && outcome == CombatOutcome.Hit)
                CombatEvents.Raise(new CombatEventData(CombatEventKind.CounterHit, eventPos, attacker, target,
                    finalDamage, hitbox.Packet.ability, AbilityPhase.Active, direction: pushDirection));
        }

        public static void ResolveHitboxInteraction(Hitbox a, Hitbox b)
        {
            if (a == null || b == null || a.Cancelled || b.Cancelled || a.Owner == null || b.Owner == null) return;
            if (a.Owner.TeamId == b.Owner.TeamId) return;
            if (SmokeField.PreventsAttack(a.Owner) || SmokeField.PreventsAttack(b.Owner)) return;

            bool aPhysical = a.Packet.attackKind == AttackKind.Physical;
            bool bPhysical = b.Packet.attackKind == AttackKind.Physical;
            bool aMagic = IsMagicLike(a.Packet.attackKind);
            bool bMagic = IsMagicLike(b.Packet.attackKind);

            bool skillPair = a.Packet.ability && b.Packet.ability &&
                a.Packet.ability.slot!=AbilitySlot.BasicAttack && b.Packet.ability.slot!=AbilitySlot.BasicAttack;
            if (skillPair && a.Packet.damage>0 && b.Packet.damage>0 &&
                a.Packet.attackKind!=AttackKind.Area && b.Packet.attackKind!=AttackKind.Area)
            {
                ResolveMagicCollision(a,b);
                return;
            }
            if (aPhysical && bPhysical && a.Packet.clashable && b.Packet.clashable)
            {
                ResolvePhysicalClash(a, b);
                return;
            }

            if (aMagic && bMagic)
            {
                ResolveMagicCollision(a, b);
                return;
            }

            if (aPhysical && bMagic && (TryWarriorIntercept(a, b) || TryPhysicalNullify(a, b))) return;
            if (bPhysical && aMagic && (TryWarriorIntercept(b, a) || TryPhysicalNullify(b, a))) return;
        }

        static bool TryWarriorIntercept(Hitbox physical, Hitbox projectile)
        {
            if (!projectile.Packet.interceptable || projectile.Packet.wasIntercepted || physical.Owner.Definition == null ||
                physical.Owner.Definition.characterClass != CharacterClass.Warrior) return false;

            Vector3 position = (physical.transform.position + projectile.transform.position) * 0.5f;
            DamagePacket reduced = projectile.Packet;
            reduced.damage *= 1f - Mathf.Clamp01(reduced.interceptDamageReduction);
            reduced.wasIntercepted = true;
            projectile.UpdatePacket(reduced);
            physical.Cancel();
            if (reduced.destroyWhenIntercepted)
            {
                projectile.Cancel();
                CombatEvents.Raise(new CombatEventData(CombatEventKind.Nullify, position,
                    physical.Owner, projectile.Owner, ability: projectile.Packet.ability));
            }
            else
            {
                CombatEvents.Raise(new CombatEventData(CombatEventKind.Block, position,
                    projectile.Owner, physical.Owner, 0f, projectile.Packet.ability));
            }
            return true;
        }

        static bool IsMagicLike(AttackKind kind) => kind == AttackKind.Magical || kind == AttackKind.Projectile;

        static void ResolvePhysicalClash(Hitbox a, Hitbox b)
        {
            float damageToA = b.Packet.damage * Mathf.Clamp01(b.Packet.clashDamageFactor);
            float damageToB = a.Packet.damage * Mathf.Clamp01(a.Packet.clashDamageFactor);
            DamagePacket packetToA = b.Packet; packetToA.damage = damageToA;
            DamagePacket packetToB = a.Packet; packetToB.damage = damageToB;
            a.Owner.Defense.ResolveIncoming(packetToA, out damageToA);
            b.Owner.Defense.ResolveIncoming(packetToB, out damageToB);
            bool aDied = ApplyDamage(a.Owner, damageToA);
            bool bDied = ApplyDamage(b.Owner, damageToB);
            a.Owner.Abilities.InterruptOffensiveAction();
            b.Owner.Abilities.InterruptOffensiveAction();
            a.Owner.State.ApplyStagger(0.14f);
            b.Owner.State.ApplyStagger(0.14f);
            Vector3 separation = b.Owner.transform.position - a.Owner.transform.position; separation.y = 0f;
            if (separation.sqrMagnitude < 0.001f) separation = a.Packet.direction;
            a.Owner.Motor.ApplyImpulse(-separation.normalized, 1.5f, 0.18f);
            b.Owner.Motor.ApplyImpulse(separation.normalized, 1.5f, 0.18f);

            Vector3 pos = (a.transform.position + b.transform.position) * 0.5f;
            CombatEvents.Raise(new CombatEventData(CombatEventKind.Clash, pos, a.Owner, b.Owner, damageToB));
            if (aDied) RaiseDeath(b.Owner, a.Owner, pos, b.Packet.ability, b.Packet.direction);
            if (bDied) RaiseDeath(a.Owner, b.Owner, pos, a.Packet.ability, a.Packet.direction);
            a.Cancel();
            b.Cancel();
        }

        static void ResolveMagicCollision(Hitbox a, Hitbox b)
        {
            Vector3 pos = (a.transform.position + b.transform.position) * 0.5f;
            float radius = Mathf.Max(2.5f, Mathf.Max(a.Packet.explosionRadius, b.Packet.explosionRadius));
            float aoeDamage = (a.Packet.damage + b.Packet.damage) * 0.35f;
            // Cancel first: the second trigger and the travel sweep can arrive in this same tick.
            a.Cancel();
            b.Cancel();
            // Retire projectile visuals at the contact, including fast arrows with a separate LateUpdate.
            if (a.TryGetComponent<ProjectileHitboxMover>(out _)) Object.Destroy(a.gameObject);
            if (b.TryGetComponent<ProjectileHitboxMover>(out _)) Object.Destroy(b.gameObject);
            ApplyAreaDamage(pos, radius, aoeDamage, a.Packet, b.Packet);
            CombatEvents.Raise(new CombatEventData(CombatEventKind.Clash, pos, a.Owner, b.Owner, aoeDamage, direction: Vector3.up*radius));
        }

        static bool TryPhysicalNullify(Hitbox physical, Hitbox magic)
        {
            if (!physical.Packet.canDestroyMagicalProjectiles || physical.Owner.Interactions == null) return false;
            if (!physical.Owner.Interactions.TryConsume(AttackNullifyMagicKey, physical.Packet.attackInteractionCooldown)) return false;

            Vector3 pos = (physical.transform.position + magic.transform.position) * 0.5f;
            physical.Cancel();
            magic.Cancel();
            CombatEvents.Raise(new CombatEventData(CombatEventKind.Nullify, pos, physical.Owner, magic.Owner));
            return true;
        }

        static void ApplyAreaDamage(Vector3 center, float radius, float damage, DamagePacket packetA, DamagePacket packetB)
        {
            CharacterRuntime sourceA = packetA.source, sourceB = packetB.source;
            Collider[] hits = Physics.OverlapSphere(center, radius);
            HashSet<CharacterRuntime> damaged = new HashSet<CharacterRuntime>();
            foreach (Collider hit in hits)
            {
                CharacterRuntime target = hit.GetComponentInParent<CharacterRuntime>();
                if (target == null || target.Health.IsDead || damaged.Contains(target)) continue;
                damaged.Add(target);
                DamagePacket incoming = sourceA != null && sourceA.TeamId != target.TeamId ? packetA : packetB;
                // Average both elemental contributions before a single defense roll per victim.
                float Factor(DamagePacket p) => (1+p.elementBonus)*(1-target.Elements.Resistance(p.element));
                float adjusted = damage*(packetA.damage*Factor(packetA)+packetB.damage*Factor(packetB)) /
                    Mathf.Max(.001f,packetA.damage+packetB.damage);
                if (ResolveAreaDefense(target, incoming.source, incoming.ability, adjusted, center, out float areaDamage,true)) continue;
                bool died = ApplyDamage(target, areaDamage);
                CombatEvents.Raise(new CombatEventData(CombatEventKind.Hit, center, incoming.source, target, areaDamage));
                if (died) RaiseDeath(incoming.source, target, center, null,
                    target.transform.position - center);
            }
        }

        public static void ResolveAreaEffect(Vector3 center, float radius, float damage,
            CharacterRuntime source, AbilityDefinition ability)
        {
            Collider[] hits = Physics.OverlapSphere(center, Mathf.Max(0.1f, radius), ~0,
                QueryTriggerInteraction.Collide);
            HashSet<CharacterRuntime> damaged = new HashSet<CharacterRuntime>();
            foreach (Collider hit in hits)
            {
                CharacterRuntime target = hit.GetComponentInParent<CharacterRuntime>();
                if (target == null || target == source || damaged.Contains(target) || target.Health == null ||
                    target.Health.IsDead || source != null && target.TeamId == source.TeamId) continue;
                damaged.Add(target);
                if (ResolveAreaDefense(target, source, ability, damage, center, out float areaDamage)) continue;
                bool died = ApplyDamage(target, areaDamage);
                if (areaDamage > 0f && ability != null && (ability.behavior == AbilityBehavior.WarriorGroundBlast ||
                    ability.behavior == AbilityBehavior.WarriorGroundField || ability.behavior == AbilityBehavior.WarriorGroundWaves))
                    target.ApplyMovementSlow(1f - ability.slowPercent, Mathf.Max(0.1f, ability.defenseDuration));
                CombatEvents.Raise(new CombatEventData(CombatEventKind.Hit, center, source, target,
                    areaDamage, ability, AbilityPhase.Active, direction: target.transform.position - center));
                if (died) RaiseDeath(source, target, center, ability, target.transform.position - center);
            }
        }

        // Existing guard/parry semantics are untouched; only the requested orbital defense is added to direct areas.
        static bool RepelOrbitalArea(CharacterRuntime target, CharacterRuntime source, AbilityDefinition ability, float damage, Vector3 center)
        {
            if (target.Abilities == null || !target.Abilities.HasOrbitingDaggers || ability == null) return false;
            DamagePacket packet = new DamagePacket(source, ability, target.transform.position - center) { damage = damage };
            if (!target.Abilities.TryRepelWithDaggers(packet)) return false;
            CombatEvents.Raise(new CombatEventData(CombatEventKind.Dodge, target.transform.position, source, target,
                ability: ability, direction: packet.direction));
            return true;
        }

        static bool ResolveAreaDefense(CharacterRuntime target, CharacterRuntime source, AbilityDefinition ability, float damage,
            Vector3 center, out float result, bool scaled=false)
        {
            result = damage;
            if (ability == null)
            {
                if (target.State.IsInvulnerable) { result = 0f; return true; }
                return false;
            }
            DamagePacket packet = new DamagePacket(source, ability, target.transform.position - center) { damage = damage };
            // A blast can carry the original projectile ID for defense rules, but has no flight distance.
            packet.attackKind = AttackKind.Area;
            if (scaled) { packet.elementBonus=0; packet.element=Element.None; }
            CombatOutcome outcome = target.Defense.ResolveIncoming(packet, out result);
            if (result > 0f) return false;
            CombatEventKind kind = outcome == CombatOutcome.Nullified ? CombatEventKind.Nullify :
                outcome == CombatOutcome.Blocked ? CombatEventKind.Block : CombatEventKind.Dodge;
            CombatEvents.Raise(new CombatEventData(kind, target.transform.position, source, target,
                ability: ability, direction: packet.direction));
            return true;
        }

        static bool ApplyDamage(CharacterRuntime target, float damage)
        {
            if (target == null || target.Health == null) return false;
            bool wasAlive = !target.Health.IsDead;
            target.Health.ApplyDamage(damage);
            return wasAlive && target.Health.IsDead;
        }

        static void RaiseDeath(CharacterRuntime source, CharacterRuntime target, Vector3 position,
            AbilityDefinition ability, Vector3 direction)
        {
            CombatEvents.Raise(new CombatEventData(CombatEventKind.Death, position, source, target,
                ability: ability, phase: AbilityPhase.Completed, direction: direction));
        }
    }
}
