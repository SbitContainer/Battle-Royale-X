# BRX-VISUAL-015 — Arena modular e leitura de combate

Pedido de 20/12/2026. Transformar o planejamento do Git em espaço jogável, melhorar movimento e efeitos e verificar com imagens.

- Setor A — mundo e apresentação da arena local. Consumidores B/C — laboratório, controles, câmera, animação e leitura dos golpes.
- Esperado — distinguir Jardim Arcano, Santuário Prismático e Ruínas de Ressonância, manter rotas e interações, escolher região aproximada e visualizar conjuração, uso e impacto.
- Proibido — alterar o balanceamento das classes, a autoridade de dano, a cena gerada, dependências ou o canal de distribuição. A única mudança no catálogo é o gatilho de terreno I17 do Orbe Pesado.
- Prova — matriz em Play Mode, capturas do renderizador e verificações de engenharia. Aceite de toque e desempenho no aparelho separado.

## Entrega parcial e limites

Aplicação das fases 6–10 de [PRODUCTION_BUILD_PLAN_V1](../../PRODUCTION_BUILD_PLAN_V1.md) e das seções 32–35 de [GAME_DIRECTION_ROADMAP](../../GAME_DIRECTION_ROADMAP.md) ao laboratório local. Preservados a arena serializada 45 × 45, quatro classes, airdrop e os modos de treino. O mapa completo do BR, Zona de Confronto, drop adaptativo, guardiões, Titã de partida e multiplayer continuam como fases futuras.

- `PrototypeCombatLabController` cria `ArcaneArena`. `ArenaMasonry` gera três malhas para quatro quadrantes. O Jardim ocupa dois deles. A planta inicial preserva a posição dos oito obstáculos e dos 22 itens existentes. Quatro composições permutam os módulos com os itens ainda disponíveis. Portais dos eixos giram separadamente. As paredes físicas de borda delimitam o piso.
- MENU / SKILLS → MAPA / NOVA ENTRADA. Escolher um dos nove setores sem revelar o conteúdo. A cada entrada os dois personagens recuperam vida, energia e recargas, mantendo as variantes. A busca considera os obstáculos e tenta colocar o adversário a 8 m. Durante 1,25 s os dois podem andar com proteção e bloqueio de ataques e habilidades. F6 alterna entradas no Editor.
- `ArcaneDemoObject`, `ArcaneTerrainPresentation`, `ArcaneTerrain.shader`, `ArenaStone.shader` e `ArcaneMasonry.shader` apresentam elementos de terreno, piso e estruturas. A parede prismática usa o eixo fino como normal e interrompe a curva do projétil após o rebote. Mantida a lista de compatibilidade I15 do catálogo atual, incluindo as flechas marcadas como refletíveis.
- O cristal não tinha gatilho nas habilidades disponíveis. Foi escolhido `Mage_S1_B` no asset e em `PrototypeDataFactory`. Oito fragmentos saem do cristal, a 75% da velocidade e 22% do dano original, com o mesmo conjunto de alvos resolvidos para limitar o contato por vítima. A moita oculta da mira e do bot de fora, permite dano e recupera a cobertura em 18 s. Ações passam por `AbilityController.V1`, `Hitbox`, `SeekingProjectileMover`, `OwnedAbilityEffect`, `SmokeField` e `SmokeVisibility`.
- `CharacterVisualAnimator` ajusta antecipação e recuperação do ataque, ombros, braços e corda do arco. `CombatVFXRouter`, `ArcaneFieldPresentation`, `SkillVfxMotion` e `RangedSkillRibbons` apresentam gestos e efeitos de habilidades do Mago e Arqueiro. A nova camada de efeitos exclui o ataque básico.

## Evidência em 20/12/2026

- [Planta dos encaixes](../evidencias/BRX-VISUAL-015/planta.png) gerada a partir da cena e das permutações. [Projeção das estruturas](../evidencias/BRX-VISUAL-015/estruturas.png) gerada com a geometria C# adaptada a System.Numerics e desenho de triângulos fora do Editor. Piso e iluminação aproximados. Sem simulação de URP, VFX ou personagens. Inspeção levou a diferenciar os setores com arcos, colunas e copas. A projeção final inclui 23.002 triângulos de cenário procedural.
- PASSOU — `node Tools/Engineering/arena-layout.cjs` conferiu 4 configurações × 9 entradas em X/Z, 8 coberturas, 22 itens e 6 elementos arcanos por configuração. A busca real considera os colisores presentes em tempo de execução.
- PASSOU — `node --test Tools/Engineering/engineering.test.cjs` 16/16 e `node Tools/Engineering/validate.cjs`. Compilações C# por Roslyn incluído na Unity 6000.6.1f1, usando referências Bee locais e saídas isoladas em Logs, para runtime com UNITY_EDITOR, runtime com UNITY_ANDROID sem Editor e ferramentas de Editor. Zero erros. Avisos CS0618 preexistentes em WorldPickup, PrototypeLiveTests.Lab001 e PrototypeVisualValidation.
- BLOQUEADO — `PrototypeLiveTestLauncher.RunBatch` saiu 198 antes da importação por licença indisponível. Hub 4.0.2 aguardando aceite dos termos. NÃO EXECUTADO — importação de shaders, matriz Unity, capturas reais e testes no Android. Sem APK nem publicação. Sem revisão independente de aceitação.
- Próximo passo após liberar a licença — executar Battle Royale X → Prototype 01 → Run Live Test Matrix com renderização. Conferir `PrototypeLiveTests.Arena.cs`, saída em `Logs/Arena015`, gestos aos 0,21 s, áreas aos 1,12 s, colisões, menu e perspectiva dos dois lados. O relatório anterior do laboratório não valida esta revisão.
- Responsáveis — movimento, conjuradores e terreno visual em arquivos separados. Integração, interações, mapa e testes pelo responsável principal após o encerramento dessas edições. Para desfazer, reverter somente o commit desta tarefa. Nenhuma cena foi regenerada.
