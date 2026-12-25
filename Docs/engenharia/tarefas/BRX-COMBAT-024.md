# BRX-COMBAT-024 — X1 por vida perdida e efeitos das quatro classes

## Critério e escopo

O objetivo é que o vencedor também tenha perdido quase toda a vida. Para a análise adotei até 15% de vida restante como vitória apertada. É um limite de relatório, sem influência sobre a partida. Um empate em número de vitórias pode esconder vitórias largas. Os HP iniciais são 125 para Guerreiro, 85 para Assassino e 95 para Mago e Arqueiro. Perda é a diferença líquida entre vida inicial e final dividida pela inicial. Para o perdedor é 100%. A margem é a fração de HP restante do vencedor em cada duelo. A mediana e a média das margens usam apenas vitórias. Os pontos de vida da tabela são a média dos pontos restantes de quem venceu.

Setor A cobre Defesa, dano de duas habilidades, decisões dos bots e apresentação. Consumidores B/C incluem os quatro personagens, combate físico e mágico, equipamento, câmera e testes do laboratório. Preservar imunidade, bloqueio, cadência, comandos, regra elemental e autoridade do combate. Sem bônus por ser bot, por estar perdendo ou por identidade do adversário. Efeitos não geram dano.

## Como reproduzir

Na raiz local, Unity 6000.6.1f1 com alvo Android e renderização habilitada, executar `-batchmode -projectPath . -buildTarget Android -executeMethod BattleRoyaleX.EditorTools.PrototypeLiveTestLauncher.RunBatch -brxDuels`. O lançador fecha o Editor. Depois executar `node Tools/Engineering/duels.cjs Logs/Duels024/rounds.csv` para verificar os pares e imprimir o relatório.

Os bots do Royale em modo normal começam sem equipamento no ponto central livre de obstáculos. Há 6 pares, 9 combinações dos kits AAA, BBB e CCC (0, 1 e 2), 3 distâncias (1,6 m, 5 m e 10 m) e 2 lados. A semente é 24000 + 100i + 10j + k, com índices de classe i e j de 0 a 3 e k de 0 a 8. Passo de simulação de 1/30 s. O duelo termina na primeira morte ou aos 25 segundos, sem renascimento. As outras duas classes ficam inativas fora de alcance, com mapa, itens e zona suspensos durante as medições. Não são 324 jogadores independentes. Lados espelhados podem dar a mesma luta. Os kits mistos, a navegação com obstáculos e a diferença de habilidade entre pessoas precisam de avaliação separada.

A [amostra inicial](../evidencias/BRX-COMBAT-024/base.csv) usou 108 lutas com apenas uma distância por par de kits, índice (kit1 + kit2) módulo 3. Houve uma morte dupla, marcada como draw. Abaixo, a comparação pareada usa apenas as mesmas 108 condições. Os demais dados usam a grade completa. Os CSVs registram HP com uma decimal.

## Efeitos na câmera da arena

As imagens de referência foram consultadas apenas para comparar legibilidade. As malhas são originais e usam os materiais do projeto. As capturas de básicos e ultimates são do Editor com a câmera centralizada a uma posição fixa, sem interface de toque. Cada imagem mostra um instante. A captura dos Ecos usa uma câmera de diagnóstico mais próxima.

