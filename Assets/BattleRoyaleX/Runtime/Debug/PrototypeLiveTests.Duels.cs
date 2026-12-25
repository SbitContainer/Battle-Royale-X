#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEngine;

namespace BattleRoyaleX
{
    public sealed partial class PrototypeTrainingBot
    {
        internal void StartDuel(int side)
        {
            SetRoyaleMode(TrainingMode.Normal);
            marching = false;
            strafeSign = side;
            nextOrbitSwitch = Time.time + 1.7f;
            enabled = true;
        }
    }

    public sealed partial class PrototypeLiveTests
    {
        IEnumerator RunDuels024()
        {
            var lab = FindAnyObjectByType<PrototypeLabController>();
            lab.StartRoyale(1);
            var game = lab.Royale;
            game.enabled = false; // End each duel at first defeat, without revival or drops.
            var roster = Enumerable.Range(0, 4).Select(game.Actor).ToArray();
            foreach (var actor in roster)
            {
                actor.GetComponent<PrototypeTrainingBot>().enabled = false;
                actor.GetComponent<PrototypeLocalInput>().enabled = false;
            }
            foreach (var item in FindObjectsByType<WorldPickup>()) item.gameObject.SetActive(false);
            foreach (var arc in FindObjectsByType<ArcaneDemoObject>()) arc.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.6f);
            Time.captureDeltaTime = 1f/30;
            foreach (var hero in roster) hero.Motor.Teleport(new Vector3(60,1,40+(int)hero.TeamId*10));
            for (int i=0; i<4; ++i)
            {
                var hero = roster[i];
                var enemy = roster[(i+1)%4];
                float d = i<2 ? 1.55f : 5.4f;
                hero.Motor.Teleport(new Vector3(-d*.5f,1,0));
                enemy.Motor.Teleport(new Vector3(d*.5f,1,0));
                hero.Motor.FaceDirection(Vector3.right);
                yield return new WaitForSeconds(.5f);
                var basic = hero.Abilities.GetEquipped(AbilitySlot.BasicAttack);
                Check(hero.Abilities.TryUse(AbilitySlot.BasicAttack,Vector3.right), "Ataque em cena "+i);
                yield return new WaitForSeconds(basic.startup+.08f);
                var slash = GameObject.Find("Assassin_Reference_7");
                if(i==1) Check(slash!=null, "Corte basico ativo");
                void Shot(string label, MeshRenderer fx=null) =>
                    CaptureArena015(label+i,new Vector3(0,16,-8),Vector3.up,Camera.main.fieldOfView,fx);
                var wake = GameObject.Find("Basic wake");
                var cut = GameObject.Find("Warrior_Slash");
                var visual = i==0 ? cut : i==1 ? slash : wake;
                var layer = visual ? visual.GetComponentInChildren<MeshRenderer>() : null;
                Check(layer && layer.enabled, "Camada do ataque basico "+i);
                Shot("basic", layer);
                yield return new WaitForSeconds(i<2?.07f:.17f);
                Shot("hit");
                yield return new WaitForSeconds(1.5f);
                var ult = hero.Definition.GetVariant(AbilitySlot.Ultimate,i==2?1:i==3?2:0);
                hero.Abilities.EquipVariation(ult);
                Check(hero.Abilities.TryUseAimed(AbilitySlot.Ultimate, Vector3.right, enemy.transform.position),"Ultimate em cena "+i);
                yield return new WaitForSeconds(ult.startup+(i<2?.12f:.65f));
                Shot("skill");
                yield return new WaitForSeconds(4f);
                hero.Initialize(hero.Definition);
                hero.Motor.Teleport(new Vector3(60,1,40+i*10));
                enemy.Motor.Teleport(new Vector3(60,1,40+((i+1)%4)*10));
            }
            for (int i=0; i<RoyaleMap.Count; ++i) game.Map.Tile(i).gameObject.SetActive(false);
            game.Map.enabled = false;
            Camera.main.enabled = false;
            foreach (var renderer in FindObjectsByType<CombatVFXRouter>()) renderer.enabled = false;
            foreach (var presenter in FindObjectsByType<CombatEventVfxPresenter>()) presenter.enabled = false;
            string path = "Logs/Duels024/rounds.csv";
            File.WriteAllText(path, "first,second,variant1,variant2,distance,side,seconds,hp1,hp2,actions1,actions2,result\n");
            for (int i=0;i<3;++i)
            for (int j=i+1;j<4;++j)
            {
                var x = roster[i]; var y = roster[j];
                var bx = x.GetComponent<PrototypeTrainingBot>();
                var by = y.GetComponent<PrototypeTrainingBot>();
                int wins = 0, losses = 0, draws = 0;
                for (int k=0;k<9;++k)
                foreach (float separation in new[] { 1.6f, 5f, 10f })
                for (int side=-1;side<=1;side+=2)
                {
                    int first = k / 3, second = k % 3;
                    foreach (var hero in roster)
                    {
                        hero.GetComponent<PrototypeTrainingBot>().enabled = false;
                        hero.Initialize(hero.Definition);
                        hero.Interactions.ResetForDuel();
                        hero.Motor.Teleport(new Vector3(80,1,40+(int)hero.TeamId*10));
                    }
                    SmokeField.ClearAll();
                    foreach (var hit in FindObjectsByType<Hitbox>()) { hit.Cancel(); Destroy(hit.gameObject); }
                    yield return null;
                    Random.InitState(24000 + 100*i + 10*j + k);
                    void Place(CharacterRuntime hero, int variant, int sign)
                    {
                        for (int s=1;s<=3;++s)
                            if (!hero.Abilities.EquipVariation(hero.Definition.GetVariant((AbilitySlot)s,variant)))
                                throw new System.InvalidOperationException("Kit indisponivel");
                        hero.Motor.Teleport(new Vector3(sign*separation*.5f,1,0));
                        hero.Motor.FaceDirection(Vector3.left*sign);
                    }
                    Place(x,first,side); Place(y,second,-side);
                    Physics.SyncTransforms();
                    int ax = bx.RoyaleActions, ay = by.RoyaleActions;
                    events.Clear();
                    bx.StartDuel(side); by.StartDuel(-side);
                    float start = Time.time;
                    while (!x.Health.IsDead && !y.Health.IsDead && Time.time-start < 25) yield return null;
                    string outcome;
                    if (x.Health.IsDead == y.Health.IsDead) { ++draws; outcome=x.Health.IsDead?"double":"timeout"; }
                    else if (y.Health.IsDead) { ++wins; outcome="first"; }
                    else { ++losses; outcome="second"; }
                    File.AppendAllText(path, string.Format(CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3},{4},{5},{6:F2},{7:F1},{8:F1},{9},{10},{11}\n",
                        x.Definition.characterId, y.Definition.characterId, first, second, separation, side,
                        Time.time-start,x.Health.CurrentHealth,y.Health.CurrentHealth,bx.RoyaleActions-ax,by.RoyaleActions-ay,outcome));
                }
                Debug.Log($"[X1] {i} v {j} wins={wins} losses={losses} draws={draws}");
                Check(wins+losses+draws == 54 && wins > 0 && losses > 0, $"Duelo {i} x {j} completo");
            }
        }
    }
}
#endif
