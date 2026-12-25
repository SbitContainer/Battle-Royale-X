using UnityEngine;
using UnityEngine.Rendering;

namespace BattleRoyaleX
{
    // One additive mesh per skill beat. No physics, random state, or calls back into combat.
    public sealed class RangedSkillRibbons : MonoBehaviour
    {
        enum Beat { Windup, Release, Contact, Storm, Rain, Trap, Ripples, Echo, Wake }
        const int Steps = 12;
        const int BoltLayers = 4;
        const int ArrowLayers = 3;
        const float Tau = Mathf.PI * 2f;
        static Material glow;
        static int users;
        Mesh mesh;
        Vector3[] vertices;
        Color32[] colors;
        CharacterRuntime owner;
        ArcherProximityTrap trap;
        Transform rain;
        CharacterRuntime struck;
        Vector3 ImpactPoint => struck.transform.position + Vector3.up * .32f;
        Beat beat;
        int resetVersion, action, lanes;
        bool bow;
        float duration, born, scale;
        Color tint;

        public static void BasicImpact(CombatEventData hit)
        {
            if (hit.kind != CombatEventKind.Hit || hit.value <= 0 || !hit.source || !hit.ability ||
                hit.ability.slot != AbilitySlot.BasicAttack) return;
            var fx = new GameObject("BasicImpact").AddComponent<RangedSkillRibbons>();
            var role = hit.source.Definition.characterClass;
            fx.struck = hit.target;
            fx.transform.SetPositionAndRotation(fx.struck ? fx.ImpactPoint : hit.position,
                Quaternion.LookRotation(hit.source.Motor.Facing));
            fx.duration = role == CharacterClass.Warrior ? .22f : .16f;
            fx.Init(Beat.Contact, hit.source, hit.ability, role == CharacterClass.Assassin ? 6 : 9);
            fx.tint = role switch
            {
                CharacterClass.Warrior => new Color(1,.32f,.035f),
                CharacterClass.Assassin => new Color(.72f,.24f,1),
                CharacterClass.Mage => new Color(.12f,.72f,1),
                _ => new Color(.35f,1,.52f)
            };
            if (hit.source.Elements.Weapon!=Element.None) fx.tint=ElementSet.Tint(hit.source.Elements.Weapon);
            fx.scale = role == CharacterClass.Warrior ? 1.12f : .87f;
        }

        public static void Present(CombatEventData data)
        {
            AbilityDefinition skill = data.ability;
            if (skill == null || skill.slot == AbilitySlot.BasicAttack || !skill.classRestricted ||
                data.source == null || data.source.Definition == null || data.source.Abilities == null ||
                skill.requiredClass != data.source.Definition.characterClass ||
                (skill.requiredClass != CharacterClass.Mage && skill.requiredClass != CharacterClass.Archer)) return;

            Beat mode;
            float seconds;
            Vector3 point = data.position;
            if (data.kind == CombatEventKind.Hit && data.value > 0f)
            {
                mode = Beat.Contact;
                seconds = .28f;
            }
            else if (data.kind == CombatEventKind.Clash && data.phase == AbilityPhase.Completed &&
                     skill.behavior == AbilityBehavior.ComboProjectileUltimate)
            {
                mode = Beat.Contact;
                seconds = .45f;
            }
            else if (data.kind == CombatEventKind.AbilityAttack || data.kind == CombatEventKind.AbilityGuard ||
                     data.kind == CombatEventKind.AbilityMove || data.kind == CombatEventKind.AbilityUltimate)
            {
                if (data.phase == AbilityPhase.Startup && skill.startup >= .09f)
                {
                    mode = Beat.Windup;
                    seconds = skill.startup;
                }
                else if (data.phase == AbilityPhase.Active)
                {
                    mode = Beat.Release;
                    seconds = .32f;
                }
                else return;
            }
            else return;

            Vector3 direction = Vector3.ProjectOnPlane(data.direction, Vector3.up);
            var fx = new GameObject("RangedSkill_" + mode).AddComponent<RangedSkillRibbons>();
            fx.transform.SetPositionAndRotation(point, direction.sqrMagnitude > .001f ?
                Quaternion.LookRotation(direction) : Quaternion.identity);
            fx.duration = seconds;
            fx.action = data.actionId;
            fx.Init(mode, data.source, skill, mode == Beat.Contact ? 8 : 5);
        }

