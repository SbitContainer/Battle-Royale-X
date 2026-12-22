using UnityEngine;

namespace BattleRoyaleX
{
    // One life cycle per body. Control is transferred, never the loadout or the health.
    public sealed class RoyaleMatch : MonoBehaviour
    {
        readonly CharacterRuntime[] actors = new CharacterRuntime[4];
        readonly PrototypeTrainingBot[] bots = new PrototypeTrainingBot[4];
        readonly float[] reviveAt = new float[4];
        readonly int[] lives = new int[4];
        readonly Vector3[] homes = new Vector3[4];
        PrototypeLabController lab;
        IsometricCameraRig rig;
        RoyaleMap map;
        int entry;
        bool touch;
        public CharacterRuntime Human => lab.playerSlot;
        public CharacterRuntime Actor(int index) => actors[index];
        public Vector3 Home(int index) => homes[index];
        public RoyaleMap Map => map;
        public int Deaths(int index) => lives[index];
        public float Waiting(int index) => Mathf.Max(0, reviveAt[index] - Time.time);
        public const float RespawnDelay = 3f;

        internal void Begin(PrototypeLabController controller, int cell)
        {
            lab = controller;
            var choice = lab.PlayerClass;
            touch = System.Array.Exists(FindObjectsByType<PrototypeMobileTouchControls>(), t => t.isActiveAndEnabled);
            rig = Camera.main.GetComponent<IsometricCameraRig>();
            actors[0] = lab.fixedOpponent;
            actors[1] = lab.playerSlot;
            var template = actors[1].transform;
            actors[2] = CreateActor(template.Find("LabVisual_Mage"), lab.mageDefinition, TeamId.PlayerThree);
            actors[3] = CreateActor(template.Find("LabVisual_Marksman") ?? template.Find("LabVisual_Archer"),
                lab.archerDefinition, TeamId.PlayerFour);
            foreach (Transform child in template)
                if (child.name == "VisualModel" || child.name.StartsWith("LabVisual_"))
                    child.gameObject.SetActive(child.name == "VisualModel");
            for (int i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                actor.Initialize(lab.DefinitionFor((CharacterClass)i));
                bots[i] = actor.GetComponent<PrototypeTrainingBot>() ?? actor.gameObject.AddComponent<PrototypeTrainingBot>();
                bots[i].BindMatch(this);
                actor.GetComponent<PrototypeLocalInput>().enabled = false;
            }
            map = gameObject.AddComponent<RoyaleMap>();
            map.Build();
            // The duel may have ended during the transition.
            TakeControl(choice);
            Enter(cell);
        }

        static CharacterRuntime CreateActor(Transform model, CharacterDefinition definition, TeamId team)
        {
            var root = new GameObject("Royale_" + definition.characterId);
            var body = root.AddComponent<CharacterController>();
            body.height = 2; body.radius = .45f; body.center = Vector3.up;
            var actor = root.AddComponent<CharacterRuntime>();
            actor.teamId = team;
            actor.definition = definition;
            var hurt = new GameObject("Hurtbox");
            hurt.transform.SetParent(root.transform, false);
            hurt.transform.localPosition = Vector3.up;
            var capsule = hurt.AddComponent<CapsuleCollider>();
            capsule.radius = .45f; capsule.height = 2; capsule.isTrigger = true;
            hurt.AddComponent<Hurtbox>();
            var art = Instantiate(model, root.transform, false);
            art.name = "VisualModel";
            art.gameObject.SetActive(true);
            root.AddComponent<PrototypeLocalInput>().enabled = false;
            root.AddComponent<WorldHealthBar>();
            return actor;
        }

        public bool TakeControl(CharacterClass role)
        {
            int id = (int)role;
            if (id < 0 || id >= 4 || !actors[id] || actors[id].Health.IsDead) return false;
            var previous = Human;
            lab.playerSlot = actors[id];
            lab.fixedOpponent = actors[id == 0 ? 1 : 0];
            for (int i = 0; i < 4; i++)
            {
                bool controlled = i == id;
                var actor = actors[i];
                actor.GetComponent<PrototypeLocalInput>().enabled = controlled && !touch;
                if (bots[i].enabled == controlled)
                {
                    actor.Abilities.ReleaseBasicAttackInput();
                    actor.Motor.StopMovementImmediately();
                    bots[i].ResetAwareness();
                    bots[i].enabled = !controlled;
                }
            }
            if (previous && previous != Human) previous.Abilities.ReleaseBasicAttackInput();
            SmokeVisibility.LocalPlayer = Human;
            rig.targetA = Human.transform;
            rig.targetB = null;
            rig.minDistance = rig.maxDistance = 17.8f;
            rig.pitch = 63f;
            rig.yaw = 0;
            rig.followSharpness = .21f;
            rig.SnapToTarget();
            return true;
        }

        public void SetBots(PrototypeTrainingBot.TrainingMode mode)
        {
            foreach (var bot in bots) bot.SetRoyaleMode(mode);
        }

