#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BattleRoyaleX
{
    public sealed partial class PrototypeLiveTests
    {
        IEnumerator TestElements020(RoyaleMatch game, PrototypeMobileTouchControls controls)
        {
            stage="Conjuntos, trajetórias e choque de habilidades";
            controls.ResetLabCooldowns();
            controls.SelectLabClass(CharacterClass.Warrior);
            game.SetBots(PrototypeTrainingBot.TrainingMode.Stationary);
            game.Enter(1);
            controls.enabled=false;
            yield return new WaitForSeconds(1.5f);
            var w=game.Human;
            var a=game.Actor(1);
            var mage=game.Actor(2);
            var bow=game.Actor(3);
            var map=game.Map;
            var loot=FindObjectsByType<WorldPickup>();
            Check(loot.Count(p=>p.item.kind==ItemKind.Weapon)>0 && loot.Count(p=>p.item.kind==ItemKind.Armor)>0 &&
                loot.All(p=>p.item.kind!=ItemKind.Variation || p.item.element!=Element.None) &&
                FindObjectsByType<ArcaneDemoObject>().Count(o=>o.kind==ArcaneDemoKind.ReactiveBush)>=243,
                "BR020 equipamentos, runas elementais e moitas");
            var pickup=loot.First(p=>p.adaptiveMap);
            var point=pickup.transform.position;
            float now=Time.time;
            bool taken=pickup.TryCollect(w) && w.Inventory.Slots[0].element==pickup.item.element;
            w.Inventory.DropSlot(0);
            bool Present() => FindObjectsByType<WorldPickup>().Any(p=>!p.IsCollected && (p.transform.position-point).sqrMagnitude<.001f);
            map.Refill(now+59.98f);
            bool empty=!Present();
            map.Refill(now+60.01f);
            Check(taken && empty && Present(),"BR020 coleta conserva elemento e reposição no mesmo ponto apenas a partir de 60 s");

            bool Use(CharacterRuntime actor, int type, Element element)
            {
                var item=map.Item(type,element,type<6 ? (int)actor.Definition.characterClass : -1);
                return actor.Inventory.TryAdd(item) && actor.Inventory.UseSlot(0) && actor.Inventory.Slots.Count==0;
            }
            bool gear=Use(w,6,Element.Fire) && Use(w,7,Element.Frost);
            bool baseBonus=Mathf.Approximately(w.Elements.Bonus(Element.Fire),.20f);
            gear &= Use(w,2,Element.Fire);
            bool partialBonus=Mathf.Approximately(w.Elements.Bonus(Element.Fire),.50f);
            gear &= Use(w,4,Element.Fire) && Use(w,0,Element.Frost);
            var packet=new DamagePacket(w,w.Definition.basicAttack,Vector3.forward){damage=10};
            a.Defense.ResolveIncoming(packet,out float damage);
            Check(gear && baseBonus && partialBonus && w.Elements.FullAttack && w.Elements.FullDefense &&
                Mathf.Approximately(damage,18),"BR020 inventário real, bônus de 20/50/80% e conjuntos independentes");
            Use(a,7,Element.Fire);
            Use(a,0,Element.Fire);
            a.Defense.ResolveIncoming(packet,out float reduced);
            Check(Mathf.Abs(reduced-11.7f)<.01f && Mathf.Approximately(a.Elements.Resistance(Element.Nature),.08f),
                "BR020 armadura + defesa reduz 35% no elemento e 8% nos demais sem duplicar dano");
            yield return null;
            Check(w.GetComponentsInChildren<LineRenderer>().Count(l=>l.name=="Corona" && l.enabled)==6,
                "BR020 duas auras e quatro arcos ativos");

            var tile=map.Tile(0);
            var start=tile.TransformPoint(new Vector3(8,1,-7));
            var end=tile.TransformPoint(new Vector3(8,1,0));
            w.Motor.Teleport(start);
            Physics.SyncTransforms();
            w.Motor.TravelTo(end);
            bool stopped=tile.InverseTransformPoint(w.transform.position).z < -5;
            w.Motor.Teleport(start);
            w.Motor.FaceDirection(end-start);
            w.Motor.Dash(8,.16f,true,0);
            yield return new WaitForSeconds(.23f);
            var walk=tile.TransformDirection(Vector3.forward);
            w.Motor.SetMoveInput(new Vector2(walk.x,walk.z));
            yield return new WaitForSeconds(.35f);
            bool grounded=w.Motor.MovementAmount<.05f;
            w.Motor.StopMovementImmediately();
            Check(stopped && grounded && tile.InverseTransformPoint(w.transform.position).z < -5,
                "BR020 teleporte, caminhada e avanço respeitam cobertura e a passada para junto à parede");
            start=tile.TransformPoint(new Vector3(6,1,4));
            w.Motor.Teleport(start);
            w.Motor.TravelTo(tile.TransformPoint(new Vector3(12,1,4)));
            Check(tile.InverseTransformPoint(w.transform.position).x<9,"BR020 parede prismática bloqueia deslocamento");
            float min=100, max=0;
            for(int i=0;i<8;i++)
            {
                w.Motor.Teleport(Vector3.up);
                var dir=Quaternion.Euler(0,i*45,0)*Vector3.forward;
                w.Motor.SetMoveInput(new Vector2(dir.x,dir.z)*1.42f);
                for(int tick=0;tick<24;tick++) yield return null;
                float d=(w.transform.position-Vector3.up).magnitude;
                min=Mathf.Min(min,d); max=Mathf.Max(max,d);
                w.Motor.StopMovementImmediately();
            }
            Debug.Log($"[BR020] percurso em 24 quadros {min:F3} a {max:F3} m");
            Check(min>1 && max-min<.03f,"BR020 deslocamento uniforme em oito direções");
            w.Motor.Teleport(Vector3.up);
            a.Motor.Teleport(new Vector3(1.7f,1,0));
            Physics.SyncTransforms();
            Check(Vector3.Dot(w.Abilities.AssistedDirection(w.Definition.basicAttack,Vector3.back),Vector3.right)>.99f,
                "BR020 básico corpo a corpo se orienta para o inimigo próximo");
            w.Abilities.EquipVariation(Ability("Warrior_Defense_Base"));
            w.Abilities.TryUse(AbilitySlot.Skill1);
            Camera.main.GetComponent<IsometricCameraRig>().SnapToTarget();
            yield return new WaitForSeconds(.35f);
            var sphere=FindObjectsByType<MeshFilter>().FirstOrDefault(m=>m.sharedMesh && m.sharedMesh.name=="Guard full sphere");
            Check(sphere && sphere.sharedMesh.bounds.size.x>2.6f && sphere.sharedMesh.bounds.size.z>2.6f,
                "BR020 Guarda de Aço com escudo ao redor do corpo inteiro");
            var colorBlock=new MaterialPropertyBlock();
            if (sphere) sphere.GetComponent<MeshRenderer>().GetPropertyBlock(colorBlock);
            Check(sphere && colorBlock.GetColor("_Affinity").b>.9f,"BR020 Guarda recebe cor da runa defensiva de gelo");
            CaptureArena015("br-guarda",new Vector3(1,4,-6),Vector3.up,47);
            events.Clear();
            var hit1=SpawnHit(mage,Ability("Mage_S1_B"),Vector3.up);
            var hit2=SpawnHit(bow,Ability("Archer_S1_B"),Vector3.up);
            hit1.gameObject.AddComponent<ProjectileHitboxMover>();
            hit2.gameObject.AddComponent<ProjectileHitboxMover>();
            float before=a.Health.CurrentHealth;
            CombatResolver.ResolveHitboxInteraction(hit1,hit2);
            float after=a.Health.CurrentHealth;
            CombatResolver.ResolveHitboxInteraction(hit2,hit1);
            Check(hit1.Cancelled && hit2.Cancelled && before>after && after==a.Health.CurrentHealth &&
                w.Health.CurrentHealth==w.Health.MaxHealth && bow.Health.CurrentHealth==bow.Health.MaxHealth &&
                events.Count(e=>e.kind==CombatEventKind.Clash)==1,
                "BR020 choque único afeta terceiro próximo, preserva Guarda e alvo distante");
            yield return new WaitForSeconds(.12f);
            Check(!hit1 && !hit2 && GameObject.Find("Choque elemental"),"BR020 projéteis desaparecem e onda de choque permanece");
            CaptureArena015("br-choque",new Vector3(0,8,-6),Vector3.up,48);
            yield return CaptureRoyale020(game);
            controls.enabled=true;
        }

        IEnumerator CaptureRoyale020(RoyaleMatch game)
        {
            game.Enter(1);
            var w=game.Human;
            var mage=game.Actor(2);
            var bow=game.Actor(3);
            var assassin=game.Actor(1);
            w.Motor.Teleport(new Vector3(0,1,-1.6f));
            assassin.Motor.Teleport(new Vector3(0,1,2));
            mage.Motor.Teleport(new Vector3(-4,1,0));
            bow.Motor.Teleport(new Vector3(4,1,0));
            w.Motor.FaceDirection(Vector3.forward);
            w.Abilities.EquipVariation(Ability("Warrior_Defense_Base"));
            mage.Abilities.EquipVariation(Ability("Mage_S1_B"));
            bow.Abilities.EquipVariation(Ability("Archer_S1_B"));
            for(int i=0;i<4;i++)
            {
                var actor=game.Actor(i);
                var element=(Element)(i+1);
                actor.Elements.Equip(game.Map.Item(6,element));
                actor.Elements.SetRune(actor.Elements.AttackSlot,element);
                actor.Elements.SetRune(AbilitySlot.Ultimate,element);
            }
            w.Elements.Equip(game.Map.Item(7,Element.Frost));
            w.Elements.SetRune(AbilitySlot.Skill1,Element.Frost);
            Camera cam=Camera.main;
            cam.GetComponent<IsometricCameraRig>().SnapToTarget();
            yield return new WaitForSeconds(1.5f);
            events.Clear();
            Directory.CreateDirectory("Logs/Royale020");
            var original=cam.targetTexture;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(960,540,24);
            var frame=new Texture2D(960,540,TextureFormat.RGB24,false);
            try
            {
                for(int tick=0;tick<600;tick++)
                {
                    if(tick==8) w.Abilities.TryUse(AbilitySlot.Skill1);
                    if(tick==48) mage.Abilities.TryUse(AbilitySlot.Skill1,Vector3.right);
                    if(tick==52) bow.Abilities.TryUse(AbilitySlot.Skill1,Vector3.left);
                    if(tick==139) game.SetBots(PrototypeTrainingBot.TrainingMode.Normal);
                    if(tick==149) w.Abilities.TryUse(AbilitySlot.Ultimate);
                    // Follow the surviving fighters after the controlled character falls.
                    if (tick>200 && game.Human.Health.IsDead)
                    {
                        var next=Enumerable.Range(0,4).Select(game.Actor).Where(c=>!c.Health.IsDead)
                            .OrderBy(c=>c.transform.position.sqrMagnitude).FirstOrDefault();
                        if(next) game.TakeControl(next.Definition.characterClass);
                    }
                    if(tick>240 && tick%12==0 && game.Human==w) w.Abilities.TryUse(AbilitySlot.BasicAttack);
                    if(tick==390 && game.Human==w) w.Abilities.TryUse(AbilitySlot.Skill2);
                    if(tick>230 && tick<510 && game.Human==w && !assassin.Health.IsDead)
                    {
                        var delta=assassin.transform.position-w.transform.position;
                        w.Motor.SetMoveInput(delta.sqrMagnitude>2 ? new Vector2(delta.x,delta.z).normalized : Vector2.zero);
                    }
                    if(game.Human!=w)
                    {
                        var focus=game.Human;
                        var nearest=Enumerable.Range(0,4).Select(game.Actor).Where(c=>c!=focus && !c.Health.IsDead)
                            .OrderBy(c=>(c.transform.position-focus.transform.position).sqrMagnitude).FirstOrDefault();
                        if(nearest)
                        {
                            Vector3 offset=nearest.transform.position-focus.transform.position;
                            focus.Motor.SetMoveInput(offset.sqrMagnitude>3 ? new Vector2(offset.x,offset.z).normalized : Vector2.zero);
                            if(tick%18==0) focus.Abilities.TryUse(AbilitySlot.BasicAttack);
                        }
                    }
                    else if(tick==510 || assassin.Health.IsDead) w.Motor.StopMovementImmediately();
                    yield return null;
                    if(tick%2!=0) continue;
                    cam.targetTexture=rt;
                    RenderTestFrame(cam);
                    RenderTexture.active=rt;
                    frame.ReadPixels(new Rect(0,0,960,540),0,0);
                    File.WriteAllBytes($"Logs/Royale020/{tick/2:D4}.jpg",frame.EncodeToJPG(93));
                    cam.targetTexture=original;
                    RenderTexture.active=active;
                }
                Check(events.Any(e=>e.kind==CombatEventKind.Clash && e.direction.y>=2.5f &&
                    ((e.source==mage && e.target==bow) || (e.source==bow && e.target==mage))),
                    "BR020 choque em combate entre habilidades disparadas pelos personagens");
            }
            finally
            {
                cam.targetTexture=original;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(frame);
            }
        }
    }
}
#endif
