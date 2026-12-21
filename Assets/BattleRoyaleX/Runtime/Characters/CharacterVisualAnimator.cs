using UnityEngine;

namespace BattleRoyaleX
{
    [DisallowMultipleComponent]
    public sealed class CharacterVisualAnimator : MonoBehaviour
    {
        static readonly int MoveAmountHash = Animator.StringToHash("MoveAmount");
        static readonly int Attack1Hash = Animator.StringToHash("Attack1");
        static readonly int Attack2Hash = Animator.StringToHash("Attack2");
        static readonly int Attack3Hash = Animator.StringToHash("Attack3");
        static readonly int DefenseHash = Animator.StringToHash("Defense");
        static readonly int MoveAssassinHash = Animator.StringToHash("MoveAssassin");
        static readonly int MoveWarriorHash = Animator.StringToHash("MoveWarrior");
        static readonly int UltimateDashHash = Animator.StringToHash("UltimateDash");
        static readonly int UltimateAssassinHash = Animator.StringToHash("UltimateAssassin");
        static readonly int UltimateWarriorHash = Animator.StringToHash("UltimateWarrior");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int DeadHash = Animator.StringToHash("Dead");

        Animator animator;
        CharacterRuntime runtime;
        enum Gesture { None, Slash, Spell, Draw, Charge }
        Gesture gesture;
        int gestureAction, comboStep;
        float started, windup, released, recovery;
        bool highShot;
        LineRenderer bowString;
        Vector3 stringTip;
        void Awake()
        {
            runtime = GetComponentInParent<CharacterRuntime>();
            animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (animator != null) animator.applyRootMotion = false;
        }

        void OnEnable() => CombatEvents.Raised += OnCombatEvent;
        void OnDisable()
        {
            CombatEvents.Raised -= OnCombatEvent;
            EndGesture();
        }

        void Update()
        {
            if (animator == null || runtime == null) return;
            float moveAmount = runtime.Motor != null ? runtime.Motor.MovementAmount : 0f;
            animator.SetFloat(MoveAmountHash, moveAmount, moveAmount > 0f ? 0.08f : 0.035f, Time.deltaTime);
            animator.SetBool(DeadHash, runtime.Health != null && runtime.Health.IsDead);
        }

        public void PlayBasicStep(int step)
        {
            if (animator == null || IsArcher) return;
            int attack = step <= 1 ? Attack1Hash : step == 2 ? Attack2Hash : Attack3Hash;
            // Any State cannot re-enter itself. A second cast can arrive before the first clip exits.
            if (animator.isInitialized && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == attack)
            {
                animator.ResetTrigger(attack);
                animator.CrossFadeInFixedTime(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, .045f, 0, 0f);
            }
            else animator.SetTrigger(attack);
        }

        bool IsArcher => runtime != null && runtime.Definition != null && runtime.Definition.characterClass == CharacterClass.Archer;

        void BeginGesture(CombatEventData data)
        {
            EndGesture();
            AbilityDefinition skill = data.ability;
            CharacterClass role = runtime.Definition.characterClass;
            bool basic = skill.slot == AbilitySlot.BasicAttack;
            highShot = skill.behavior == AbilityBehavior.ArrowRain;
            if (IsArcher && (skill.attackKind == AttackKind.Projectile || highShot)) gesture = Gesture.Draw;
            else if (role == CharacterClass.Mage && skill.behavior != AbilityBehavior.Blink) gesture = Gesture.Spell;
            else if (skill.behavior == AbilityBehavior.WarriorGroundBlast || skill.behavior == AbilityBehavior.WarriorGroundField ||
                     skill.behavior == AbilityBehavior.WarriorGroundWaves) gesture = Gesture.Charge;
            else if (basic && skill.behavior == AbilityBehavior.MeleeAttack) gesture = Gesture.Slash;
            else return;

            gestureAction = data.actionId;
            comboStep = gesture == Gesture.Slash ? Mathf.Clamp((int)data.value, 1, 3) : 1;
            float speed = basic ? runtime.Abilities.BasicAttackSpeed : 1f;
            started = Time.time;
            windup = Mathf.Max(.04f, skill.startup / speed);
            released = float.PositiveInfinity;
            recovery = Mathf.Clamp((skill.activeTime + skill.recovery * .75f) / speed, .14f, .32f);
        }

        void EndGesture()
        {
            gesture = Gesture.None;
            if (bowString == null) return;
            bowString.positionCount = 2;
            bowString.SetPosition(1, stringTip);
            bowString = null;
        }

