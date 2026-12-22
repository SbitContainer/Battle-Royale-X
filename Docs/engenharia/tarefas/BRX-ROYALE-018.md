# BRX-ROYALE-018 — Quatro classes na arena local

Pedido de 22/12/2026. Quem joga controla uma classe, as demais lutam entre si e com o jogador. A partida é contínua para testar os kits e o mapa. Referência em [direção do jogo](../../GAME_DIRECTION_ROADMAP.md), capítulos 13–18 e 32–35, com três bots ativos no lugar da população futura do capítulo 38.

- Setor A — mundo, combate e ciclo de vida dos participantes.
- Consumidores B/C — seleção de classe, IA, controles, câmera, HUD, inventário, shaders e apresentações.
- Esperado — entradas distintas, convergência ao centro, transferência de controle, mortes independentes, kits rotativos e básicos sem recuo em acertos comuns.
- Limites — conservar impactos das habilidades e choques, regras de invisibilidade, autoridade de dano e acesso ao duelo. Sem partida em rede, simulação de população, Guardiões, Titã ou distribuição Android.

## Como testar

Na próxima compilação mobile a abertura entra no Royale. Em MENU / SKILLS, escolher uma classe viva transfere o controle sem teleporte, cura ou reposição de recursos. A anterior vira bot. O menu pausa o relógio, inclusive para renascimentos. Fechar o menu para o tempo voltar a correr. TREINO 1 x 1 recarrega a cena do duelo. BATTLE ROYALE entra novamente no modo de quatro. No Editor, F7 inicia ou reinicia e Tab alterna entre classes vivas.

NOVA PARTIDA / LADO reinicia a partida inteira, com outro arranjo e kits iniciais. Oito orientações permitem escolher a borda. Auto alterna uma direção cardinal para preservar a saída pelos lados. Os botões de variação continuam disponíveis. O modo parado ou parado com ataque se aplica aos três bots. RESET CD + VIDA restaura vida e recargas dos quatro e antecipa o retorno dos mortos. Os vivos preservam energia e kit. A recarga por item continua separada.

## Parâmetros iniciais para teste

- 90 × 90 m, nove setores de 30 m em quatro arranjos cíclicos. Jardim Arcano, Santuário Prismático e Ruínas de Ressonância compartilham seis interações e recebem duas adicionais por identidade. Há corredores centrais, diagonais, coberturas e borda física.
- 26 itens iniciais. Nove runas resolvem a classe na coleta, nove suprimentos usam a lista existente e oito ultimates B/C são específicas. O mapa mostra a posição do jogador e a zona, sem rastrear alvos invisíveis. A zona de raio 8 m muda a cada 32 s, com aviso nos últimos 5 s, sem dano de fechamento. Eliminações dentro dela têm 50% de chance de deixar uma runa no chão, até 34 itens simultâneos. Airdrop original restrito ao duelo.
- Aproximação inicial ao centro seguida por busca de oponente visível, distância preferida por classe, defesa reativa, recasts e reposicionamento. Os bots recebem seus kits diretamente e não fazem coleta autônoma. A marcha usa sondas locais para contornar coberturas.
- Ao morrer, cada participante aguarda 3 s, retorna ao próprio lado com vida e energia cheias e 1,25 s de proteção sem ataques. O jogador mantém variantes. Cada bot avança uma ou duas posições por slot de acordo com a classe e o slot, sempre percorrendo A, B e C em três vidas. Isso garante cobertura de cada variante, sem pretensão de sortear todas as 27 combinações.
- Dano inicial do básico do Guerreiro 13 → 15, Assassino 15 → 17, Mago 9 → 10 e Arqueiro 8 → 9. Mantidos multiplicadores de combo, cadência e choque bilateral. O brilho de contato acompanha a vítima por uma fração de segundo. A apresentação de lançamento do Mago e do Arqueiro ganha movimento e brilho em camadas. A lógica de acerto continua no combate.

## Verificações

A primeira compilação detectou CS0103 no acesso a Application. Foi qualificado com UnityEngine. A primeira matriz compilada registrou 427 aprovações e três falhas. O teste de redução do contra-ataque passou a calcular (15 + 6) × 0,25. As posições dos itens foram afastadas dos spawns e a coleta automática durante a proteção de entrada foi bloqueada. A seleção entre rodadas agora restaura os mortos antes de tentar assumir a próxima classe. Antes disso, a tentativa podia deixar o Guerreiro como humano parado no teste seguinte. A segunda matriz passou em 439 verificações, antes da revisão visual e da ampliação de casos.

Rodada final em Unity 6000.6.1f1, Play Mode com alvo Android, via `PrototypeLiveTestLauncher.RunBatch`, dois workers, passo de simulação 1/60. [Relatório integral](../../TEST_RESULTS_LAB_001.md) com 442 aprovações e zero falhas, processo encerrado com código 0. Inclui 36 verificações BR018 e a comparação de pixels do impacto. Os quatro arranjos tiveram 26 itens, os 144 pontos de partida estavam livres e em cada partida os três bots entraram no raio central, agiram e houve dano. Testados retorno individual, kit do humano, rotação de três slots, troca de controle inclusive com classe morta, reset por botão, runa adaptativa, limite de drop e mudança da zona. O validador de documentos e os 16 testes de engenharia passaram.

Capturas da câmera com enquadramento de teste em 1280 × 720, sem interface de toque sobreposta. [Mapa](../evidencias/BRX-ROYALE-018/br-mapa.png), [centro e luta](../evidencias/BRX-ROYALE-018/br-centro.png) e [impacto](../evidencias/BRX-ROYALE-018/br-impacto.png). A comparação com a malha de impacto desligada mediu 878 pixels iluminados no quadro. A cena também apresentou as camadas de Tempestade e Chuva de Flechas.

A indexação do Editor registrou ArgumentOutOfRangeException em UnityEditor.Search.SearchInit.IndexationOnStartup antes da matriz. Não ocorreram erros durante as verificações em Play Mode. APK, publicação, instalação e teste físico NÃO EXECUTADOS nesta etapa. AGUARDANDO_VALIDACAO no aparelho para toque, legibilidade, retorno ao duelo, desempenho e equilíbrio das quatro classes.
