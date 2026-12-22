# BRX-COMBAT-022 — assistência, equipamento e Ecos Arcanos

## Pedido e limites

Setor A inclui entrada, habilidades, hitboxes, regeneração e coleta do Royale. Consumidores B/C incluem o controle dos bots, UI móvel, dados gerados, efeitos, defesa e testes. O resultado esperado é apontar pelo analógico sem alvo, manter a mira manual, tornar o equipamento legível e distinguir o centro e a trilha de cada salto. Preservar os tempos do combo, o alcance frontal dos básicos, a resolução de defesa, as paredes e a autoridade do combate sobre a apresentação. Sem nova distribuição Android.

## Como testar

- Use o analógico e toque no ataque ou habilidade. O alvo visível mais próximo dentro do alcance tem prioridade na assistência. Arraste para definir a direção à mão. Efeitos sobre o próprio personagem preservam o centro. Perseguição mantém a exigência de alvo. A escolha de um eco tem prioridade sobre inimigos. O analógico entrega velocidade plena a partir de 80% do curso.
- Passe a até 2 m de uma coleta comum. O item vai para a mochila quando há espaço. Toque em **EQUIPAR** no item. Com mochila cheia, o botão próximo equipa diretamente o equipamento elemental sem descartar outro item da mochila. Armadura nova substitui a anterior. No celular, a escolha de uma das três recompensas de airdrop continua manual.
- Confira as cores nos botões e os valores em **MENU / SKILLS**. A arma define o básico e combina com o slot ofensivo e a ultimate para bônus de 20%, 50% ou 80%. A defesa usa S1 no Guerreiro e Assassino, S2 no Mago e Arqueiro. A armadura reduz 35% no próprio elemento, mais 30 pontos com defesa igual, sem depender da arma. Mantidos 8% nos demais elementos e zero no neutro.
- Poções de cura e essência saíram dos pontos de coleta e dos sorteios. Os dados históricos continuam para compatibilidade e testes isolados do inventário. Após 5 s fora de combate, a vida que faltava se recupera ao longo de 6 s. Dano e interações defensivas reiniciam o prazo.
- Compare o mesmo personagem ao alternar entre humano e bot. Não foi encontrado multiplicador exclusivo da IA. O Assassino já tem 6,6 m/s, 17 de dano base e 0,10 s de preparação no básico. O Guerreiro tem 4,9 m/s, 15 e 0,15 s. Kits e efeitos temporários variam. A IA usa entrada plena ao se aproximar. A comparação automática cobre os parâmetros no mesmo ator com o mesmo kit. A sensação de vantagem e a taxa real de acerto em uma partida precisam de teste no celular.

## Parâmetros experimentais

| Ação | Resultado |
| --- | --- |
| Básico corpo a corpo | Largura de 1,65 m no Assassino e 2 m no Guerreiro. Alcance frontal preservado em 1,65 e 2,2 m, respectivamente. |
| Mago e Arqueiro | Projéteis básicos a 26 m/s com fases de 0,16 + 0,12 + 0,18 s. Varredura de contato entre projéteis para reduzir perdas entre quadros. O Mago mantém curva de até 20° e alcance de 8 m. |
| Arqueiro | Mira do básico assistido em linha exata de 100% até 5 m, 80% a 10 m e 60% a 15 m. Um acumulador alterna desvios laterais nos disparos restantes. A proporção descreve a direção inicial. O impacto depende de movimento e colisão. Mira manual e Sobrecarga preservam suas regras. |
| Flecha Pesada | Toque curto ou arraste, largura de 2 m, velocidade de 65 m/s e alcance de 22 m. O dano continua crescendo com a distância. |
| Ecos Arcanos | Três ecos percorrem até 4,5 m em 0,36 s e lançam um orbe de 3 cada. Janela de 4 s após 0,4 s, com intervalo mínimo de 0,18 s entre saltos. Cada escolha consome um eco. A descarga vertical dá 16 no centro inicial de raio 1,2 m. A trilha atinge com 5 até 0,6 m do segmento. Na sobreposição vale o centro uma vez, antes de modificadores e defesa. |

## Evidência

A primeira rodada registrou 457 aprovações e duas falhas. A ampliação frontal permitia contato antes do choque físico. Mantida a largura nova, o alcance frontal voltou ao original. O teste de erro lateral da Travessia passou a apontar manualmente para fora do alvo, pois o toque simples agora aponta para o inimigo em alcance. Segunda rodada com 474 aprovações e zero falhas.

[Captura do primeiro salto na Unity](../evidencias/BRX-COMBAT-022/br-ecos.png). O cenário controlado posiciona um alvo no centro, outro na trilha e mostra os dois ecos restantes. Câmera de diagnóstico sem interface sobreposta.

Candidato final após acrescentar equipamento direto e verificar disparos sucessivos. Unity 6000.6.1f1 com alvo Android, em modo de lote com BattleRoyaleX.EditorTools.PrototypeLiveTestLauncher.RunBatch, saída 0. [Matriz de Play Mode](../../TEST_RESULTS_LAB_001.md) com 477 aprovações e zero falhas. Validação visual automática com 48 aprovações e zero falhas. O Editor ainda registrou ArgumentOutOfRangeException em UnityEditor.Search.SearchDatabase antes dos testes. Nenhum erro capturado durante a matriz. Os botões foram exercitados com EventSystem.

Ferramentas de engenharia com node Tools/Engineering/validate.cjs e node --test Tools/Engineering/engineering.test.cjs. Reprodução física, FPS, revisão independente, APK, publicação e instalação NÃO EXECUTADOS. Toque real, balanço e leitura dos efeitos em Android AGUARDANDO_VALIDACAO. Para desfazer, reverter somente o commit desta tarefa.