        public static void AttachField(Transform visual, OwnedAbilityEffect field)
        {
            Beat mode;
            switch (field.Ability.abilityId)
            {
                case "Mage_Ult_B": mode = Beat.Storm; break;
                case "Mage_S1_C": mode = Beat.Ripples; break;
                case "Archer_Ult_C": mode = Beat.Rain; break;
                case "Archer_S1_C": mode = Beat.Trap; break;
                default: return;
            }
            var fx = new GameObject("RangedField_" + mode).AddComponent<RangedSkillRibbons>();
            fx.transform.SetParent(visual, false);
            fx.trap = field.GetComponent<ArcherProximityTrap>();
            if (mode == Beat.Rain) fx.rain = field.transform;
            int count = mode == Beat.Storm ? 5 * BoltLayers : mode == Beat.Rain ? 8 * ArrowLayers : 8;
            fx.Init(mode, field.Owner, field.Ability, count);
        }

        void Init(Beat mode, CharacterRuntime source, AbilityDefinition skill, int count)
        {
            if (glow == null)
            {
                Shader shader = Resources.Load<Shader>("ArcaneGlow");
                if (shader == null) { enabled = false; Destroy(gameObject); return; }
                glow = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                glow.SetFloat("_Shape", 1f);
            }
            users++;
            beat = mode;
            owner = source;
            resetVersion = source != null && source.Abilities != null ? source.Abilities.ResetVersion : -1;
            born = Time.time;
            bow = skill.requiredClass == CharacterClass.Archer;
            scale = skill.slot == AbilitySlot.Ultimate ? 1.42f : 1f;
            tint = bow ? new Color(1f, .53f, .09f) : new Color(.15f, .58f, 1f);
            switch (skill.abilityId)
            {
                case "Mage_S1_C": tint = new Color(.14f, .94f, .4f); break;
                case "Mage_S2_C": tint = new Color(1f, .24f, .03f); break;
                case "Mage_S2_B": case "Mage_Ult_C": tint = new Color(.7f, .26f, 1f); break;
                case "Archer_S1_C": case "Archer_Ult_B": tint = new Color(.08f, .95f, .72f); break;
            }

            if (source && skill && source.Elements.Rune(skill.slot)!=Element.None)
                tint = ElementSet.Tint(source.Elements.Rune(skill.slot));
            lanes = count;
            vertices = new Vector3[count * (Steps + 1) * 2];
            colors = new Color32[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[count * Steps * 6];
            int index = 0;
            for (int line = 0; line < count; line++)
            for (int j = 0; j <= Steps; j++)
            {
                int v = (line * (Steps + 1) + j) * 2;
                uv[v] = new Vector2((float)j / Steps, 0);
                uv[v + 1] = new Vector2((float)j / Steps, 1);
                if (j == Steps) continue;
                indices[index++] = v; indices[index++] = v + 1; indices[index++] = v + 2;
                indices[index++] = v + 2; indices[index++] = v + 1; indices[index++] = v + 3;
            }
            mesh = new Mesh { name = "Ranged light ribbons" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial = glow;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }

        void LateUpdate()
        {
            float age = Time.time - born;
            if (owner == null || owner.Abilities == null || owner.Abilities.ResetVersion != resetVersion ||
                (duration > 0 && age >= duration) || (beat == Beat.Windup &&
                (owner.Abilities.PresentationActionId != action || !owner.Abilities.IsActionBusy)))
            {
                Destroy(gameObject);
                return;
            }
            if (struck)
            {
                // Do not trace a blink or expose a concealed opponent.
                var viewer = SmokeVisibility.LocalPlayer;
                if ((ImpactPoint - transform.position).sqrMagnitude > 4 ||
                    (viewer && viewer != struck && (struck.Abilities.IsExecutionHidden ||
                    SmokeField.BlocksSight(viewer.transform.position, struck.transform.position))))
                {
                    Destroy(gameObject);
                    return;
                }
                transform.position = ImpactPoint;
            }
            if (beat == Beat.Windup) transform.position = owner.transform.position;
            if (beat == Beat.Echo) DrawEcho(age / duration);
            else if (beat == Beat.Wake) DrawWake(age);
            else if (beat == Beat.Rain) DrawRain();
            else if (beat == Beat.Storm) DrawStorm(age);
            else if (duration > 0) DrawBurst(age / duration);
            else DrawField(age);
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
        }

        static Vector3 Radial(float angle) => new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

        void Pair(int lane, int j, Vector3 center, Vector3 halfWidth, Color color, float alpha)
        {
            int v = (lane * (Steps + 1) + j) * 2;
            vertices[v] = center - halfWidth;
            vertices[v + 1] = center + halfWidth;
            color.a = Mathf.Clamp01(alpha);
            colors[v] = colors[v + 1] = color;
        }

        void DrawBurst(float t)
        {
            bool contact = beat == Beat.Contact;
            bool charging = beat == Beat.Windup;
            float progress = charging ? 1f - t : 1f - (1f - t) * (1f - t);
            float alpha = charging ? .32f + .55f * t : 1f - t;
            for (int i = 0; i < lanes; i++)
            {
                float angle = Tau * i / lanes;
                Vector3 ray = Radial(angle);
                Vector3 axis = Vector3.Cross(Vector3.up, ray);
                float span = (.68f + .32f * Mathf.Cos(i * 5f)) * scale;
                for (int j = 0; j <= Steps; j++)
                {
                    float u = (float)j / Steps;
                    float width = .025f + .075f * Mathf.Sin(Mathf.PI * u);
                    Vector3 p, side;
                    if (contact && struck)
                    {
                        // Tight luminous core with tapering splinters. Keep the silhouette readable.
                        var spoke = ray + Vector3.up * (.18f + .46f * Mathf.Cos(i * 2.3f));
                        p = spoke * span * (.06f + .68f * progress * progress + u * (.49f + progress * .4f));
                        side = axis * .72f + Vector3.up * .52f;
                        width *= (1.8f - 1.55f * u);
                        Pair(i, j, p, side * width, Color.Lerp(Color.white, tint, Mathf.Min(1,u * 2.7f)), alpha);
                        continue;
                    }
                    if (contact)
                    {
                        p = (ray + Vector3.up * (.3f + .4f * Mathf.Sin(i * 3f))) * span *
                            (.05f + progress * (.54f + .75f * u));
                        side = axis + Vector3.up * .38f;
                        width *= Mathf.Sin(Mathf.PI * u) * 1.5f;
                    }
                    else if (bow)
                    {
                        // Draw the strings together on windup, then fan out in the shot's frame.
                        p = new Vector3((i - 2) * (.11f + progress * (.32f - .21f * u)),
                            .18f + .48f * Mathf.Sin(u * Mathf.PI) + (i % 2) * .14f,
                            .72f + (u - 1f) * 1.25f + (charging ? -.65f : 1f) * progress);
                        side = Vector3.right;
                    }
                    else
                    {
                        side = Radial(angle + u * 1.95f + progress * 2.8f);
                        p = side * (.14f + progress * (.44f + .46f * u) * scale) +
                            Vector3.up * (u * .86f - .36f);
                    }
                    // Thin trailing sparks paired with a bright traveling crest.
                    if (!contact && !charging)
                    {
                        p += Vector3.up * (.18f * Mathf.Sin(angle + u * Tau + progress * 5));
                        width *= .65f + .85f * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Abs(progress - u)), 6);
                    }
                    Pair(i, j, p, side * width, Color.Lerp(tint, Color.white, u * u), alpha);
                }
            }
        }

