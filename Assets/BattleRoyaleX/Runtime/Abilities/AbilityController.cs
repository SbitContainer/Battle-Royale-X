using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BattleRoyaleX
{
    public sealed partial class AbilityController : MonoBehaviour
    {
        CharacterRuntime runtime;
        readonly Dictionary<AbilitySlot, AbilityDefinition> equipped = new Dictionary<AbilitySlot, AbilityDefinition>();
        readonly Dictionary<AbilitySlot, float> readyAt = new Dictionary<AbilitySlot, float>();

        bool returnArmed;
        Vector3 returnPosition;
        float returnExpiresAt;
        bool comboInProgress;
        bool comboQueued;
        Vector3 queuedFacing;
        float comboQueueOpensAt;
        float comboQueueClosesAt;
        float comboCounterBonus;
        float comboCounterKnockback;
        Coroutine comboRoutine;
        bool actionBusy;
        int actionSerial;

        bool chargedSequenceActive;
        int chargedSequenceRemaining;
        float chargedSequenceExpiresAt;
        AbilityDefinition chargedSequenceAbility;
        float counterExpiresAt;
        float counterBonusDamage;
        float counterKnockback;
        AbilityDefinition defenseJourney;
        float defenseJourneyUntil;
        bool defenseRedirected;
        AbilityDefinition currentAction;
        float archerOverloadUntil;
        Vector3 actionAimPoint;

        public bool IsComboInProgress => comboInProgress;
        public bool IsActionBusy => actionBusy;
        public bool IsChargedSequenceActive => chargedSequenceActive && Time.time <= chargedSequenceExpiresAt;
        public int ChargedSequenceRemaining => IsChargedSequenceActive ? chargedSequenceRemaining : 0;
        public float ChargedSequenceTimeRemaining => IsChargedSequenceActive ? Mathf.Max(0f, chargedSequenceExpiresAt - Time.time) : 0f;
        public bool HasCounterOpportunity => counterBonusDamage > 0f && Time.time <= counterExpiresAt;
        public int ResetVersion { get; private set; }
        public bool IsTitanEvolved { get; private set; }

        void Awake() => runtime = GetComponent<CharacterRuntime>();

        void Update()
        {
            UpdateAssassinEffects();
            UpdateWarriorEffects();
            if (Time.time >= defenseJourneyUntil) defenseJourney = null;
            if (huntAbility != null && (Time.time > huntExpiresAt || huntTarget == null || huntTarget.Health.IsDead)) ClearHunt();
            if (runtime != null && runtime.Health.IsDead && (actionBusy || comboInProgress || chargedSequenceActive || HasCounterOpportunity))
                ResetTransientState();
            if (chargedSequenceActive && (Time.time > chargedSequenceExpiresAt || runtime == null || runtime.Health.IsDead))
                EndChargedSequence(AbilityPhase.Completed);
            if (counterBonusDamage > 0f && Time.time > counterExpiresAt)
                ClearCounterOpportunity();
        }

        public void Initialize(CharacterDefinition definition)
        {
            ResetTransientState();
            arrowDeviation = 0;
            missSign = 1;
            equipped[AbilitySlot.BasicAttack] = definition.basicAttack;
            equipped[AbilitySlot.Skill1] = definition.GetVariant(AbilitySlot.Skill1, 0);
            equipped[AbilitySlot.Skill2] = definition.GetVariant(AbilitySlot.Skill2, 0);
            equipped[AbilitySlot.Ultimate] = definition.GetVariant(AbilitySlot.Ultimate, 0);
            readyAt.Clear();
            ClearRuntimeFlags();
        }

        public AbilityDefinition GetEquipped(AbilitySlot slot) => equipped.TryGetValue(slot, out var value) ? value : null;
        public void ReleaseBasicAttackInput() => comboQueued = false;
        public bool TryUse(AbilitySlot slot) => TryUseInternal(slot, Vector3.zero, false);
        public bool TryUse(AbilitySlot slot, Vector3 worldDirection) => TryUseInternal(slot, worldDirection, worldDirection.sqrMagnitude > 0.001f);
        public bool TryUseAimed(AbilitySlot slot, Vector3 worldDirection, Vector3 groundPoint) =>
            TryUseInternal(slot, worldDirection, worldDirection.sqrMagnitude > 0.001f, groundPoint);

        bool TryUseInternal(AbilitySlot slot, Vector3 worldDirection, bool hasDirection, Vector3? groundPoint = null)
        {
            if (runtime == null || runtime.Health == null || runtime.Health.IsDead) return false;
            AbilityDefinition ability = GetEquipped(slot);
            if (ability == null) return false;
            if (ability.behavior == AbilityBehavior.WarriorSkillCapture && CanBorrowedRecast())
                return TryBorrowedRecast(worldDirection, hasDirection);
            if (ability.behavior == AbilityBehavior.WarriorSkillCapture && HasCapturedSkill)
                return TryCastCapturedSkill(worldDirection, hasDirection, groundPoint);
            if (slot == AbilitySlot.BasicAttack && (actionBusy || runtime.Motor.IsDashing || runtime.State.BasicAttackLocked ||
                comboInProgress && (comboQueued || Time.time < comboQueueOpensAt || Time.time > comboQueueClosesAt))) return false;
            bool automatic = !hasDirection;
            CharacterRuntime assistedTarget = null;
            if (automatic)
            {
                assistedTarget = AssistTarget(ability);
                worldDirection = assistedTarget ? assistedTarget.transform.position - transform.position : runtime.Motor.InputDirection;
                worldDirection.y = 0f;
                hasDirection = worldDirection.sqrMagnitude > .001f;
            }
            if (ability.requiresSurfacePoint)
            {
                Vector3 hookDirection = hasDirection ? worldDirection : runtime.Motor.Facing;
                hookDirection.y = 0f;
                if (hookDirection.sqrMagnitude < 0.001f || !Physics.Raycast(transform.position + Vector3.up,
                    hookDirection.normalized, ability.movementDistance, ~0, QueryTriggerInteraction.Ignore)) return false;
            }
            // Movement/defense remain available to escape, but offensive actions are suppressed inside smoke.
            if (SmokeField.PreventsAttack(runtime) && IsOffensiveBehavior(ability.behavior)) return false;
            if (ability.behavior == AbilityBehavior.DaggerTeleport && CanDaggerRecast(ability))
                return TryDaggerRecast(ability);

            if (ability.behavior == AbilityBehavior.HuntSequence && IsHuntRecastReady)
                return TryHuntRecast();

            if (chargedSequenceActive && ability == chargedSequenceAbility)
                return TryChargedDashRecast(ability, worldDirection, hasDirection);

            if (TryUseV1SecondActivation(ability, worldDirection, hasDirection)) return true;

            if (slot == AbilitySlot.BasicAttack && ability.behavior == AbilityBehavior.MeleeAttack && ability.comboSteps > 1)
                return TryUseBasicCombo(ability, worldDirection, hasDirection, automatic);

            bool isBasic = slot == AbilitySlot.BasicAttack;
            if (!isBasic && actionBusy && currentAction != null && currentAction.slot == AbilitySlot.BasicAttack)
                InterruptOffensiveAction();
            if ((isBasic ? runtime.State.BasicAttackLocked : runtime.State.SkillsLocked) || actionBusy || runtime.Motor.IsDashing)
                return false;
            if (ability.behavior == AbilityBehavior.DashReturn && returnArmed && Time.time <= returnExpiresAt)
            {
                Vector3 delta = returnPosition - transform.position;
                if (delta.sqrMagnitude < 0.01f) return false;
                runtime.Defense.Deactivate();
                runtime.Motor.FaceDirection(delta);
                actionBusy = true;
                int returnId = ++actionSerial;
                StartCoroutine(ExecuteReturn(ability, delta.magnitude, returnId));
                returnArmed = false;
                return true;
            }

            float currentReadyAt = readyAt.TryGetValue(slot, out float t) ? t : 0f;
            CharacterRuntime acquired = ability.behavior == AbilityBehavior.HuntSequence || ability.behavior == AbilityBehavior.ExecutionStrike ? FindHuntTarget(ability, worldDirection) : null;
            CharacterRuntime pursuitTarget = ability.pursueTarget ? FindPursuitTarget(ability, worldDirection, hasDirection) : null;
            if ((ability.behavior == AbilityBehavior.HuntSequence || ability.behavior == AbilityBehavior.ExecutionStrike) && acquired == null) return false;
            if (ability.behavior == AbilityBehavior.ExecutionStrike) pursuitTarget = acquired;
            if ((!isBasic && Time.time < currentReadyAt) || !runtime.Energy.TrySpend(ability.energyCost)) return false;
            if (comboInProgress) CancelBasicCombo();
            if (hasDirection) runtime.Motor.FaceDirection(worldDirection);
            if (ability.behavior != AbilityBehavior.Guard && ability.behavior != AbilityBehavior.Parry)
                runtime.Defense.Deactivate();

            float cooldown = ability.cooldown;
            if (IsMovementBehavior(ability.behavior)) cooldown *= runtime.Modifiers.movementCooldownMultiplier;
            if (!isBasic) readyAt[slot] = Time.time + Mathf.Max(0f, cooldown);

            if (ability.behavior == AbilityBehavior.ChargedDashSequence || ability.behavior == AbilityBehavior.MultiDash)
                return BeginChargedSequence(ability);
            if (ability.behavior == AbilityBehavior.HuntSequence)
            {
                huntAbility = ability; huntTarget = acquired; huntExpiresAt = Time.time + ability.chargeWindow;
                return StartHuntStage(false);
            }

            actionBusy = true;
            int id = ++actionSerial;
            currentAction = ability;
            actionAimPoint = groundPoint ?? (assistedTarget != null ? assistedTarget.transform.position :
                transform.position + runtime.Motor.Facing * Mathf.Max(0f, ability.range));
            actionAimPoint.y = transform.position.y;
            actionAimPoint = AbilityAimSolution.ClampGroundPoint(transform.position, actionAimPoint, ability);
            defenseRedirected = false;
            if (ability.behavior == AbilityBehavior.Dodge)
                runtime.State.SetInvulnerable(ability.startup + ability.invulnerabilityDuration);
            CharacterVisualAnimator visuals = GetComponentInChildren<CharacterVisualAnimator>();
            if (visuals != null) visuals.PlayAbility(ability);
            CombatEvents.Raise(new CombatEventData(AbilityEventFor(ability), transform.position, runtime, runtime,
                ability.behavior == AbilityBehavior.UltimateBuff || ability.behavior == AbilityBehavior.TimedBuff ? ability.buffDuration : 0f,
                ability, AbilityPhase.Startup, id, runtime.Motor.Facing));
            StartCoroutine(Execute(ability, id, pursuitTarget, automatic));
            return true;
        }

        bool followComboInput, followQueuedInput;
        bool TryUseBasicCombo(AbilityDefinition ability, Vector3 worldDirection, bool hasDirection, bool automatic)
        {
            if (runtime.State.BasicAttackLocked || actionBusy || runtime.Motor.IsDashing) return false;
            if (comboInProgress)
            {
                if (Time.time < comboQueueOpensAt || Time.time > comboQueueClosesAt || comboQueued) return false;
                followQueuedInput = automatic;
                queuedFacing = hasDirection ? worldDirection : AssistedDirection(ability,runtime.Motor.Facing);
                comboQueued = true;
                return true;
            }
            if (!runtime.Energy.TrySpend(ability.energyCost)) return false;
            if (!hasDirection) worldDirection=AssistedDirection(ability,runtime.Motor.Facing);
            runtime.Motor.FaceDirection(worldDirection);
            runtime.Defense.Deactivate();
            comboCounterBonus = ConsumeCounterBonus();
            followComboInput = automatic;
            comboRoutine = StartCoroutine(ExecuteBasicCombo(ability));
            return true;
        }

        IEnumerator ExecuteBasicCombo(AbilityDefinition ability)
        {
            comboInProgress = true;
            int comboId = ++actionSerial;
            for (int step = 1; step <= ability.comboSteps; step++)
            {
                if (step > 1) followComboInput = followQueuedInput;
                comboQueued = false;
                CharacterVisualAnimator visuals = GetComponentInChildren<CharacterVisualAnimator>();
                if (visuals != null) visuals.PlayBasicStep(step);
                CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityAttack, transform.position, runtime, runtime,
                    step, ability, AbilityPhase.Startup, comboId, runtime.Motor.Facing));
                float startup = ComboStartup(ability, step) / BasicAttackSpeed;
                if (startup > 0f) yield return new WaitForSeconds(startup);
                if (runtime.Health.IsDead || runtime.State.IsStaggered || comboId != actionSerial) break;
                if (followComboInput) runtime.Motor.FaceDirection(AssistedDirection(ability, runtime.Motor.InputDirection));
                CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityAttack, transform.position, runtime, runtime,
                    step, ability, AbilityPhase.Active, comboId, runtime.Motor.Facing));
                SpawnMeleeHitbox(ability, ComboDamageMultiplier(ability, step), step == ability.comboSteps ? 1.08f : 1f,
                    step == 1 ? comboCounterBonus : 0f, step == 1 ? comboCounterKnockback : 0f);
                yield return new WaitForSeconds(ability.activeTime / BasicAttackSpeed);
                if (comboId != actionSerial || runtime.Health.IsDead) break;
                float recovery = ComboRecovery(ability, step) / BasicAttackSpeed;
                comboQueueOpensAt = Time.time + Mathf.Max(0f, recovery - ability.comboInputBuffer);
                comboQueueClosesAt = Time.time + recovery;
                CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityAttack, transform.position, runtime, runtime,
                    step, ability, AbilityPhase.Recovery, comboId, runtime.Motor.Facing));
                runtime.State.SetActionRecovery(true);
                yield return new WaitForSeconds(recovery);
                runtime.State.SetActionRecovery(false);
                if (!comboQueued || step == ability.comboSteps) break;
                runtime.Motor.FaceDirection(queuedFacing);
            }
            comboCounterBonus = 0f;
            comboCounterKnockback = 0f;
            comboQueued = false;
            comboInProgress = false;
            comboRoutine = null;
            runtime.State.SetActionRecovery(false);
        }

        void CancelBasicCombo()
        {
            if (comboRoutine != null) StopCoroutine(comboRoutine);
            comboRoutine = null;
            comboInProgress = comboQueued = false;
            comboCounterBonus = comboCounterKnockback = 0f;
            runtime.State.SetActionRecovery(false);
            foreach (Hitbox hit in FindObjectsByType<Hitbox>())
                if (hit.Owner == runtime && hit.Packet.ability != null && hit.Packet.ability.slot == AbilitySlot.BasicAttack)
                    hit.Cancel();
        }

        bool BeginChargedSequence(AbilityDefinition ability)
        {
            chargedSequenceActive = true;
            chargedSequenceAbility = ability;
            chargedSequenceRemaining = Mathf.Max(1, ability.chargeCount);
            chargedSequenceExpiresAt = Time.time + Mathf.Max(0.1f, ability.chargeWindow);
            CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityUltimate, transform.position, runtime, runtime,
                ability.chargeWindow, ability, AbilityPhase.Startup, ++actionSerial, runtime.Motor.Facing));
            return StartChargedDash(ability);
        }

        bool TryChargedDashRecast(AbilityDefinition ability, Vector3 worldDirection, bool hasDirection)
        {
            if (!IsChargedSequenceActive || chargedSequenceRemaining <= 0 || runtime.State.SkillsLocked || actionBusy || runtime.Motor.IsDashing)
                return false;
            if (hasDirection) runtime.Motor.FaceDirection(worldDirection);
            runtime.Defense.Deactivate();
            return StartChargedDash(ability);
        }

        bool StartChargedDash(AbilityDefinition ability)
        {
            if (chargedSequenceRemaining <= 0) return false;
            chargedSequenceRemaining--;
            actionBusy = true;
            int id = ++actionSerial;
            currentAction = ability;
            int castNumber = Mathf.Max(1, ability.chargeCount) - chargedSequenceRemaining;
            CharacterVisualAnimator visuals = GetComponentInChildren<CharacterVisualAnimator>();
            if (visuals != null) visuals.PlayChargedDash();
            CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityMove, transform.position, runtime, runtime,
                castNumber, ability, AbilityPhase.Startup, id, runtime.Motor.Facing));
            StartCoroutine(ExecuteChargedDash(ability, id, castNumber));
            return true;
        }

        IEnumerator ExecuteChargedDash(AbilityDefinition ability, int id, int castNumber)
        {
            if (ability.startup > 0f) yield return new WaitForSeconds(ability.startup);
            if (!ActionStillValid(id)) { FinishAction(id); yield break; }
            CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityMove, transform.position, runtime, runtime,
                castNumber, ability, AbilityPhase.Active, id, runtime.Motor.Facing));
            ExecuteMovement(ability, ability.movementDistance);
            while (runtime.Motor.IsDashing && !runtime.Health.IsDead) yield return null;
            if (ActionStillValid(id) && ability.recovery > 0f)
            {
                CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityMove, transform.position, runtime, runtime,
                    castNumber, ability, AbilityPhase.Recovery, id, runtime.Motor.Facing));
                runtime.State.SetActionRecovery(true);
                yield return new WaitForSeconds(ability.recovery);
                runtime.State.SetActionRecovery(false);
            }
            FinishAction(id);
            if (chargedSequenceRemaining <= 0) EndChargedSequence(AbilityPhase.Completed);
        }

        IEnumerator ExecuteReturn(AbilityDefinition ability, float distance, int id)
        {
            currentAction = ability;
            CharacterVisualAnimator visuals = GetComponentInChildren<CharacterVisualAnimator>();
            if (visuals != null) visuals.PlayAbility(ability);
            CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityMove, transform.position, runtime, runtime,
                0f, ability, AbilityPhase.Active, id, runtime.Motor.Facing));
            ExecuteMovement(ability, distance);
            while (runtime.Motor.IsDashing && !runtime.Health.IsDead) yield return null;
            if (ability.recovery > 0f)
            {
                runtime.State.SetActionRecovery(true);
                yield return new WaitForSeconds(ability.recovery);
                runtime.State.SetActionRecovery(false);
            }
            FinishAction(id);
        }

        static float ComboStartup(AbilityDefinition ability, int step) => step == 1 ? ability.startup : step == 2 ? ability.startup * 1.15f : ability.startup * 1.45f;
        static float ComboRecovery(AbilityDefinition ability, int step) => step == 1 ? ability.recovery : step == 2 ? ability.recovery * 1.12f : ability.recovery * 1.75f;
        static float ComboDamageMultiplier(AbilityDefinition ability, int step) => step == 2 ? ability.comboSecondDamageMultiplier : step == 3 ? ability.comboThirdDamageMultiplier : 1f;

        static CombatEventKind AbilityEventFor(AbilityDefinition ability)
        {
            if (ability.slot == AbilitySlot.Ultimate) return CombatEventKind.AbilityUltimate;
            switch (ability.behavior)
            {
                case AbilityBehavior.Guard:
                case AbilityBehavior.Parry:
                case AbilityBehavior.SmokeEscape: return CombatEventKind.AbilityGuard;
                case AbilityBehavior.OrbitingDaggers: return CombatEventKind.AbilityGuard;
                case AbilityBehavior.WarriorFortress:
                case AbilityBehavior.WarriorSkillCapture: return CombatEventKind.AbilityGuard;
                case AbilityBehavior.WarriorShieldCharge:
                case AbilityBehavior.WarriorPursuitStrike:
                case AbilityBehavior.WarriorPursuitLong: return CombatEventKind.AbilityMove;
                case AbilityBehavior.Dodge:
                case AbilityBehavior.Dash:
                case AbilityBehavior.DashThrough:
                case AbilityBehavior.DashReturn:
                case AbilityBehavior.Blink:
                case AbilityBehavior.CloneTeleport:
                case AbilityBehavior.MultiDash:
                case AbilityBehavior.ChargedDashSequence:
                case AbilityBehavior.HuntSequence: return CombatEventKind.AbilityMove;
                case AbilityBehavior.Grapple: return CombatEventKind.AbilityMove;
                case AbilityBehavior.TimedBuff:
                case AbilityBehavior.UltimateBuff:
                case AbilityBehavior.ComboProjectileUltimate: return CombatEventKind.AbilityUltimate;
                default: return CombatEventKind.AbilityAttack;
            }
        }

        internal static bool IsMovementBehavior(AbilityBehavior behavior)
        {
            if (behavior == AbilityBehavior.WarriorShieldCharge || behavior == AbilityBehavior.WarriorPursuitStrike ||
                behavior == AbilityBehavior.WarriorPursuitLong) return true;
            return behavior == AbilityBehavior.Dodge || behavior == AbilityBehavior.Dash ||
                behavior == AbilityBehavior.DashThrough || behavior == AbilityBehavior.DashReturn ||
                behavior == AbilityBehavior.Blink || behavior == AbilityBehavior.CloneTeleport ||
                behavior == AbilityBehavior.MultiDash || behavior == AbilityBehavior.ChargedDashSequence ||
                behavior == AbilityBehavior.HuntSequence || behavior == AbilityBehavior.Grapple ||
                behavior == AbilityBehavior.DaggerTeleport || behavior == AbilityBehavior.ExecutionStrike;
        }

        static bool IsOffensiveBehavior(AbilityBehavior behavior)
        {
            if (behavior == AbilityBehavior.WarriorShieldCharge || behavior == AbilityBehavior.WarriorPursuitStrike ||
                behavior == AbilityBehavior.WarriorPursuitLong || behavior == AbilityBehavior.WarriorGroundBlast ||
                behavior == AbilityBehavior.WarriorGroundField || behavior == AbilityBehavior.WarriorGroundWaves) return true;
            return behavior == AbilityBehavior.MeleeAttack || behavior == AbilityBehavior.ProjectileAttack ||
                behavior == AbilityBehavior.SeekingProjectile || behavior == AbilityBehavior.MultiShot ||
                behavior == AbilityBehavior.AreaAttack || behavior == AbilityBehavior.SlowField ||
                behavior == AbilityBehavior.PullTrap || behavior == AbilityBehavior.Repulsion ||
                behavior == AbilityBehavior.ComboProjectileUltimate || behavior == AbilityBehavior.UltimateBuff ||
                behavior == AbilityBehavior.TimedBuff || behavior == AbilityBehavior.HuntSequence ||
                behavior == AbilityBehavior.ChargedDashSequence || behavior == AbilityBehavior.MultiDash ||
                behavior == AbilityBehavior.ArrowRain || behavior == AbilityBehavior.Grapple ||
                behavior == AbilityBehavior.ExecutionStrike || behavior == AbilityBehavior.DaggerTeleport ||
                behavior == AbilityBehavior.OrbitingDaggers;
        }

        float arrowDeviation;
        int missSign = 1;
        internal static float ArcherPrecision(float distance) =>
            Mathf.Lerp(1f, .6f, Mathf.InverseLerp(5f, 15f, distance));

        // Count only arrows actually fired. Holding the button cannot reroll the shot every frame.
        void AimAtRelease(AbilityDefinition ability)
        {
            var target = AssistTarget(ability);
            var delta = target ? target.transform.position - transform.position : runtime.Motor.InputDirection;
            delta.y = 0f;
            if (target && ability.abilityId == "Archer_Basic" && Time.time >= archerOverloadUntil)
            {
                float distance = delta.magnitude;
                arrowDeviation += 1f - ArcherPrecision(distance);
                if (arrowDeviation >= .99999f)
                {
                    arrowDeviation = Mathf.Max(0, arrowDeviation - 1f);
                    delta += Vector3.Cross(Vector3.up, delta.normalized) * (missSign * 1.45f);
                    missSign *= -1;
                }
            }
            runtime.Motor.FaceDirection(delta);
        }

        IEnumerator Execute(AbilityDefinition ability, int id, CharacterRuntime pursuitTarget, bool automatic = false)
        {
            float speed = ability.slot == AbilitySlot.BasicAttack ? BasicAttackSpeed : 1f;
            if (ability.startup > 0f) yield return new WaitForSeconds(ability.startup / speed);
            if (!ActionStillValid(id)) { FinishAction(id); yield break; }
            if (automatic && !AbilityAimSolution.IsGroundTarget(ability) && !pursuitTarget) AimAtRelease(ability);
            CombatEvents.Raise(new CombatEventData(AbilityEventFor(ability), transform.position, runtime, runtime,
                ability.behavior == AbilityBehavior.UltimateBuff || ability.behavior == AbilityBehavior.TimedBuff ? ability.buffDuration : 0f,
                ability, AbilityPhase.Active, id, runtime.Motor.Facing));
            switch (ability.behavior)
            {
                case AbilityBehavior.WarriorFortress: BeginWarriorFortress(ability); break;
                case AbilityBehavior.WarriorSkillCapture: BeginWarriorCapture(ability); break;
                case AbilityBehavior.WarriorShieldCharge:
                case AbilityBehavior.WarriorPursuitStrike:
                case AbilityBehavior.WarriorPursuitLong: yield return ExecuteWarriorMovement(ability, pursuitTarget, id); break;
                case AbilityBehavior.WarriorGroundBlast:
                case AbilityBehavior.WarriorGroundField:
                case AbilityBehavior.WarriorGroundWaves: BeginWarriorGroundEffect(ability); break;
                case AbilityBehavior.MeleeAttack: SpawnMeleeHitbox(ability, 1f, 1f, ConsumeCounterBonus()); break;
                case AbilityBehavior.ExecutionStrike: yield return ExecuteExecution(ability, pursuitTarget, id); break;
                case AbilityBehavior.DaggerTeleport: ThrowTeleportDagger(ability); break;
                case AbilityBehavior.OrbitingDaggers: BeginOrbitingDaggers(ability); break;
                case AbilityBehavior.ProjectileAttack: SpawnProjectileHitbox(ability); break;
                case AbilityBehavior.SeekingProjectile: SpawnSeekingProjectile(ability); break;
                case AbilityBehavior.MultiShot: SpawnMultiShot(ability); break;
                case AbilityBehavior.AreaAttack:
                    if (ability.activeTime > 0.5f)
                    {
                        GameObject areaVisual = new GameObject("AreaPresentation_" + ability.abilityId);
                        areaVisual.transform.position = GroundCastPosition(ability);
                        areaVisual.AddComponent<AreaCastPresentation>();
                        areaVisual.AddComponent<OwnedAbilityEffect>().Configure(runtime, ability);
                        Destroy(areaVisual, ability.activeTime);
                        yield return ExecuteAreaPulses(ability);
                    }
                    else SpawnAreaHitbox(ability);
                    break;
                case AbilityBehavior.SlowField: SpawnSlowField(ability); break;
                case AbilityBehavior.PullTrap: SpawnPullField(ability); break;
                case AbilityBehavior.ArrowRain: SpawnArrowRain(ability); break;
                case AbilityBehavior.Grapple:
                    yield return ExecuteGrapple(ability);
                    break;
                case AbilityBehavior.Repulsion: SpawnAreaHitbox(ability); break;
                case AbilityBehavior.Guard:
                case AbilityBehavior.Parry:
                    runtime.Defense.Activate(ability.defenseKind, ability.defenseDuration, ability.perfectWindow,
                        ability.damageReduction, ability.specialInteractionCooldown, ability);
                    if (IsWarrior && ability.behavior == AbilityBehavior.Guard)
                        BeginWarriorGuardPresentation(ability);
                    FinishAction(id);
                    yield break;
                case AbilityBehavior.Dodge:
                    defenseJourney = ability.slot == AbilitySlot.Defense ? ability : null;
                    defenseJourneyUntil = Time.time + ability.defenseDuration;
                    ExecuteMovement(ability, ability.movementDistance, pursuitTarget: pursuitTarget);
                    while (runtime.Motor.IsDashing && !runtime.Health.IsDead) yield return null;
                    break;
                case AbilityBehavior.SmokeEscape:
                    ElementAura.Tint(SmokeField.Spawn(transform.position, ability.smokeRadius, ability.smokeDuration, true).gameObject,runtime,ability);
                    break;
                case AbilityBehavior.Dash:
                case AbilityBehavior.DashThrough:
                    Vector3 castFacing = runtime.Motor.Facing;
                    if (ability.fireProjectileOnMove) SpawnV1Projectile(ability, castFacing, 1f, 1f);
                    if (ability.abilityId == "Archer_S2_A")
                    {
                        CharacterVisualAnimator visual = GetComponentInChildren<CharacterVisualAnimator>();
                        if (visual != null) gameObject.AddComponent<ArcherBackflipVisual>().Begin(visual.transform,
                            ability.movementDuration + 0.08f);
                    }
                    if (ability.reverseMovement) runtime.Motor.FaceDirection(-castFacing);
                    ExecuteMovement(ability, ability.movementDistance, pursuitTarget: pursuitTarget);
                    while (runtime.Motor.IsDashing && !runtime.Health.IsDead) yield return null;
                    if (ability.reverseMovement) runtime.Motor.FaceDirection(castFacing);
                    if (ActionStillValid(id) && ability.speedBonusDuration > 0f)
                        runtime.ApplyMovementSpeedBonus(ability.speedBonusMultiplier, ability.speedBonusDuration);
                    break;
                case AbilityBehavior.DashReturn:
                    returnPosition = transform.position;
                    returnExpiresAt = Time.time + ability.returnWindow;
                    returnArmed = true;
                    ExecuteMovement(ability, ability.movementDistance);
                    while (runtime.Motor.IsDashing && !runtime.Health.IsDead) yield return null;
                    break;
                case AbilityBehavior.Blink:
                    MageSoulEcho.Create(runtime);
                    ExecuteMovement(ability, ability.movementDistance);
                    while (runtime.Motor.IsDashing && !runtime.Health.IsDead) yield return null;
                    break;
                case AbilityBehavior.CloneTeleport:
                    BeginCloneTeleport(ability);
                    break;
                case AbilityBehavior.ComboProjectileUltimate:
                    BeginMageConvergence(ability);
                    break;
                case AbilityBehavior.UltimateBuff:
                case AbilityBehavior.TimedBuff:
                    if (ability.damage > 0f) SpawnAreaHitbox(ability);
                    runtime.ApplyTimedModifiers(ability.ToRuntimeModifiers(), ability.buffDuration);
                    if (ability.abilityId == "Archer_Ult_B") archerOverloadUntil = Time.time + ability.buffDuration;
                    break;
            }
            if (ability.slot == AbilitySlot.BasicAttack && ActionStillValid(id))
                yield return new WaitForSeconds(ability.activeTime / speed);
            if (ActionStillValid(id) && ability.recovery > 0f)
            {
                runtime.State.SetActionRecovery(true);
                yield return new WaitForSeconds(ability.recovery / speed);
                runtime.State.SetActionRecovery(false);
            }
            FinishAction(id);
        }

        bool ActionStillValid(int id) => id == actionSerial && runtime != null && runtime.Health != null && !runtime.Health.IsDead;

        IEnumerator ExecuteAreaPulses(AbilityDefinition ability)
        {
            float elapsed = 0f;
            while (elapsed < ability.activeTime && runtime != null && !runtime.Health.IsDead)
            {
                SpawnAreaHitbox(ability);
                float wait = Mathf.Min(0.5f, ability.activeTime - elapsed);
                elapsed += wait;
                if (wait > 0f) yield return new WaitForSeconds(wait);
            }
        }

        CharacterRuntime FindPursuitTarget(AbilityDefinition ability, Vector3 requestedDirection, bool hasDirection)
        {
            if (ability == null || !ability.pursueTarget || ability.pursuitAcquireRange <= 0f) return null;
            Vector3 aim = hasDirection ? requestedDirection : runtime.Motor.Facing;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.001f) aim = runtime.Motor.Facing;
            aim.Normalize();
            CharacterRuntime best = null;
            float bestDistance = ability.pursuitAcquireRange * ability.pursuitAcquireRange;
            foreach (CharacterRuntime candidate in FindObjectsByType<CharacterRuntime>())
            {
                if (candidate == null || candidate == runtime || candidate.TeamId == runtime.TeamId ||
                    candidate.TeamId == TeamId.Neutral || candidate.Health == null || candidate.Health.IsDead) continue;
                Vector3 delta = candidate.transform.position - transform.position;
                delta.y = 0f;
                float sqr = delta.sqrMagnitude;
                if (sqr < 0.01f || sqr > bestDistance || Vector3.Dot(aim, delta.normalized) < 0.15f) continue;
                if (candidate.Abilities.IsExecutionHidden || ArcaneDemoObject.Conceals(transform.position, candidate.transform.position) || SmokeField.BlocksSight(transform.position, candidate.transform.position)) continue;
                best = candidate;
                bestDistance = sqr;
            }
            return best;
        }

        Vector3 PursuitDestination(CharacterRuntime target, float stopDistance)
        {
            if (target == null || target.Health == null || target.Health.IsDead ||
                target.Abilities.IsExecutionHidden || SmokeField.BlocksSight(transform.position, target.transform.position)) return transform.position;
            Vector3 delta = target.transform.position - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude <= stopDistance * stopDistance) return transform.position;
            return target.transform.position - delta.normalized * stopDistance;
        }
        void FinishAction(int id)
        {
            if (id != actionSerial) return;
            actionBusy = false;
            runtime.State.SetActionRecovery(false);
            if (currentAction != null)
                CombatEvents.Raise(new CombatEventData(AbilityEventFor(currentAction), transform.position, runtime, runtime,
                    ability: currentAction, phase: AbilityPhase.Completed, actionId: id));
            currentAction = null;
        }

        public void InterruptOffensiveAction()
        {
            CancelBasicCombo();
            if (!actionBusy) return;
            actionSerial++;
            runtime.Motor.CancelDash();
            foreach (Hitbox hit in FindObjectsByType<Hitbox>())
                if (hit != null && hit.Owner == runtime) hit.Cancel();
            actionBusy = false;
            currentAction = null;
            runtime.State.SetActionRecovery(false);
        }

        public bool TryDefensiveRedirect(CharacterRuntime attacker, bool parried)
        {
            AbilityDefinition defense = parried ? runtime.Defense.ActiveAbility : defenseJourney;
            if (defense == null || !defense.redirectOnDefense || defenseRedirected || attacker == null ||
                attacker.TeamId == runtime.TeamId || runtime.Health.IsDead || attacker.Health.IsDead) return false;
            Vector3 delta = attacker.transform.position - transform.position;
            delta.y = 0f;
            // Only a nearby physical exchange redirects the character; distant projectiles cannot teleport him.
            if (delta.magnitude > defense.redirectDistance - 3f) return false;
            if (!parried && Time.time >= defenseJourneyUntil) return false;
            defenseRedirected = true;
            defenseJourney = null;
            Vector3 direction = delta.sqrMagnitude > 0.01f ? delta.normalized : -runtime.Motor.Facing;
            float distance = Mathf.Min(defense.redirectDistance, delta.magnitude + 4f);
            {
                runtime.Motor.CancelDash();
                CancelBasicCombo();
                runtime.Motor.FaceDirection(direction);
                runtime.Defense.Deactivate();
                actionBusy = true;
                currentAction = defense;
                StartCoroutine(ExecuteDefensiveRedirect(defense, distance, ++actionSerial));
            }
            CombatEvents.Raise(new CombatEventData(CombatEventKind.DefenseRedirect, transform.position, runtime, attacker,
                ability: defense, phase: AbilityPhase.Active, actionId: actionSerial, direction: direction));
            return true;
        }

        IEnumerator ExecuteDefensiveRedirect(AbilityDefinition defense, float distance, int id)
        {
            // Defer past ResolveAttack: never recurse into physics resolution inside the incoming contact.
            yield return null;
            if (!ActionStillValid(id)) { FinishAction(id); yield break; }
            ExecuteMovement(defense, distance, defense.redirectDuration, true);
            while (runtime.Motor.IsDashing && !runtime.Health.IsDead) yield return null;
            yield return new WaitForSeconds(defense.recovery);
            FinishAction(id);
        }

        void ExecuteMovement(AbilityDefinition ability, float distance, float durationOverride = 0f, bool reactive = false,
            CharacterRuntime pursuitTarget = null)
        {
            if (runtime.Motor.IsDashing) return;
            float duration = durationOverride > 0f ? durationOverride : ability.movementDuration;
            float travelDistance = distance;
            System.Func<Vector3> destination = null;
            if (pursuitTarget != null && ability.pursueTarget)
            {
                duration = Mathf.Max(0.1f, ability.pursuitMaxDuration);
                travelDistance = Mathf.Max(distance, ability.pursuitSpeed * duration);
                destination = () => PursuitDestination(pursuitTarget, Mathf.Max(0.1f, ability.pursuitStopDistance));
            }
            Hitbox sweep = null;
            if (ability.damage > 0f && ability.movementDealsDamage &&
                (ability.slot != AbilitySlot.Skill1 || reactive))
            {
                GameObject go = new GameObject("MovementHit_" + ability.abilityId);
                go.transform.position = transform.position;
                sweep = go.AddComponent<Hitbox>();
                DamagePacket packet = new DamagePacket(runtime, ability, runtime.Motor.Facing) { clashable = false };
                sweep.Configure(runtime, packet, Vector3.one, duration + ability.redirectDuration + 0.2f);
                go.GetComponent<Collider>().enabled = false;
            }
            runtime.Motor.Dash(travelDistance, duration, ability.passThroughCharacters,
                reactive ? duration : ability.invulnerabilityDuration, (from, to) =>
                {
                    if (sweep == null || sweep.Cancelled) return;
                    Vector3 travelled = to - from;
                    if (travelled.sqrMagnitude > 0.0001f)
                    {
                        DamagePacket updated = sweep.Packet;
                        updated.direction = travelled.normalized;
                        sweep.UpdatePacket(updated);
                    }
                    sweep.transform.position = to;
                    CharacterController ownController = GetComponent<CharacterController>();
                    float skin = ownController != null ? ownController.skinWidth : 0.08f;
                    var collisions=Physics.OverlapCapsule(from + Vector3.up, to + Vector3.up,
                        Mathf.Max(0.35f, ability.width * 0.5f) + skin * 2f, ~0, QueryTriggerInteraction.Collide);
                    foreach(var collider in collisions) sweep.ResolveTravelContact(collider);
                    foreach(var collider in collisions)
                        sweep.TryResolveHurtbox(collider.GetComponent<Hurtbox>());
                }, destination);
        }

        void SpawnMeleeHitbox(AbilityDefinition ability, float damageMultiplier = 1f, float rangeMultiplier = 1f, float bonusDamage = 0f, float counterPush = 0f)
        {
            GameObject go = new GameObject($"Hitbox_{ability.displayName}");
            float range = ability.range * rangeMultiplier;
            go.transform.position = transform.position + runtime.Motor.Facing * Mathf.Max(0.2f, range * 0.5f);
            go.transform.rotation = Quaternion.LookRotation(runtime.Motor.Facing, Vector3.up);
            go.layer = gameObject.layer;
            Hitbox hitbox = go.AddComponent<Hitbox>();
            DamagePacket packet = new DamagePacket(runtime, ability, runtime.Motor.Facing);
            packet.damage = packet.damage * damageMultiplier + bonusDamage * runtime.Modifiers.damageMultiplier;
            packet.knockback *= damageMultiplier;
            if (IsWarrior && ability.slot == AbilitySlot.BasicAttack) packet.knockback = 0f;
            packet.isCounter = bonusDamage > 0f || counterPush > 0f;
            if (packet.isCounter) packet.knockback = Mathf.Max(packet.knockback, counterPush);
            hitbox.Configure(runtime, packet, new Vector3(ability.width, ability.height, range),
                ability.activeTime / (ability.slot == AbilitySlot.BasicAttack ? BasicAttackSpeed : 1f));
        }

        Hitbox SpawnProjectileHitbox(AbilityDefinition ability)
        {
            GameObject go = new GameObject($"Projectile_{ability.displayName}");
            go.transform.position = transform.position + runtime.Motor.Facing * 1.1f + Vector3.up * 0.8f;
            go.transform.rotation = Quaternion.LookRotation(runtime.Motor.Facing, Vector3.up);
            Hitbox hitbox = go.AddComponent<Hitbox>();
            DamagePacket packet = new DamagePacket(runtime, ability, runtime.Motor.Facing);
            float lifetime = ability.range > 0f ? Mathf.Max(0.15f, ability.range /
                Mathf.Max(0.1f, ability.projectileSpeed)) : 4f;
            hitbox.Configure(runtime, packet, new Vector3(ability.width, ability.height, Mathf.Max(0.5f, ability.width)), lifetime);
            ProjectileHitboxMover mover = go.AddComponent<ProjectileHitboxMover>();
            mover.direction = runtime.Motor.Facing;
            mover.speed = ability.projectileSpeed;
            mover.maxLifetime = lifetime;
            if (runtime.Definition != null && runtime.Definition.characterClass == CharacterClass.Mage &&
                ability.slot == AbilitySlot.BasicAttack)
            {
                SeekingProjectileMover bend = go.AddComponent<SeekingProjectileMover>();
                bend.Configure(runtime, ability.projectileSpeed, ability.turnRate, lifetime, 20f, ability.range);
            }
            if (ability.abilityId == "Archer_Basic" && Time.time < archerOverloadUntil)
            {
                SeekingProjectileMover bend = go.AddComponent<SeekingProjectileMover>();
                bend.Configure(runtime, ability.projectileSpeed, 220f, lifetime, 25f, ability.range);
            }
            if (ability.abilityId == "Archer_S1_B")
            {
                go.AddComponent<ArcherDistanceDamage>().Configure(ability.range);
                ArcaneLightning.Arrow(go, packet.element, ability.width);
            }
            go.AddComponent<ProjectileInteractionState>();
            go.AddComponent<OwnedAbilityEffect>().Configure(runtime, ability);
            return hitbox;
        }

        void SpawnAreaHitbox(AbilityDefinition ability)
        {
            Vector3 center = ability.behavior == AbilityBehavior.Repulsion ? transform.position : GroundCastPosition(ability);
            GameObject go = new GameObject($"Area_{ability.displayName}");
            go.transform.position = center;
            Hitbox hitbox = go.AddComponent<Hitbox>();
            DamagePacket packet = new DamagePacket(runtime, ability, runtime.Motor.Facing);
            float radius = Mathf.Max(0.25f, ability.explosionRadius);
            hitbox.Configure(runtime, packet, Vector3.one * 0.1f, ability.activeTime);
            go.GetComponent<Collider>().enabled = false;
            foreach (Collider collider in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Collide))
            {
                if (ability.behavior == AbilityBehavior.Repulsion)
                {
                    Vector3 away = collider.transform.position - center; away.y = 0f;
                    if (away.sqrMagnitude > 0.001f)
                    { packet.direction = away.normalized; hitbox.UpdatePacket(packet); }
                }
                hitbox.TryResolveHurtbox(collider.GetComponent<Hurtbox>());
            }
        }

        public void GrantCounterOpportunity(AbilityDefinition defendedWith = null)
        {
            AbilityDefinition defense = defendedWith != null ? defendedWith : GetEquipped(AbilitySlot.Defense);
            if (defense == null || defense.counterBonusDamage <= 0f || defense.counterWindow <= 0f) return;
            counterBonusDamage = defense.counterBonusDamage;
            counterKnockback = defense.counterKnockback;
            counterExpiresAt = Time.time + defense.counterWindow;
            CombatEvents.Raise(new CombatEventData(CombatEventKind.CounterReady, transform.position, runtime, runtime,
                defense.counterWindow, defense));
        }

        float ConsumeCounterBonus()
        {
            if (!HasCounterOpportunity) { ClearCounterOpportunity(); return 0f; }
            float result = counterBonusDamage;
            comboCounterKnockback = counterKnockback;
            ClearCounterOpportunity();
            return result;
        }

        void ClearCounterOpportunity() { counterBonusDamage = counterKnockback = 0f; counterExpiresAt = 0f; }

        void EndChargedSequence(AbilityPhase phase)
        {
            if (!chargedSequenceActive) return;
            AbilityDefinition ended = chargedSequenceAbility;
            chargedSequenceActive = false;
            chargedSequenceRemaining = 0;
            chargedSequenceExpiresAt = 0f;
            chargedSequenceAbility = null;
            CombatEvents.Raise(new CombatEventData(CombatEventKind.AbilityUltimate, transform.position, runtime, runtime,
                0f, ended, phase, actionSerial, runtime != null && runtime.Motor != null ? runtime.Motor.Facing : Vector3.forward));
        }

        public void ResetTransientState()
        {
            ResetVersion++;
            archerOverloadUntil = 0f;
            ClearAssassinEffects();
            ClearWarriorEffects();
            StopAllCoroutines();
            actionSerial++;
            foreach (Hitbox hitbox in FindObjectsByType<Hitbox>())
            {
                if (hitbox != null && hitbox.Owner == runtime)
                {
                    hitbox.Cancel();
                    Destroy(hitbox.gameObject);
                }
            }
            foreach (OwnedAbilityEffect effect in FindObjectsByType<OwnedAbilityEffect>())
                if (effect != null && effect.Owner == runtime && effect.gameObject != gameObject)
                    Destroy(effect.gameObject);
            CloneTeleportController clones = GetComponent<CloneTeleportController>();
            if (clones != null) clones.Cancel();
            MageConvergenceController convergence = GetComponent<MageConvergenceController>();
            if (convergence != null) convergence.Cancel();
            if (runtime != null)
            {
                if (runtime.Motor != null) runtime.Motor.ResetTransientState();
                if (runtime.Defense != null) runtime.Defense.ResetTransientState();
                if (runtime.State != null) runtime.State.ResetTransientState();
                runtime.CancelTimedModifiers();
            }
            ClearRuntimeFlags();
        }

        void ClearRuntimeFlags()
        {
            returnArmed = false;
            comboInProgress = comboQueued = false;
            comboCounterBonus = 0f;
            comboCounterKnockback = 0f;
            comboRoutine = null;
            currentAction = defenseJourney = null;
            defenseJourneyUntil = 0f;
            ClearHunt();
            defenseRedirected = false;
            actionBusy = false;
            if (runtime != null && runtime.State != null) runtime.State.SetActionRecovery(false);
            chargedSequenceActive = false;
            chargedSequenceRemaining = 0;
            chargedSequenceExpiresAt = 0f;
            chargedSequenceAbility = null;
            ClearCounterOpportunity();
        }

        public bool EquipVariation(AbilityDefinition variation)
        {
            if (variation == null || variation.slot == AbilitySlot.BasicAttack) return false;
            if (variation.classRestricted && runtime.Definition != null && runtime.Definition.characterClass != variation.requiredClass) return false;
            if (GetEquipped(variation.slot) != variation)
            {
                CancelAssassinSlot(variation.slot);
                var echoes = GetComponent<CloneTeleportController>();
                if (echoes && echoes.Ability && echoes.Ability.slot == variation.slot) echoes.Cancel();
            }
            if (GetEquipped(variation.slot) != variation) ClearWarriorEffects();
            if (variation.slot == AbilitySlot.Ultimate) { EndChargedSequence(AbilityPhase.Cancelled); ClearHunt(); }
            if (variation.behavior == AbilityBehavior.Guard || variation.behavior == AbilityBehavior.Parry ||
                variation.behavior == AbilityBehavior.Dodge || variation.behavior == AbilityBehavior.SmokeEscape)
            { runtime.Defense.Deactivate(); defenseJourney = null; ClearCounterOpportunity(); }
            equipped[variation.slot] = variation;
            CombatEvents.Raise(new CombatEventData(CombatEventKind.VariationSwap, transform.position, runtime, runtime,
                ability: variation));
            return true;
        }

        public bool EquipLabVariation(AbilityDefinition variation)
        {
            if (variation == null || (variation.classRestricted && runtime.Definition.characterClass != variation.requiredClass)) return false;
            ResetTransientState();
            if (!EquipVariation(variation)) return false;
            readyAt[variation.slot] = 0f;
            return true;
        }

        public bool EquipLabVariation(AbilitySlot slot, int variantIndex)
        {
            AbilityDefinition variation = runtime != null && runtime.Definition != null
                ? runtime.Definition.GetVariant(slot, variantIndex) : null;
            return variation != null && EquipLabVariation(variation);
        }

        public void SetTitanEvolved(bool active)
        {
            IsTitanEvolved = active;
            AbilityDefinition ultimate = GetEquipped(AbilitySlot.Ultimate);
            CombatEvents.Raise(new CombatEventData(CombatEventKind.VariationSwap, transform.position,
                runtime, runtime, active ? 1f : 0f, ultimate));
        }

        public float GetCooldownRemaining(AbilitySlot slot)
        {
            if (slot == AbilitySlot.BasicAttack) return 0f;
            float t = readyAt.TryGetValue(slot, out float value) ? value : 0f;
            return Mathf.Max(0f, t - Time.time);
        }

        public void ReduceAllCooldowns(float seconds)
        {
            if (seconds <= 0f) return;
            var keys = new List<AbilitySlot>(readyAt.Keys);
            foreach (var key in keys) readyAt[key] = Mathf.Max(Time.time, readyAt[key] - seconds);
        }

        public void ResetCooldowns()
        {
            readyAt.Clear();
        }
    }
}