| Classe e referência | Comparação e ajuste | Básico antes | Básico depois | Contato | Habilidade |
|---|---|---|---|---|---|
| Guerreiro, [Terizla](https://www.idntimes.com/tech/games/tips-maksimalkan-potensi-hero-terizla-mobile-legends-c1c2-01-plpky-c9wnhf) | A referência abre fissuras em volta do impacto. O corte quase sumia na vista superior. O primeiro arco agora varre o chão e o Bastião abre doze fissuras dentro do raio. | [Antes](../evidencias/BRX-COMBAT-024/antes0.png) | [Arco](../evidencias/BRX-COMBAT-024/basic0.png) | [Faíscas](../evidencias/BRX-COMBAT-024/hit0.png) | [Bastião](../evidencias/BRX-COMBAT-024/skill0.png) |
| Assassino, [Benedetta](https://gamingonphone.com/news/mobile-legends-bendetta-overview/) | A referência separa a silhueta do rastro. O limite de 28 filhos do roteador já era ultrapassado pelo mapa. O novo grupo conta só os efeitos transitórios da classe. Arcos violeta e prata alternam o sentido do corte e se cruzam no terceiro golpe. | [Antes](../evidencias/BRX-COMBAT-024/antes1.png) | [Corte](../evidencias/BRX-COMBAT-024/basic1.png) | [Contato](../evidencias/BRX-COMBAT-024/hit1.png) | [Cinco Cortes](../evidencias/BRX-COMBAT-024/skill1.png) |
| Mago, [Eudora](https://esports.gg/news/mobile-legends-bang-bang/mlbb-eudora-revamp-advanced-server-preview-release-date/) | A referência tem núcleo branco e ramificações azuis. O orbe ganhou uma esteira helicoidal. Raios da tempestade mudam de trajeto por pulsos. Os Ecos usam uma malha para tronco, seis ramificações, centro e trilha. | [Antes](../evidencias/BRX-COMBAT-024/antes2.png) | [Orbe](../evidencias/BRX-COMBAT-024/basic2.png) | [Contato](../evidencias/BRX-COMBAT-024/hit2.png) | [Tempestade](../evidencias/BRX-COMBAT-024/skill2.png) |
| Arqueiro, [Miya](https://www.ggwp.id/esports/moba/miya-mobile-legends-next-00-75s8z-3v0gtj) | A referência destaca hastes luminosas. O disparo básico ganhou cauda dupla e a chuva ganhou pontas mais abertas e halo na cor da habilidade. | [Antes](../evidencias/BRX-COMBAT-024/antes3.png) | [Flecha](../evidencias/BRX-COMBAT-024/basic3.png) | [Contato](../evidencias/BRX-COMBAT-024/hit3.png) | [Chuva](../evidencias/BRX-COMBAT-024/skill3.png) |

[Raio dos Ecos antes](../evidencias/BRX-COMBAT-022/br-ecos.png) e [depois](../evidencias/BRX-COMBAT-024/br-ecos.png). O teste desliga uma camada por vez e conta pixels com aumento de mais de 45 na soma RGB no mesmo quadro. O efeito do Assassino falhou antes do reparo em Logs/duel024-trial.log. O teste verifica contribuição visual, sem atribuir uma nota de qualidade aos gráficos.

## Regras do candidato

- Básicos com alcance acima de 5 m têm dano integral até 5 m de separação no impacto. A redução cresce linearmente até 45% aos 11 m e fica nesse teto. Não afeta a Flecha Pesada.
- O Guerreiro em movimento na direção da fonte de dano, dentro de um cone de 60 graus de cada lado, tem proteção crescente entre 2 e 4 m, até 25%. O Arqueiro reduz em até 32% o dano físico de habilidades classificadas como deslocamento a até 2 m. A proteção diminui até zero aos 4 m. Ambos os fatores são anteriores à defesa elemental e não alteram a soma de armadura e habilidade defensiva.
- A Rajada Perfurante passa de 8 para 5,5 por flecha (33 se as seis acertarem, antes de outros fatores). A Armadilha Gravitacional passa de 4 para 11. Dados e gerador foram modificados juntos. Não houve regeneração global dos assets.
- O bot distingue a guarda do primeiro slot ofensivo, continua fazendo tentativas sujeitas às regras normais durante a proteção, ajusta distância e recuo, usa os Passos Laterais em diagonal e espera entrar no alcance antes de mirar a chuva e a armadilha.
- No ensaio intermediário de 324 duelos, Guerreiro e Arqueiro dividiram 27 vitórias para cada, mas a margem média era 55,7%. Outro ensaio deu 44 vitórias do Assassino contra 10 do Arqueiro. Esses resultados motivaram os ajustes acima. Não escolher um vencedor por sorteio, ocultar vitórias largas ou alterar HP durante o duelo para aproximar resultados.

## Margens antes da calibração

| Duelo | Vitórias | Perda média 1 | Perda média 2 | HP restante | Margem média | Mediana | Até 15% | Duplos | Tempo |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Guerreiro × Assassino | 6 × 11 | 85,9% | 80,2% | 34,4 | 33,9% | 33,8% | 5/17 | 1 | 0 |
| Guerreiro × Mago | 0 × 18 | 100,0% | 17,3% | 78,5 | 82,7% | 82,7% | 0/18 | 0 | 0 |
| Guerreiro × Arqueiro | 1 × 17 | 99,1% | 24,3% | 73,0 | 76,6% | 77,9% | 0/18 | 0 | 0 |
| Assassino × Mago | 5 × 13 | 83,6% | 86,8% | 26,5 | 29,6% | 21,9% | 7/18 | 0 | 0 |
| Assassino × Arqueiro | 6 × 12 | 85,8% | 85,7% | 25,7 | 28,6% | 5,8% | 10/18 | 0 | 0 |
| Mago × Arqueiro | 0 × 18 | 100,0% | 37,8% | 59,1 | 62,2% | 70,5% | 1/18 | 0 | 0 |
| Total | 18 × 89 | 92,5% | 55,1% | 49,7 | 52,4% | 57,6% | 23/107 | 1 | 0 |

## [Mesmos cenários depois](../evidencias/BRX-COMBAT-024/comparavel.csv)

| Duelo | Vitórias | Perda média 1 | Perda média 2 | HP restante | Margem média | Mediana | Até 15% | Duplos | Tempo |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Guerreiro × Assassino | 14 × 4 | 76,1% | 95,0% | 34,2 | 29,0% | 22,4% | 2/18 | 0 | 0 |
| Guerreiro × Mago | 10 × 8 | 86,7% | 80,6% | 35,1 | 32,7% | 31,8% | 5/18 | 0 | 0 |
| Guerreiro × Arqueiro | 12 × 6 | 82,5% | 83,8% | 37,2 | 33,7% | 36,2% | 4/18 | 0 | 0 |
| Assassino × Mago | 12 × 6 | 67,5% | 96,2% | 31,2 | 36,2% | 35,3% | 6/18 | 0 | 0 |
| Assassino × Arqueiro | 11 × 7 | 77,2% | 94,6% | 24,4 | 28,1% | 19,8% | 6/18 | 0 | 0 |
| Mago × Arqueiro | 11 × 7 | 82,3% | 87,7% | 28,5 | 30,0% | 30,4% | 5/18 | 0 | 0 |
| Total | 70 × 38 | 78,7% | 89,6% | 31,8 | 31,6% | 29,4% | 28/108 | 0 | 0 |

## [Grade completa da versão candidata](../evidencias/BRX-COMBAT-024/rounds.csv)

| Duelo | Vitórias | Perda média 1 | Perda média 2 | HP restante | Margem média | Mediana | Até 15% | Duplos | Tempo |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Guerreiro × Assassino | 34 × 20 | 78,1% | 85,6% | 39,7 | 36,4% | 34,2% | 9/54 | 0 | 0 |
| Guerreiro × Mago | 30 × 24 | 87,1% | 85,7% | 29,8 | 27,3% | 25,8% | 18/54 | 0 | 0 |
| Guerreiro × Arqueiro | 34 × 20 | 79,1% | 85,0% | 40,5 | 36,0% | 37,6% | 13/54 | 0 | 0 |
| Assassino × Mago | 30 × 24 | 76,0% | 91,9% | 28,1 | 32,1% | 28,2% | 14/54 | 0 | 0 |
| Assassino × Arqueiro | 29 × 25 | 80,1% | 92,8% | 23,8 | 27,1% | 19,6% | 22/54 | 0 | 0 |
| Mago × Arqueiro | 24 × 30 | 86,9% | 79,9% | 31,6 | 33,3% | 34,9% | 16/54 | 0 | 0 |
| Total | 181 × 143 | 81,2% | 86,8% | 32,2 | 32,0% | 28,6% | 92/324 | 0 | 0 |

## Leitura do resultado

Nas 108 condições comuns a margem média passou de 52,4% para 31,6%. Guerreiro × Mago, Guerreiro × Arqueiro e Mago × Arqueiro melhoraram de forma mais clara. Assassino × Mago piorou nesse recorte (29,6% para 36,2%). Em Assassino × Arqueiro a média mudou pouco, com menos finais apertados naquele recorte. A queda da média geral não significa que todos os pares melhoraram.

Na grade completa, 92 de 324 terminaram com até 15% de HP. As quatro classes venceram e perderam contra todas as demais. Restam 232 vitórias acima da faixa adotada, com maior margem média em Guerreiro × Assassino. Os resultados por variante e distância ainda importam. O Assassino ganhou 29 vezes do Arqueiro e perdeu 25, com mediana de 19,6%. O Guerreiro ganhou mais que perdeu nos três confrontos. Não há evidência de igualdade completa.

## Verificações

A primeira matriz geral (Logs/element020-balance24-first.log) teve 481 aprovações e uma falha. A explosão de área R02 carregava o ID do básico e sofria a redução de alcance. O CombatResolver passou a informar AttackKind.Area sem perder o ID consultado pelas regras de defesa. DefenseController limita a queda por alcance aos projéteis básicos. As explosões continuam tomando a decisão de defesa uma vez por alvo.

[Ensaio final de duelos e renderização](../evidencias/BRX-COMBAT-024/testes.md) em Logs/duel024-final.log, 24 verificações aprovadas e zero falhas após a correção. Diferenças de 3.694, 2.815, 1.266 e 2.204 pixels nos básicos, respectivamente Guerreiro, Assassino, Mago e Arqueiro. As imagens de contato ocorrem depois do disparo e não medem dano sozinhas.

[Repetição da matriz](../../TEST_RESULTS_LAB_001.md) em Logs/element020-balance24.log, mesmo lançador sem -brxDuels. Saída 0 com 482 verificações de Play Mode e 48 visuais aprovadas, zero falhas. Os Ecos iluminaram 33.448 pixels na comparação da malha. O Editor continua registrando ArgumentOutOfRangeException no índice UnityEditor.Search.SearchDatabase antes da execução. Nenhum erro capturado durante os testes. Validador de engenharia aprovado, 16 testes de engenharia e 10 testes offline do publicador passaram. Revisão independente e testes físicos NÃO EXECUTADOS. Equilíbrio, toque e FPS em Android AGUARDANDO_VALIDACAO. Para desfazer, reverter o commit desta tarefa e repetir a validação.