        public void Restart() => Enter(entry);

        public void Enter(int cell)
        {
            if (cell < 0 || cell > 8) return;
            entry = cell;
            map.ArrangeNext();
            SmokeField.ClearAll();
            int playerIndex = (int)lab.PlayerClass;
            var direction = new Vector3(cell % 3 - 1, 0, 1 - cell / 3);
            if (cell == 4) direction = Quaternion.Euler(0, 90 * map.Layout, 0) * Vector3.forward;
            for (int i = 0; i < 4; i++)
            {
                bool diagonal = direction.sqrMagnitude > 1.5f;
                homes[i] = Vector3.up + Quaternion.Euler(0, 90 * (i - playerIndex), 0) *
                    (direction * (diagonal ? 129f : 128f));
                lives[i] = 0;
                reviveAt[i] = 0;
                var actor = actors[i];
                actor.Initialize(actor.Definition);
                if (actor != Human)
                    for (int slot = 1; slot <= 3; slot++)
                        actor.Abilities.EquipVariation(actor.Definition.GetVariant((AbilitySlot)slot, (i + slot) % 3));
                Place(i, false);
            }
            rig.SnapToTarget();
            Physics.SyncTransforms();
        }

        void Place(int i, bool respawn = true)
        {
            var actor = actors[i];
            Vector3 home = homes[i];
            // Prefer the side's socket. Move along the rim if someone camps it.
            var tangent = Vector3.Cross(Vector3.up, home).normalized;
            for (int step = 0; respawn && step < 11; step++)
            {
                Vector3 point = home + tangent * (((step + 1) / 2) * (step % 2 == 0 ? 3f : -3f));
                point.x = Mathf.Clamp(point.x, -132, 132);
                point.z = Mathf.Clamp(point.z, -132, 132);
                if (Physics.CheckCapsule(point, point + Vector3.up * .65f, .56f, ~0, QueryTriggerInteraction.Ignore)) continue;
                bool free = true;
                foreach (var other in actors)
                    if (other != actor && !other.Health.IsDead && (other.transform.position - point).sqrMagnitude < 6.25f)
                        free = false;
                if (!free) continue;
                home = point;
                break;
            }
            ArcaneArena.Arrive(actor, home, Vector3.up);
            bots[i].March();
        }

        void Update()
        {
            if (Time.timeScale <= 0) return;
            if (!touch && Input.GetKeyDown(KeyCode.F7)) Restart();
            if (!touch && Input.GetKeyDown(KeyCode.Tab))
                for (int k = 1; k <= 4; k++)
                    if (TakeControl((CharacterClass)(((int)lab.PlayerClass + k) % 4))) break;
            for (int i = 0; i < 4; i++)
            {
                var actor = actors[i];
                if (!actor.Health.IsDead) continue;
                if (reviveAt[i] == 0) BeginDeath(i);
                if (Time.time >= reviveAt[i]) Revive(i);
            }
        }

        void BeginDeath(int i)
        {
            var actor = actors[i];
            reviveAt[i] = Time.time + RespawnDelay;
            lives[i]++;
            actor.Inventory.CancelActiveUse();
            actor.ResetTransientState();
            actor.HealthRegeneration.CancelRegeneration();
            actor.GetComponent<CharacterController>().enabled = false;
            map.TryCombatDrop(actor.transform.position);
        }

        void Revive(int i)
        {
            var actor = actors[i];
            if (reviveAt[i] == 0) BeginDeath(i);
            reviveAt[i] = 0;
            actor.Health.RestoreFull();
            actor.HealthRegeneration.ResetNaturalRegenerationTimer();
            actor.Energy.Restore(actor.Energy.MaxEnergy);
            actor.Abilities.ResetCooldowns();
            if (actor != Human)
            {
                // Per-slot cycles, offset by class. Every slot changes and visits A, B and C.
                for (int slot = 1; slot <= 3; slot++)
                {
                    var key = (AbilitySlot)slot;
                    int current = 0;
                    for (int v = 0; v < 3; v++)
                        if (actor.Definition.GetVariant(key, v) == actor.Abilities.GetEquipped(key)) current = v;
                    int stride = (i + slot) % 2 + 1;
                    actor.Abilities.EquipVariation(actor.Definition.GetVariant(key, (current + stride) % 3));
                    actor.Elements.SetRune(key,(Element)Random.Range(1,5));
                }
            }
            Place(i);
            if (actor == Human) rig.SnapToTarget();
        }

        public void ResetCooldowns()
        {
            foreach (var actor in actors) actor.Abilities.ResetCooldowns();
        }

        public void RestoreAll(bool health, bool energy)
        {
            for (int i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                if (health && actor.Health.IsDead) Revive(i);
                else if (health) actor.Health.RestoreFull();
                if (energy) actor.Energy.Restore(actor.Energy.MaxEnergy);
            }
        }
    }
}
