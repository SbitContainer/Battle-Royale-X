#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BattleRoyaleX
{
    public sealed partial class PrototypeLiveTests
    {
        IEnumerator TestArena015()
        {
            stage="Mapa modular, entrada e leitura visual";
            var arena=FindAnyObjectByType<ArcaneArena>();
            var lab=FindAnyObjectByType<PrototypeCombatLabController>();
            Check(arena && arena.DistrictCount==4 && arena.Layout==0,"Arena com quatro módulos e configuração inicial do laboratório");
            if(!arena || !lab) yield break;
            ResetPair(6);
            var menu=new GameObject("Arena015_Touch");
            var controls=menu.AddComponent<PrototypeMobileTouchControls>();
            controls.runInEditor=true;
            yield return null;
            yield return null;
            lab.OpponentBot.enabled=false;
            controls.OpenSettings();
            var center=controls.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(x=>x.name=="Centro");
            if(center) center.onClick.Invoke();
            Check(center && Time.timeScale>0 && arena.Layout==1 && a.State.IsInvulnerable,
                "Menu seleciona Centro e retoma o laboratório");
            controls.CloseSettings();
            Destroy(menu);
            yield return null;
            for(int i=0; i<3 && arena.Layout!=0; i++) arena.Enter(4);
            var props=FindObjectsByType<ArcaneDemoObject>();
            Check(props.Select(x=>x.kind).Distinct().Count()==6 && props.All(x=>x.GetComponentInChildren<ArcaneTerrainPresentation>()),
                "Seis objetos arcanos com apresentação própria");
            if(props.Length!=6) { Check(false,"Exatamente seis objetos arcanos"); yield break; }
            var start=props.Select(x=>x.transform.position).ToArray();
            for(int i=0;i<36;i++)
            {
                int cell=i%9;
                bool moved=arena.Enter(cell);
                Vector3 p=a.transform.position;
                float distance=Vector3.Distance(p,w.transform.position);
                Check(moved && distance>=6 && distance<=10 && Mathf.Abs(p.x-(cell%3-1)*13)<=6.1f &&
                    Mathf.Abs(p.z-(1-cell/3)*13)<=6.1f && arena.Layout==(i+1)%4,
                    "Entrada em região aproximada e separação segura "+cell+" / mapa "+arena.Layout);
                if(i==0) CaptureArena015("setores",new Vector3(0,52,-28),Vector3.zero,58);
            }
            Check(props.Select((x,i)=>Vector3.Distance(x.transform.position,start[i])<.01f).All(ok=>ok),
                "Objetos voltam ao encaixe original sem deriva");
            Check(a.State.IsInvulnerable && w.State.IsInvulnerable && !a.State.MovementLocked &&
                !a.Abilities.TryUse(AbilitySlot.BasicAttack) && !w.Abilities.TryUse(AbilitySlot.Skill1),
                "Proteção de entrada recíproca com movimento livre");
            yield return new WaitForSeconds(1.35f);
            Check(!a.State.IsInvulnerable && !w.State.SkillsLocked && !a.State.BasicAttackLocked,"Entrada libera combate");
            Check(arena.Enter(0,w) && w.transform.position.x < -6 && w.transform.position.z > 6,
                "A região acompanha o jogador após trocar de lado");
            for(int i=0; i<3 && arena.Layout!=0; i++) arena.Enter(4);
            ResetPair(6);
            yield return null;
            CaptureArena015("arena",new Vector3(0,52,-28),Vector3.zero,58);
            CaptureArena015("jardim",new Vector3(-2,8,1),new Vector3(-8,1,10),51);
            CaptureArena015("prisma",new Vector3(17,6,-9),new Vector3(12,1,0),46);
            CaptureArena015("ruinas",new Vector3(4,7,-19),new Vector3(6,1,-10),51);
            yield return TestTerrain015(props);
            foreach(var hero in new[]{CharacterClass.Mage,CharacterClass.Archer})
            {
                bool mage=hero==CharacterClass.Mage;
                lab.SwitchPlayerClass(hero);
                lab.OpponentBot.enabled=false;
                ResetPair(8);
                bool equipped=lab.EquipVariation(AbilitySlot.Ultimate,mage?1:2);
                yield return null;
                bool fired=a.Abilities.TryUse(AbilitySlot.Ultimate,Vector3.left);
                string label=mage?"tempestade":"chuva";
                Check(equipped && fired,"Conjuração para captura de "+label);
                yield return new WaitForSeconds(.21f);
                CaptureArena015(label+"-gesto",a.transform.position+new Vector3(-2,1.7f,-4),a.transform.position+Vector3.up*.28f,43);
                yield return new WaitForSeconds(.91f);
                var ribbons=FindObjectsByType<RangedSkillRibbons>().FirstOrDefault(x=>
                    x.name==(mage?"RangedField_Storm":"RangedField_Rain"));
                Check(ribbons && ribbons.GetComponent<MeshRenderer>().enabled &&
                    ribbons.GetComponent<MeshFilter>().sharedMesh.bounds.size.sqrMagnitude>.01f,
                    "Geometria ativa no campo de "+label);
                var gameCam=Camera.main;
                CaptureArena015(label+"-jogo",gameCam.transform.position,
                    gameCam.transform.position+gameCam.transform.forward,gameCam.fieldOfView,
                    ribbons ? ribbons.GetComponent<MeshRenderer>() : null);
                CaptureArena015(label,new Vector3(2,8,-12),new Vector3(0,1,0),46);
                yield return new WaitForSeconds(3.5f);
            }
        }

        IEnumerator TestTerrain015(ArcaneDemoObject[] props)
        {
            Vector3 Center(ArcaneDemoKind kind) => props.Single(x=>x.kind==kind).transform.position;
            ResetPair(6);
            var heavy=Ability("Mage_S1_B");
            var orb=Ability("Mage_Basic");
            var mirror=SpawnHit(a,orb,Center(ArcaneDemoKind.PrismaticWall));
            var mover=mirror.gameObject.AddComponent<ProjectileHitboxMover>();
            mover.direction=new Vector3(1,0,.35f).normalized;
            mover.speed=1;
            var amplifier=SpawnHit(a,orb,Center(ArcaneDemoKind.AmplificationBarrier));
            amplifier.gameObject.AddComponent<ProjectileHitboxMover>().speed=1;
            var phase=SpawnHit(a,orb,Center(ArcaneDemoKind.PhaseWall));
            phase.gameObject.AddComponent<ProjectileHitboxMover>().speed=1;
            var bush=Center(ArcaneDemoKind.ReactiveBush);
            Check(ArcaneDemoObject.Conceals(Vector3.zero,bush) && !ArcaneDemoObject.Conceals(bush,bush),
                "Moita intacta oculta apenas de fora");
            SpawnHit(a,heavy,bush);
            var crystal=Center(ArcaneDemoKind.FragmentCrystal);
            SpawnHit(a,heavy,crystal);
            var rune=Center(ArcaneDemoKind.SpeedRune);
            a.Motor.Teleport(new Vector3(rune.x,1,rune.z));
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.24f);
            Check(!phase && mover && mover.direction.x<-.9f && mover.direction.z>.2f &&
                Near(mirror.Packet.damage,orb.damage),"Fase cancela e prisma reflete o eixo normal sem elevar dano");
            Check(amplifier && Near(amplifier.Packet.damage,orb.damage*1.12f),"Barreira amplifica uma vez");
            Check(!ArcaneDemoObject.Conceals(Vector3.zero,bush),"Orbe abre a moita");
            Check(Near(a.MovementSpeedBonus,1.15f),"Runa acelera quem entrou");
            var pieces=FindObjectsByType<Hitbox>().Where(h=>h.FragmentVictims!=null).ToArray();
            Check(pieces.Length==8 && pieces.All(h=>h.FragmentVictims==pieces[0].FragmentVictims &&
                Near(h.Packet.damage,heavy.damage*.22f) && Vector3.Distance(h.transform.position,crystal)<2),
                "Oito fragmentos locais, sem cadeia, com uma lista de acertos por explosão");
            CaptureArena015("cristal",crystal+new Vector3(3,4,-6),crystal,42);
        }

        static void RenderTestFrame(Camera cam)
        {
            // Render() does not repeat the health bars' LateUpdate for the temporary camera angle.
            var bars=FindObjectsByType<WorldHealthBar>().Select(x=>x.transform.Find("WorldHealthBar"))
                .Where(x=>x!=null).ToArray();
            var rotations=bars.Select(x=>x.rotation).ToArray();
            try
            {
                foreach(var bar in bars) bar.rotation=cam.transform.rotation;
                cam.Render();
            }
            finally
            {
                for(int i=0;i<bars.Length;i++) bars[i].rotation=rotations[i];
            }
        }

        void CaptureArena015(string label,Vector3 eye,Vector3 focus,float fov,MeshRenderer effect=null)
        {
            Camera cam=Camera.main;
            var pos=cam.transform.position;
            var rot=cam.transform.rotation;
            float originalFov=cam.fieldOfView;
            var original=cam.targetTexture;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                cam.fieldOfView=fov;
                cam.targetTexture=rt;
                RenderTestFrame(cam);
                RenderTexture.active=rt;
                frame.ReadPixels(new Rect(0,0,1280,720),0,0);
                frame.Apply();
                Directory.CreateDirectory("Logs/Arena015");
                File.WriteAllBytes("Logs/Arena015/"+label+".png",frame.EncodeToPNG());
                if(effect && effect.enabled)
                {
                    // Compare the same instant with only the field's ribbon mesh removed.
                    var shown=frame.GetPixels32();
                    effect.enabled=false;
                    try { RenderTestFrame(cam); }
                    finally { effect.enabled=true; }
                    RenderTexture.active=rt;
                    frame.ReadPixels(new Rect(0,0,1280,720),0,0);
                    frame.Apply();
                    var hidden=frame.GetPixels32();
                    int pixels=0;
                    for(int i=0;i<shown.Length;i++)
                        if(shown[i].r+shown[i].g+shown[i].b-hidden[i].r-hidden[i].g-hidden[i].b>45) pixels++;
                    Debug.Log("[BRX ARENA015 RENDER] "+label+" litPixels="+pixels);
                    Check(pixels>200,"Rastros iluminam pixels na câmera de jogo de "+label);
                }
            }
            finally
            {
                cam.targetTexture=original;
                RenderTexture.active=active;
                cam.transform.SetPositionAndRotation(pos,rot);
                cam.fieldOfView=originalFov;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(frame);
            }
        }
    }
}
#endif
