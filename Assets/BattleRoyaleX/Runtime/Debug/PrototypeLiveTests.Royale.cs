#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace BattleRoyaleX
{
    public sealed partial class PrototypeLiveTests
    {
        IEnumerator TestRoyale018()
        {
            stage = "Royale local, quatro classes e renascimentos";
            var lab = FindAnyObjectByType<PrototypeCombatLabController>();
            lab.SwitchPlayerClass(CharacterClass.Assassin);
            var controls = new GameObject("Royale018").AddComponent<PrototypeMobileTouchControls>();
            controls.runInEditor = true;
            yield return null;
            yield return null;
            controls.OpenSettings();
            controls.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="BATTLE ROYALE").onClick.Invoke();
            yield return null;
            var game = lab.Royale;
            var roster = Enumerable.Range(0,4).Select(game.Actor).ToArray();
            var bots = roster.Select(c => c.GetComponent<PrototypeTrainingBot>()).ToArray();
            Check(roster.Select(c=>c.TeamId).Distinct().Count()==4 &&
                roster.Select(c=>c.Definition.characterClass).Distinct().Count()==4 &&
                bots.Count(b=>b.enabled)==3 && controls.Player==game.Human, "BR018 quatro classes rivais e três bots");
            lab.SetBotMode(PrototypeTrainingBot.TrainingMode.Stationary);
            Check(game.Map.GrantsDrop(Vector3.right*8,.499f) && !game.Map.GrantsDrop(Vector3.right*8.01f,0) &&
                !game.Map.GrantsDrop(Vector3.zero,.5f), "BR018 drop respeita raio e limiar de 50%");
            for (int layout=0; layout<4; layout++)
            {
                if (layout>0)
                {
                    controls.OpenSettings();
                    string sector = layout%2==0 ? "NO" : "N";
                    controls.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name==sector).onClick.Invoke();
                }
                yield return null;
                Debug.Log("[BR018] layout="+game.Map.Layout+" pickups="+FindObjectsByType<WorldPickup>().Length+" lives="+roster.Count(c=>c.Health.IsDead));
                Check(Time.timeScale>0 && game.Map.Layout==layout && Enumerable.Range(0,RoyaleMap.Count).Select(i=>game.Map.Tile(i).position).Distinct().Count()==81 &&
                    Enumerable.Range(0,RoyaleMap.Count).All(i=>game.Map.Tile(i).GetComponentsInChildren<ArcaneDemoObject>()
                        .Select(x=>x.kind).Distinct().Count()==6) &&
                    FindObjectsByType<WorldPickup>().Length==324 && Enumerable.Range(0,4).Select(game.Home).Distinct().Count()==4,
                    "BR018 nove regiões, seis interações por região, 324 itens e quatro entradas no mapa "+layout);
            }
            yield return new WaitForSeconds(1.4f);
            CaptureArena015("br-mapa",new Vector3(0,330,-40),Vector3.zero,52);
            bool safe = true;
            for (int sector=0; sector<9; sector++)
            for (int setting=0; setting<4; setting++)
            {
                game.Enter(sector);
                var items = FindObjectsByType<WorldPickup>();
                for (int i=0; i<4; i++)
                {
                    var p = game.Home(i);
                    safe &= items.All(item=>(p-item.transform.position).sqrMagnitude>2.6f*2.6f);
                    safe &= Physics.OverlapSphere(p,.55f,~0,QueryTriggerInteraction.Ignore)
                        .All(c=>c.GetComponentInParent<CharacterRuntime>());
                }
                yield return null;
            }
            Check(safe, "BR018 144 pontos iniciais livres de colisão e coleta imediata");
            yield return new WaitForSeconds(1.4f);
            var player = game.Human;
            player.Health.ApplyDamage(27);
            float life = player.Health.CurrentHealth;
            foreach (var actor in roster)
            {
                var old = game.Human;
                bool switched = controls.SelectLabClass(actor.Definition.characterClass);
                Check(switched && controls.Player==actor && game.Human==actor && bots.Count(b=>b.enabled)==3 &&
                    !actor.GetComponent<PrototypeTrainingBot>().enabled && old.GetComponent<PrototypeTrainingBot>().enabled &&
                    Mathf.Approximately(life,player.Health.CurrentHealth), "BR018 posse sem curar ao trocar para "+actor.Definition.displayName);
            }
            controls.SelectLabClass(CharacterClass.Assassin);
            foreach(var actor in roster)
            {
                actor.Health.ApplyDamage(3);
                actor.Abilities.SetCooldownOverride(AbilitySlot.Skill2,10);
            }
            controls.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="RESET CD + VIDA").onClick.Invoke();
            Check(roster.All(c=>c.Health.CurrentHealth==c.Health.MaxHealth &&
                c.Abilities.GetCooldownRemaining(AbilitySlot.Skill2)==0), "BR018 reset restaura todos os PV e recargas");
            var rune = FindObjectsByType<WorldPickup>().First(p=>p.adaptiveMap);
            Check(rune.TryCollect(player) && player.Inventory.Slots[0].variationAbility.requiredClass==CharacterClass.Assassin &&
                !rune.TryCollect(game.Actor(0)),"BR018 runa adapta à classe e só pode ser recolhida uma vez");
            for (int i=0;i<4;i++)
            {
                var basic=roster[i].Abilities.GetEquipped(AbilitySlot.BasicAttack);
                Check(basic.knockback==0 && basic.damage==new[]{15,17,10,9}[i],"BR018 básico sem recuo e dano de "+roster[i].Definition.displayName);
            }
            var slots = new[]{AbilitySlot.Skill1,AbilitySlot.Skill2,AbilitySlot.Ultimate};
            var enemies = roster.Where(c=>c!=player).ToArray();
            AbilityDefinition[] Kit() => enemies.SelectMany(c=>slots.Select(s=>c.Abilities.GetEquipped(s))).ToArray();
            var first=Kit();
            AbilityDefinition[] second=null;
            for(int cycle=1;cycle<=3;cycle++)
            {
                var before=Kit();
                foreach (var enemy in enemies) enemy.Health.ApplyDamage(9999);
                yield return new WaitForSeconds(.25f);
                Check(enemies.All(c=>c.Health.IsDead && game.Waiting((int)c.Definition.characterClass)>0) &&
                    !player.Health.IsDead,"BR018 mortes independentes "+cycle);
                if (cycle==1) Check(!controls.SelectLabClass(CharacterClass.Mage) && game.Human==player,
                    "BR018 impede troca para um corpo morto");
                yield return new WaitForSeconds(3.02f);
                var after=Kit();
                if(cycle==1) second=after;
                Check(enemies.All(c=>c.Health.CurrentHealth==c.Health.MaxHealth && c.State.IsInvulnerable &&
                    Vector3.Distance(c.transform.position,game.Home((int)c.Definition.characterClass))<.3f) &&
                    Enumerable.Range(0,9).All(i=>after[i]!=before[i] &&
                    (cycle==1 || (cycle==2 ? after[i]!=first[i] && after[i]!=second[i] : after[i]==first[i]))),
                    "BR018 renascimento no lado original, três slots mudam e ciclo ABC "+cycle);
                yield return new WaitForSeconds(1.4f);
            }
            player.Abilities.EquipVariation(player.Definition.GetVariant(AbilitySlot.Skill1,2));
            var chosen = player.Abilities.GetEquipped(AbilitySlot.Skill1);
            player.Health.ApplyDamage(9999);
            yield return new WaitForSeconds(3.25f);
            Check(game.Human==player && player.Health.CurrentHealth==player.Health.MaxHealth &&
                player.Abilities.GetEquipped(AbilitySlot.Skill1)==chosen, "BR018 jogador renasce mantendo kit e controle");
            controls.SelectLabClass(CharacterClass.Warrior);
            var assassinKit = slots.Select(s=>player.Abilities.GetEquipped(s)).ToArray();
            yield return new WaitForSeconds(1.3f);
            player.Health.ApplyDamage(9999);
            yield return new WaitForSeconds(.25f);
            controls.ResetLabCooldowns();
            Check(!player.Health.IsDead && Enumerable.Range(0,3).All(i=>assassinKit[i]!=player.Abilities.GetEquipped(slots[i])),
                "BR018 ex-jogador vira bot e renasce com novo kit também no reset");
            var expiry = game.Map.Remaining;
            yield return new WaitForSeconds(expiry+.1f);
            Check(game.Map.Zone.magnitude>25 && roster.All(c=>c.Health.CurrentHealth==c.Health.MaxHealth),
                "BR018 zona muda de setor sem causar dano");
            lab.SetBotMode(PrototypeTrainingBot.TrainingMode.Normal);
            for (int layout=0;layout<4;layout++)
            {
                // A previous fight may have just killed the next body.
                controls.ResetLabCooldowns();
                Check(controls.SelectLabClass((CharacterClass)layout), "BR018 classe escolhida antes da partida "+layout);
                game.Enter(layout % 2);
                var arrived = new bool[4];
                var counts=bots.Select(b=>b.RoyaleActions).ToArray();
                bool shot=false;
                events.Clear();
                float end=Time.time+55;
                while(Time.time<end)
                {
                    yield return new WaitForSeconds(.05f);
                    for (int i=0;i<4;i++) arrived[i] |= bots[i].ReachedCenter;
                    if ((shot || layout!=0) && Enumerable.Range(0,4).All(i=>i==layout ||
                        (arrived[i] && bots[i].RoyaleActions>counts[i])) &&
                        events.Any(e=>e.kind==CombatEventKind.Hit && e.value>0)) end=Mathf.Min(end,Time.time+2);
                    if(!shot && layout==0 && FindObjectsByType<RangedSkillRibbons>().FirstOrDefault(x=>x.name=="BasicImpact") is RangedSkillRibbons hit)
                    {
                        shot=true;
                        yield return new WaitForSeconds(.04f);
                        if (!hit) { shot=false; continue; }
                        CaptureArena015("br-impacto",hit.transform.position+new Vector3(0,6,-6),hit.transform.position,46,hit.GetComponent<MeshRenderer>());
                    }
                }
                if (layout==0) Check(shot, "BR018 há impacto visual de básico durante o combate");
                for(int i=0;i<4;i++)
                    if(i!=layout) Debug.Log("[BR018] "+layout+" "+roster[i].Definition.displayName+" "+roster[i].transform.position+" actions="+(bots[i].RoyaleActions-counts[i]));
                Check(Enumerable.Range(0,4).All(i=>i==layout || (arrived[i] && bots[i].RoyaleActions>counts[i])) &&
                    events.Any(e=>e.kind==CombatEventKind.Hit && e.value>0), "BR018 três bots vão ao centro, usam habilidades e causam dano no mapa "+layout);
                if (layout==1) CaptureArena015("br-centro",new Vector3(0,16,-13),Vector3.up,54);
            }
            yield return TestElements020(game,controls);
        }
    }
}
#endif
