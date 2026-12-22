# BRX-ROYALE-020 — mapa, combate e conjuntos elementais

## Escopo

O mundo, o motor, as interações de combate e o inventário são o setor A. Os consumidores B/C são os quatro personagens, bots, toque, câmera, HUD, materiais, eventos e testes. O esperado era ampliar o Royale para nove vezes a área, impedir travessias de sólidos, facilitar a mira, distinguir choques e permitir montar dois conjuntos. Preservar o alcance e a curva dos básicos do Mago e do Arqueiro, a esquiva, o duelo, a autoridade de dano e as interações de terreno. Sem ataque básico adicional, distribuição Android ou importação de arte de terceiros.

## Como experimentar

No Royale, aproxime-se de um item, toque em **PEGAR** e toque no item do inventário para usá-lo. Consulte **MENU / SKILLS** para conferir cada elemento. A combinação é individual por personagem e permanece ao trocar de controle. A partida nova limpa os conjuntos. Os bots mantêm a rotação de habilidades e recebem novos elementos de runa ao renascer. A coleta autônoma dos bots fica fora desta etapa.

| Classe | Conjunto de ataque | Conjunto defensivo |
| --- | --- | --- |
| Guerreiro e Assassino | Arma do básico + S2 + ultimate | Armadura + S1 |
| Mago e Arqueiro | Arma do básico + S1 + ultimate | Armadura + S2 |

Valores iniciais de teste escolhidos para esta rodada. Fogo em laranja, gelo em azul, raio em violeta e natureza em verde. Um tipo de básico por classe. As armas mudam a afinidade. O pico de 80% se aplica à parcela elemental do dano dos ataques alinhados. O multiplicador próprio de cada habilidade continua valendo. Um conjunto ofensivo completo e outro defensivo podem ter cores diferentes. As auras e descargas acompanham o personagem e respeitam visibilidade e morte.

- A arma concede 20% no próprio elemento e mais 30 pontos por encaixe ofensivo correspondente. Ataque de outro elemento recebe 5%. Sem afinidade não há bônus.
- A armadura reduz em 8% os outros três elementos, 20% o próprio ou 35% quando a defesa combina. Dano neutro não recebe redução elemental.
- A volta de uma coleta fixa às 60 s usa o relógio da partida. Sorteia suprimento, arma, armadura ou runa. As 324 posições iniciais são renováveis. As até oito quedas adicionais por eliminações na zona continuam eventuais.
- Os 81 módulos de 30 m formam nove regiões de 90 m em quatro arranjos. Há 270 moitas. Coberturas e paredes prismáticas bloqueiam a passagem. A barreira de fase continua atravessável por personagens. As paredes mágicas foram alinhadas ao eixo visual. A câmera acompanha um alvo, com inclinação de 63 graus e distância de 17,8 m.
- No toque curto a assistência corpo a corpo seleciona um inimigo visível e próximo. Arrastar mantém a direção manual. Um novo comando durante a janela de combo também orienta a próxima passada. A animação de corrida usa o deslocamento real.
- A Guarda de Aço envolve todo o Guerreiro. Habilidades ofensivas com caixas de contato móveis que se encontram geram uma onda com 35% da soma dos danos, raio mínimo de 2,5 m e contribuições elementais ponderadas. Quem estiver no raio pode ser atingido, inclusive os lançadores. A defesa é resolvida uma vez por alvo. Campos persistentes, ações sem contato e habilidades puramente defensivas não geram uma cadeia de explosões. O choque físico dos básicos conserva sua própria regra.

## Vídeo e comparação

[Vídeo de 22 segundos](../evidencias/BRX-ROYALE-020/combate.mp4) com [mapa](../evidencias/BRX-ROYALE-020/br-mapa.png) de 0 a 3 s, captura contínua do Play Mode de 3 a 13 s e comentários de 13 a 22 s. A simulação posiciona e equipa os quatro atores, aciona a Guarda e o disparo cruzado, depois libera os bots e acompanha um sobrevivente quando necessário. São 300 quadros da câmera de jogo a cada dois passos de 1/60 s, sem interface móvel sobreposta. Os demais quadros vêm das capturas fixas da própria Unity. A gravação não mede FPS em tempo real.

Comparei com as [imagens oficiais de Mobile Legends no Google Play](https://play.google.com/store/apps/details?id=com.mobile.legends&hl=en&gl=BR). Na referência as margens de pedra curvas e as sombras frias separam os caminhos da vegetação. No Royale, as sombras de contato, o contraste da relva e as barras de vida ajudam a acompanhar os quatro corpos. Na vista geral a repetição dos módulos ainda aparece. A [Guarda](../evidencias/BRX-ROYALE-020/br-guarda.png) distingue bem a defesa do [choque](../evidencias/BRX-ROYALE-020/br-choque.png). No [disparo cruzado](../evidencias/BRX-ROYALE-020/luta.jpg) os projéteis já desapareceram, o terceiro jogador perdeu vida e o escudo continua ativo. Durante a rajada múltipla há sobreposição de orbes, flechas e texto. A geometria dos personagens e da vegetação permanece mais simples que na referência. A comparação é visual e qualitativa, sem medir velocidade ou interpolação no outro jogo.

## Verificações e recuperação

Unity 6000.6.1f1 com alvo Android e Play Mode pela entrada `PrototypeLiveTestLauncher.RunBatch`. Primeira passagem com 441 aprovações e uma falha de distância na entrada. Reposicionado o equipamento. Segunda com 454 aprovações. A revisão dos quadros revelou o orbe ainda visível após o choque. Ajustados o descarte dos projéteis, a mira encadeada, a passada junto às paredes e o contraste do cenário.

Rodada final com saída 0 e [456 aprovações, zero falhas](../../TEST_RESULTS_LAB_001.md), além de 48 verificações estruturais visuais. Os quatro arranjos passaram com 324 itens e 144 posições iniciais livres. Movimento em oito direções de 1,741 m em 24 quadros na pista de teste. O ensaio do relógio consulta 59,98 s e 60,01 s após a coleta. Há teste direto de choque e teste com o Mago e o Arqueiro disparando suas habilidades reais. O impacto do básico alterou 1.768 pixels no teste de visibilidade. O Editor registrou ArgumentOutOfRangeException em UnityEditor.Search durante a indexação inicial. A matriz não registrou exceções durante o jogo. O validador de documentação e os 16 testes de engenharia passaram.

Android físico, avaliação de toque, fluidez, todas as combinações visuais e equilíbrio dos percentuais continuam **AGUARDANDO_VALIDACAO**. Geração, publicação e instalação de APK **NÃO EXECUTADAS**. O canal permanece no 21. Um único autor. Para desfazer, reverter somente o commit BRX-ROYALE-020, incluindo os arquivos de teste, shaders, scripts, metadados e registros correspondentes, e repetir a matriz anterior.