        Vector3 pathA, pathB;
        int columns;

        public static void EchoStrike(CharacterRuntime mage, Vector3 start, Vector3 end, Vector3 center, AbilityDefinition skill)
        {
            var fx = new GameObject("Raio dos Ecos").AddComponent<RangedSkillRibbons>();
            fx.transform.position = center + Vector3.down * .82f;
            fx.pathA = start - center;
            fx.pathB = end - center;
            fx.columns = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(start, end)), 2, 9);
            fx.duration = .48f;
            fx.Init(Beat.Echo, mage, skill, 24 + fx.columns * 2);
            if (mage.Elements.Rune(skill.slot) == Element.None) fx.tint = new Color(.18f,.39f,1);
        }

        // Stable for a few frames at a time. Never consume gameplay RNG to refresh the branches.
        static Vector3 Kink(int node, float seed)
        {
            float a = node * 17.183f + seed;
            return Radial(4.3f * Mathf.Sin(a)) * Mathf.Cos(a * 3.71f);
        }

        void DrawEcho(float t)
        {
            float phase = Mathf.Floor(t * 8f);
            float flash = (1 - t) * (.68f + .54f * Mathf.Exp(-210 * (t - .39f) * (t - .39f)));
            Vector3 Trunk(int j)
            {
                float u = (float)j / Steps;
                return Vector3.up * (8f * u) + Kink(j, phase) * (.91f * Mathf.Sin(Mathf.PI * u));
            }
            for (int j = 0; j <= Steps; j++)
            {
                float u = (float)j / Steps;
                Vector3 p = Trunk(j);
                Vector3 axis = Vector3.right * (1f - .6f*u);
                Pair(0, j, p, axis * .95f, tint, flash * .42f);
                Pair(1, j, p, axis * .38f, tint, flash);
                Pair(2, j, p, axis * .115f, Color.white, flash * 1.6f);
                for (int k = 0; k < 6; k++)
                {
                    var branch = Radial(k * 2.4f + phase * .27f);
                    var fork = Vector3.Lerp(Trunk(3 + k), branch * (1.1f + k * .21f) + Vector3.up * (.65f*k), u);
                    fork += Kink(j, k * 3 + phase) * (.46f * Mathf.Sin(u * Mathf.PI));
                    Pair(3+k, j, fork, Vector3.right * (.15f - .13f*u), Color.Lerp(Color.white,tint,u), flash);
                }
                // Twelve filaments spread along the floor within the central damage radius.
                for (int k = 0; k < 12; k++)
                {
                    Vector3 ray = Radial(k * Tau / 12);
                    var cross = Vector3.Cross(ray, Vector3.up);
                    var at = ray * (u * CloneTeleportController.CenterRadius) +
                        cross * (.14f * Mathf.Sin(j * 1.72f + k) * u);
                    Pair(9+k, j, at, cross * (.33f - .3f*u), Color.Lerp(Color.white,tint,u), flash);
                }
                Vector3 edge = Radial(Tau * u);
                Pair(21,j,edge * CloneTeleportController.CenterRadius, edge * (.24f-.2f*t), tint, flash);
                Vector3 path = Vector3.Lerp(pathA, pathB, u) + Vector3.up * (.14f + .12f*Mathf.Sin(j*27+phase));
                Vector3 normal = Vector3.Cross(pathB-pathA, Vector3.up).normalized;
                Pair(22,j,path, normal * .38f,tint,flash);
                Pair(23,j,path, normal * .075f,Color.white,flash);
                for (int k = 0; k < columns; k++)
                {
                    Vector3 stem = Vector3.Lerp(pathA,pathB,(k+1f)/columns);
                    stem += Vector3.up * (u*(1.5f + .59f*Mathf.Sin(k*4f+phase)));
                    stem += Kink(j,phase+k) * (.21f*Mathf.Sin(u*Mathf.PI));
                    Pair(24+k*2,j,stem,Vector3.right*.21f,tint,flash*(1-u*u));
                    Pair(25+k*2,j,stem,Vector3.right*.048f,Color.white,flash*(1-u*u));
                }
            }
        }

        public static void BasicTrail(OwnedAbilityEffect projectile)
        {
            var fx = new GameObject("Basic wake").AddComponent<RangedSkillRibbons>();
            fx.transform.SetParent(projectile.transform, false);
            fx.Init(Beat.Wake,projectile.Owner,projectile.Ability,4);
        }

        void DrawWake(float age)
        {
            for(int j=0;j<=Steps;j++)
            {
                float u=(float)j/Steps;
                var p=Vector3.back*(u*(bow?2.2f:1.6f));
                float width=1f-u;
                Pair(0,j,p,Vector3.right*(.27f*width),tint,.75f*width);
                Pair(1,j,p,Vector3.right*(.07f*width),Color.white,width);
                var plume=bow ? Vector3.right*(.17f*Mathf.Sin(u*Mathf.PI)) :
                    Quaternion.AngleAxis(540*u-age*580,Vector3.forward)*Vector3.right*(.21f*width);
                Pair(2,j,p+plume,Vector3.right*.065f,tint,width);
                Pair(3,j,p-plume,Vector3.right*.065f,tint,width);
            }
        }

        void DrawStorm(float age)
        {
            Color blue = tint;
            Color ice = Color.Lerp(tint,Color.white,.68f);
            for (int line = 0; line < lanes; line += BoltLayers)
            {
                int i = line / BoltLayers;
                float phase = age * 2.4f + i * .4f;
                float t = Mathf.Repeat(phase, 1f);
                float seed = Mathf.Floor(phase) * 1.9f + i * 2.4f;
                Vector3 site = Radial(seed) * (.19f + .135f * i);
                float flash = 1f - t * t;
                Vector3 fork = site;
                for (int j = 0; j <= Steps; j++)
                {
                    float u = (float)j / Steps;
                    float zig = .19f * Mathf.Sin(Mathf.PI * u);
                    Vector3 p = site + Vector3.up * (u * 1.36f) + Kink(j,seed+Mathf.Floor(t*4))*zig;
                    if (j == 5) fork = p;
                    float light = flash * (1f - u * u);
                    Pair(line, j, p, Vector3.right * (.018f + .021f * flash), ice, light);
                    Pair(line + 1, j, p, Vector3.right * .124f, blue, light * .68f);

                    Vector3 ray = Radial(u * Tau);
                    Pair(line + 3, j, site + ray * (.04f + t * .19f) + Vector3.up * .018f,
                        ray * .048f, Color.Lerp(ice, blue, t), flash);
                }
                Vector3 branch = Radial(seed + 1.8f) * .29f;
                for (int j = 0; j <= Steps; j++)
                {
                    float u = (float)j / Steps;
                    Vector3 p = Vector3.Lerp(fork, site + branch, u) +
                        Kink(j,seed+Mathf.Floor(t*4)) * (.095f * Mathf.Sin(u * Mathf.PI));
                    Pair(line + 2, j, p, Vector3.right * (.034f - .028f * u), Color.Lerp(ice,blue,u), flash);
                }
            }
        }

        void DrawField(float age)
        {
            for (int i = 0; i < lanes; i++)
            {
                float phase = age * 1.3f + i * .618f;
                float t = Mathf.Repeat(phase, 1f);
                float seed = Mathf.Floor(phase) * 1.9f + i * 2.4f;
                Vector3 site = Radial(seed) * (.22f + .1f * (i % 6));
                for (int j = 0; j <= Steps; j++)
                {
                    float u = (float)j / Steps;
                    if (beat == Beat.Trap)
                    {
                        bool armed = trap != null && trap.enabled;
                        float radius = armed ? .35f + .02f * Mathf.Sin(age * 5f) : .9f - t * .8f;
                        Vector3 ray = Radial(Tau * i / lanes + age * (armed ? .32f : -1.45f));
                        Vector3 side = Vector3.Cross(ray, Vector3.up);
                        float fold = Mathf.Abs(u * 2f - 1f);
                        Vector3 p = ray * (radius + .08f * fold) + side * (u - .5f) * .21f;
                        p.y = .026f + (1f - fold) * (armed ? .04f : .22f);
                        Pair(i, j, p, ray * .032f, Color.Lerp(tint, Color.white, 1f - fold),
                            armed ? .75f : Mathf.Sin(t * Mathf.PI));
                    }
                    else
                    {
                        Vector3 ray = Radial(u * Tau);
                        Vector3 p = site + ray * (.025f + .16f * t) + .015f * Vector3.up;
                        Pair(i, j, p, ray * .018f, Color.Lerp(tint, Color.white, .3f), (1f - t) * .7f);
                    }
                }
            }
        }

        void DrawRain()
        {
            // Trace the actual falling arrows. No simulated pulse timer or predicted impacts.
            int line = 0;
            for (int i = 0; rain != null && i < rain.childCount && line < lanes; i++)
            {
                Transform arrow = rain.GetChild(i);
                if (!arrow.TryGetComponent<ArcherFallingArrow>(out _)) continue;
                Vector3 basePoint = transform.InverseTransformPoint(arrow.position);
                for (int j = 0; j <= Steps; j++)
                {
                    float u = (float)j / Steps;
                    Vector3 spine = basePoint + Vector3.up * (u * .94f);
                    Pair(line, j, spine, Vector3.right * (.044f - u * .036f),
                        Color.Lerp(Color.white, tint, u * 2f), 1f - u * u);
                    Pair(line + 1, j, spine, Vector3.right * (.145f - .12f * u),
                        tint, .84f * (1f - u));
                    float wing = u * 2f - 1f;
                    Vector3 tip = basePoint + new Vector3(wing * .105f, Mathf.Abs(wing) * .23f - .05f, 0);
                    Pair(line + 2, j, tip, Vector3.right * .038f, Color.Lerp(Color.white,tint,Mathf.Abs(wing)), 1f - wing * wing);
                }
                line += ArrowLayers;
            }
            int start = line * (Steps + 1) * 2;
            System.Array.Clear(vertices, start, vertices.Length - start);
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            Destroy(mesh);
            if (--users == 0 && glow != null)
            {
                Destroy(glow);
                glow = null;
            }
        }
    }
}