        // Body accents are layered over the evaluated clip. Only the combat event releases the pose.
        void LateUpdate()
        {
            if (gesture == Gesture.None) return;
            float elapsed = Time.time - started;
            float after = Time.time - released;
            if (runtime == null || runtime.Health == null || runtime.Health.IsDead || runtime.Abilities == null ||
                runtime.Abilities.PresentationActionId != gestureAction ||
                (gesture == Gesture.Slash && !runtime.Abilities.IsComboInProgress && !runtime.Abilities.IsActionBusy) ||
                (gesture == Gesture.Draw && runtime.Motor != null && runtime.Motor.IsDashing) ||
                after >= recovery || elapsed > windup * 2f + 1f)
            {
                EndGesture();
                return;
            }
            if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized || !animator.isHuman || Time.deltaTime <= 0f) return;
            Transform chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null) return;
            Vector3 forward = runtime.transform.forward, side = runtime.transform.right;
            float prepare = Smooth(elapsed / windup);
            float strike = Smooth(after / (gesture == Gesture.Slash ? .065f : .095f));
            float weight = Smooth(elapsed / Mathf.Min(.1f, windup)) * (1f - Smooth((after / recovery - .35f) / .65f));
            float pitch, twist;
            switch (gesture)
            {
                case Gesture.Slash:
                    bool quick = runtime.Definition.characterClass == CharacterClass.Assassin;
                    float power = comboStep == 3 ? 1.3f : 1f;
                    pitch = Mathf.Lerp(-3f * prepare, quick ? 9f : 6f, strike) * power;
                    twist = Mathf.Lerp(-10f * prepare, quick ? 16f : 12f, strike) * (comboStep == 2 ? -1f : 1f);
                    break;
                case Gesture.Charge:
                    pitch = Mathf.Lerp(-9f * prepare, 13f, strike);
                    twist = 0f;
                    break;
                case Gesture.Spell:
                    pitch = Mathf.Lerp(-6f * prepare, 8f, strike);
                    twist = Mathf.Lerp(-12f * prepare, 14f, strike);
                    break;
                default:
                    pitch = highShot ? -10f : -3f;
                    twist = Mathf.Lerp(14f, 27f, prepare) - 5f * strike;
                    break;
            }
            chest.rotation = Quaternion.AngleAxis(twist * weight, Vector3.up) *
                             Quaternion.AngleAxis(pitch * weight, side) * chest.rotation;
            if (gesture == Gesture.Slash) return;
            if (gesture == Gesture.Draw)
            {
                PoseBow(forward, side, prepare, strike, weight, after);
                return;
            }
            if (gesture == Gesture.Spell)
            {
                // Leave the staff hand on its authored animation.
                Vector3 palm = chest.position + forward * Mathf.Lerp(.27f, .65f, strike) -
                               side * Mathf.Lerp(.39f, .17f, strike) + Vector3.up * (.09f + .26f * prepare - .19f * strike);
                PoseArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, palm, -side - Vector3.up, weight);
                return;
            }
            Vector3 focus = chest.position + forward * (.4f + .16f * strike) + Vector3.up * (.03f + .32f * prepare - .44f * strike);
            PoseArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, focus - side * .2f, -side, weight);
            PoseArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, focus + side * .2f, side, weight);
        }

        static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, t);

        void PoseBow(Vector3 forward, Vector3 side, float prepare, float strike, float weight, float after)
        {
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform right = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            if (left == null || right == null || neck == null) return;
            Vector3 aim = highShot ? (forward + .65f * Vector3.up).normalized : forward;
            Vector3 anchor = neck.position + .04f * Vector3.up;
            PoseArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                anchor + aim * (.56f - .04f * strike) - side * .08f, -side - Vector3.up, weight);
            PoseArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                anchor + aim * (.36f - .27f * prepare - .12f * strike) + side * .11f, side - forward, weight);
            left.rotation = Quaternion.Slerp(left.rotation, Quaternion.LookRotation(aim), weight);

            if (bowString == null)
            {
                Transform cord = left.Find("Archer_Bow/BowString");
                if (cord == null || !cord.TryGetComponent(out LineRenderer line) || line.positionCount != 2) return;
                bowString = line;
                stringTip = line.GetPosition(1);
                line.positionCount = 3;
                line.SetPosition(2, stringTip);
            }
            float tension = weight * (1f - Smooth(after / .045f));
            bowString.SetPosition(1, bowString.transform.InverseTransformPoint(right.position) * tension);
        }

        void PoseArm(HumanBodyBones upperId,HumanBodyBones lowerId,HumanBodyBones handId,Vector3 target,Vector3 bend,float weight)
        {
            Transform upper=animator.GetBoneTransform(upperId), lower=animator.GetBoneTransform(lowerId), hand=animator.GetBoneTransform(handId);
            if(upper==null || lower==null || hand==null) return;
            float a=Vector3.Distance(upper.position,lower.position), b=Vector3.Distance(lower.position,hand.position);
            Quaternion upperBase = upper.localRotation, lowerBase = lower.localRotation;
            Vector3 delta=target-upper.position; float length=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.005f,a+b-.005f);
            Vector3 direction=delta.normalized;
            target = upper.position + direction * length;
            float along=(a*a-b*b+length*length)/(2*length);
            Vector3 perpendicular=Vector3.ProjectOnPlane(bend,direction).normalized;
            Vector3 elbow=upper.position+direction*along+perpendicular*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,elbow-upper.position)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
            lower.localRotation = Quaternion.Slerp(lowerBase, lower.localRotation, weight);
            upper.localRotation = Quaternion.Slerp(upperBase, upper.localRotation, weight);
        }

        public void PlayChargedDash()
        {
            if (animator != null) animator.SetTrigger(UltimateDashHash);
        }

        public void PlayAbility(AbilityDefinition ability)
        {
            if (animator == null || ability == null) return;
            if (IsArcher && (ability.attackKind == AttackKind.Projectile || ability.behavior == AbilityBehavior.ArrowRain))
                return;
            bool assassin = runtime != null && runtime.Definition != null && runtime.Definition.characterClass == CharacterClass.Assassin;
            switch (ability.behavior)
            {
                case AbilityBehavior.MeleeAttack:
                case AbilityBehavior.ProjectileAttack:
                case AbilityBehavior.AreaAttack:
                case AbilityBehavior.SeekingProjectile:
                case AbilityBehavior.MultiShot:
                case AbilityBehavior.ComboProjectileUltimate:
                case AbilityBehavior.SlowField:
                case AbilityBehavior.PullTrap:
                case AbilityBehavior.Repulsion:
                case AbilityBehavior.ArrowRain:
                case AbilityBehavior.DaggerTeleport:
                case AbilityBehavior.WarriorShieldCharge:
                    PlayBasicStep(1);
                    break;
                case AbilityBehavior.Guard:
                case AbilityBehavior.Parry:
                case AbilityBehavior.SmokeEscape:
                case AbilityBehavior.OrbitingDaggers:
                case AbilityBehavior.WarriorFortress:
                case AbilityBehavior.WarriorSkillCapture:
                    animator.SetTrigger(DefenseHash);
                    break;
                case AbilityBehavior.Dodge:
                case AbilityBehavior.Dash:
                case AbilityBehavior.DashThrough:
                case AbilityBehavior.DashReturn:
                case AbilityBehavior.Blink:
                case AbilityBehavior.CloneTeleport:
                case AbilityBehavior.MultiDash:
                case AbilityBehavior.Grapple:
                case AbilityBehavior.ExecutionStrike:
                case AbilityBehavior.WarriorPursuitStrike:
                case AbilityBehavior.WarriorPursuitLong:
                    animator.SetTrigger(assassin ? MoveAssassinHash : MoveWarriorHash);
                    break;
                case AbilityBehavior.ChargedDashSequence:
                    animator.SetTrigger(UltimateDashHash);
                    break;
                case AbilityBehavior.UltimateBuff:
                case AbilityBehavior.TimedBuff:
                case AbilityBehavior.WarriorGroundBlast:
                case AbilityBehavior.WarriorGroundField:
                case AbilityBehavior.WarriorGroundWaves:
                    animator.SetTrigger(assassin ? UltimateAssassinHash : UltimateWarriorHash);
                    break;
            }
        }

        void OnCombatEvent(CombatEventData data)
        {
            if (animator == null || runtime == null) return;
            if (data.source == runtime && data.ability != null && runtime.Definition != null && runtime.Abilities != null &&
                (data.kind == CombatEventKind.AbilityAttack || data.kind == CombatEventKind.AbilityGuard ||
                 data.kind == CombatEventKind.AbilityMove || data.kind == CombatEventKind.AbilityUltimate))
            {
                if (data.phase == AbilityPhase.Startup) BeginGesture(data);
                else if (data.actionId == gestureAction && data.phase == AbilityPhase.Active) released = Time.time;
                else if (data.actionId == gestureAction && data.phase == AbilityPhase.Cancelled) EndGesture();
                return;
            }
            if (data.kind == CombatEventKind.DefenseRedirect && data.source == runtime)
            {
                animator.SetTrigger(MoveAssassinHash);
                return;
            }
            if (data.kind == CombatEventKind.Hit && data.target == runtime)
            {
                if (runtime.Motor == null || !runtime.Motor.IsDashing) animator.SetTrigger(HitHash);
                return;
            }
            if ((data.kind == CombatEventKind.Block && data.target == runtime) ||
                (data.kind == CombatEventKind.Parry && data.source == runtime))
                animator.SetTrigger(DefenseHash);
        }
    }
}
