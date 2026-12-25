using UnityEngine;

namespace BattleRoyaleX
{
    public sealed partial class PrototypeTrainingBot
    {
        RoyaleMatch match;
        bool marching;
        public int RoyaleActions { get; private set; }
        public bool ReachedCenter => !marching;

        internal void BindMatch(RoyaleMatch owner)
        {
            match = owner;
            SetRoyaleMode(TrainingMode.Normal);
        }

        internal void March()
        {
            marching = true;
            strafeSign = ((int)runtime.TeamId % 2 == 0) ? 1 : -1;
            nextOrbitSwitch = Time.time + 2;
        }

        internal void SetRoyaleMode(TrainingMode mode)
        {
            trainingMode = mode;
            runtime.Motor.StopMovementImmediately();
            ResetAwareness();
        }

        CharacterRuntime PickOpponent()
        {
            CharacterRuntime best = null;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                var other = match.Actor(i);
                if (other == runtime || other.Health.IsDead || other.Abilities.IsExecutionHidden ||
                    !CanSee(other.transform.position)) continue;
                float score = Vector3.Distance(transform.position, other.transform.position);
                if (other == target) score -= 1.5f;
                if (score >= bestScore) continue;
                best = other;
                bestScore = score;
            }
            return best;
        }

        void UpdateRoyale()
        {
            if (runtime.Health.IsDead || Time.timeScale <= 0 || Time.time < nextDecisionAt) return;
            nextDecisionAt = Time.time + decisionInterval;
            var center = -transform.position;
            center.y = 0;
            if (center.sqrMagnitude < 36) marching = false;
            bool travel = marching && trainingMode == TrainingMode.Normal;
            var next = travel ? null : PickOpponent();
            if (next != target) ClearObservation();
            target = next;
            if (trainingMode != TrainingMode.Normal) { UpdateStationaryMode(); return; }
            if (!target)
            {
                CurrentIntent = Intent.Search;
                var goal = travel ? center : center + match.Map.Zone;
                Move(goal.sqrMagnitude > 1 ? goal.normalized : Vector3.zero);
                return;
            }

            Vector3 delta = target.transform.position - transform.position;
            delta.y = 0;
            float distance = delta.magnitude;
            var forward = delta.normalized;
            var role = runtime.Definition.characterClass;
            bool archer = role == CharacterClass.Archer;
            bool mage = role == CharacterClass.Mage;
            bool ranged = archer || mage;
            var skills = runtime.Abilities;
            float reach = skills.GetEquipped(AbilitySlot.BasicAttack).range;
            float desired = ranged ? reach * (archer ? .51f : .76f) : Mathf.Min(1.4f, reach * .78f);
            if (Time.time > nextOrbitSwitch)
            {
                strafeSign *= -1;
                nextOrbitSwitch = Time.time + 1.7f;
            }
            Vector3 side = Vector3.Cross(Vector3.up, forward) * strafeSign;
            bool threatened = observed && !responseMade && Time.time >= reactAt &&
                Time.time < threatUntil && ThreatIntersectsSelf();
            CurrentIntent = distance > desired + .5f ? Intent.Approach : Intent.Orbit;
            if (threatened && ranged) Move(side - forward * .45f);
            else if (distance > desired + .5f) Move(forward + (IsAssassin() ? side * .22f : Vector3.zero));
            else if (ranged && distance < desired * .66f) Move(side * .5f - forward * (archer ? .68f : .76f));
            else Move(side * (ranged ? .58f : .28f));
            if (Time.time < nextActionAt || runtime.Motor.IsDashing) return;
            if (!skills.IsActionBusy && !skills.IsComboInProgress) runtime.Motor.FaceDirection(forward);

            bool Cast(AbilitySlot slot)
            {
                if (slot != AbilitySlot.BasicAttack && !skills.CanRecast(slot) &&
                    skills.GetCooldownRemaining(slot) > 0f) return false;
                var direction = forward;
                if (slot == AbilitySlot.Skill2 && skills.GetEquipped(slot).behavior == AbilityBehavior.MultiDash)
                    direction = (side - forward * .65f).normalized;
                if (slot == AbilitySlot.BasicAttack ? !skills.TryUse(slot) :
                    !skills.TryUseAimed(slot, direction, target.transform.position)) return false;
                CurrentIntent = Intent.Attack;
                RoyaleActions++;
                nextActionAt = Time.time + .15f;
                return true;
            }

            for (int slot = 3; slot >= 1; slot--)
                if (skills.CanRecast((AbilitySlot)slot) && Cast((AbilitySlot)slot)) return;

            if (threatened && !ranged && Cast(AbilitySlot.Skill1))
            {
                CurrentIntent = Intent.Defend;
                LastReactionAt = Time.time;
                DefensiveResponses++;
                responseMade = true;
                return;
            }
            if (Time.time < enemyGuardUntil && !ranged) return;

            var move = skills.GetEquipped(AbilitySlot.Skill2);
            var ult = skills.GetEquipped(AbilitySlot.Ultimate);
            if (ranged)
            {
                bool grapple = move.behavior == AbilityBehavior.Grapple;
                bool escape = move.behavior == AbilityBehavior.Blink;
                if (grapple && distance > 3.4f && distance <= move.range && (threatened || distance > move.range * .7f) && Cast(AbilitySlot.Skill2)) return;
                if (!grapple && (distance < 3.4f || threatened && move.behavior != AbilityBehavior.Repulsion))
                {
                    if (escape) forward = -forward;
                    if (Cast(AbilitySlot.Skill2)) return;
                    if (escape) forward = -forward;
                }
                if (distance <= (ult.behavior == AbilityBehavior.ArrowRain ? ult.range : reach) && Cast(AbilitySlot.Ultimate)) return;
                var attack = skills.GetEquipped(AbilitySlot.Skill1);
                if (distance <= (attack.behavior == AbilityBehavior.PullTrap ? attack.range : Mathf.Max(attack.range, reach * .7f)) && Cast(AbilitySlot.Skill1)) return;
            }
            else
            {
                float range = IsAssassin() ? Mathf.Max(3, ult.movementDistance) : Mathf.Max(1.8f, ult.fieldRadius * .78f);
                if (distance <= range && Cast(AbilitySlot.Ultimate)) return;
                if (distance <= Mathf.Max(move.pursuitAcquireRange, Mathf.Max(move.range, move.movementDistance)) &&
                    (distance > desired || move.behavior == AbilityBehavior.WarriorShieldCharge) && Cast(AbilitySlot.Skill2)) return;
                if (distance < 2.2f && skills.GetEquipped(AbilitySlot.Skill1).behavior == AbilityBehavior.OrbitingDaggers &&
                    Cast(AbilitySlot.Skill1)) return;
            }
            if (distance <= reach) Cast(AbilitySlot.BasicAttack);
        }
    }
}
