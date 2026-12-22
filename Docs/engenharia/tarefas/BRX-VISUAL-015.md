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

## Revisão visual no Editor em 21/12/2026

A licença foi liberada. A abertura no diretório sincronizado parou na compilação. O ensaio com renderização usou uma cópia temporária fora do OneDrive de `Assets`, `Packages` e `ProjectSettings` de `1d90453`. Unity 6000.6.1f1, alvo Android, método `BattleRoyaleX.EditorTools.PrototypeLiveTestLauncher.RunBatch`. A cena e as configurações do projeto de trabalho foram preservadas.

Na primeira rodada passaram 48 verificações visuais de estrutura e 403 verificações em Play Mode. As imagens mostraram raios tênues sobre as pedras e flechas com pouco contraste. Em `RangedSkillRibbons`, a Tempestade ganhou núcleo, halo azul, ramificação e onda no piso. Na Chuva, a ponta e o rastro acompanham a posição de cada flecha existente. Os dois efeitos continuam usando uma malha por campo, sem novos colisores, materiais por flecha, pulsos de dano ou mudanças de cadência.

`PrototypeLiveTests.Arena` passou a registrar também o enquadramento da câmera do jogo e a alinhar as barras à câmera temporária durante a captura. A vista geral ganhou margem. As imagens usam o render da câmera em 1280 × 720, sem a interface de toque sobreposta.

### Resultado de 21/12

- A segunda rodada repetiu 48/48 e 403/403. Na rodada final, as duas novas comparações elevaram a [matriz de Play Mode](../../TEST_RESULTS_LAB_001.md) a 405/405. Verificações de estrutura visual 48/48. Código de saída 0 nas três execuções completas. Passo de captura de 1/60 s, sem medição de FPS.
- Na mesma posição, câmera e instante, desligar só a malha dos rastros reduziu a soma RGB em mais de 45 em 70.518 pixels na Tempestade e 7.897 na Chuva. O mínimo exigido é mais de 200 pixels em cada caso. O controle separado de Ecos Arcanos encontrou 5.249 pixels diferentes. Três clones visíveis, ataque básico e outra habilidade disponíveis durante a escolha, teleporte por arraste e expiração aprovados no Editor.
- A revisão das capturas também identificou barras inclinadas ao deslocar a câmera de teste entre quadros. As quatro rotinas de captura agora orientam e restauram as barras ao renderizar. Conferidas as 20 imagens listadas abaixo. A captura estática permite avaliar enquadramento e contraste. A fluidez percebida continua pendente no aparelho.
- Ambiente — `ArgumentOutOfRangeException` em `UnityEditor.Search.SearchInit.IndexationOnStartup` nas três inicializações antes da primeira verificação de jogo. O Editor também registrou indisponibilidade de renovação do token na abertura. A licença local permitiu executar. Sem erro de compilação C# ou shader e sem exceção detectada durante a matriz. Mantidos os avisos CS0618 anteriores. Nenhuma mudança de licença, indexação ou pacote.
- Engenharia — 16/16 testes, referências locais e 36 pares de entrada conferidos. **NÃO EXECUTADO** em Android físico, incluindo multitouch e custo de renderização. **AGUARDANDO_VALIDACAO** no aparelho. Sem build, instalação ou publicação de APK.

### Capturas originais da rodada final

- [Arena](../evidencias/BRX-VISUAL-015/unity/arena.png), [permutação](../evidencias/BRX-VISUAL-015/unity/setores.png), [Jardim](../evidencias/BRX-VISUAL-015/unity/jardim.png), [Prisma](../evidencias/BRX-VISUAL-015/unity/prisma.png), [Ruínas](../evidencias/BRX-VISUAL-015/unity/ruinas.png) e [fragmentação](../evidencias/BRX-VISUAL-015/unity/cristal.png).
- Mago — [gesto](../evidencias/BRX-VISUAL-015/unity/tempestade-gesto.png), [campo](../evidencias/BRX-VISUAL-015/unity/tempestade.png), [câmera de jogo](../evidencias/BRX-VISUAL-015/unity/tempestade-jogo.png) e [clones](../evidencias/BRX-VISUAL-015/unity/mage-clones-visible.png).
- Arqueiro — [gesto](../evidencias/BRX-VISUAL-015/unity/chuva-gesto.png), [campo](../evidencias/BRX-VISUAL-015/unity/chuva.png) e [câmera de jogo](../evidencias/BRX-VISUAL-015/unity/chuva-jogo.png).
- Guerreiro — [primeiro corte](../evidencias/BRX-VISUAL-015/unity/basic-step-1.png), [segundo](../evidencias/BRX-VISUAL-015/unity/basic-step-2.png), [terceiro](../evidencias/BRX-VISUAL-015/unity/basic-step-3.png) e [Fortaleza](../evidencias/BRX-VISUAL-015/unity/fortress.png).
- Assassino — [adagas](../evidencias/BRX-VISUAL-015/unity/five-daggers.png), [fumaça para o dono](../evidencias/BRX-VISUAL-015/unity/smoke-owner.png) e [vista de fora](../evidencias/BRX-VISUAL-015/unity/smoke-outside.png).

## Evidência em 20/12/2026

- [Planta dos encaixes](../evidencias/BRX-VISUAL-015/planta.png) gerada a partir da cena e das permutações. [Projeção das estruturas](../evidencias/BRX-VISUAL-015/estruturas.png) gerada com a geometria C# adaptada a System.Numerics e desenho de triângulos fora do Editor. Piso e iluminação aproximados. Sem simulação de URP, VFX ou personagens. Inspeção levou a diferenciar os setores com arcos, colunas e copas. A projeção final inclui 23.002 triângulos de cenário procedural.
- PASSOU — `node Tools/Engineering/arena-layout.cjs` conferiu 4 configurações × 9 entradas em X/Z, 8 coberturas, 22 itens e 6 elementos arcanos por configuração. A busca real considera os colisores presentes em tempo de execução.
- PASSOU — `node --test Tools/Engineering/engineering.test.cjs` 16/16 e `node Tools/Engineering/validate.cjs`. Compilações C# por Roslyn incluído na Unity 6000.6.1f1, usando referências Bee locais e saídas isoladas em Logs, para runtime com UNITY_EDITOR, runtime com UNITY_ANDROID sem Editor e ferramentas de Editor. Zero erros. Avisos CS0618 preexistentes em WorldPickup, PrototypeLiveTests.Lab001 e PrototypeVisualValidation.
- BLOQUEADO — `PrototypeLiveTestLauncher.RunBatch` saiu 198 antes da importação por licença indisponível. Hub 4.0.2 aguardando aceite dos termos. NÃO EXECUTADO — importação de shaders, matriz Unity, capturas reais e testes no Android. Sem APK nem publicação. Sem revisão independente de aceitação.
- Próximo passo após liberar a licença — executar Battle Royale X → Prototype 01 → Run Live Test Matrix com renderização. Conferir `PrototypeLiveTests.Arena.cs`, saída em `Logs/Arena015`, gestos aos 0,21 s, áreas aos 1,12 s, colisões, menu e perspectiva dos dois lados. O relatório anterior do laboratório não valida esta revisão.
- Responsáveis — movimento, conjuradores e terreno visual em arquivos separados. Integração, interações, mapa e testes pelo responsável principal após o encerramento dessas edições. Para desfazer, reverter somente o commit desta tarefa. Nenhuma cena foi regenerada.
