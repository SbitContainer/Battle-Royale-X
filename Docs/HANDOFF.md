# Continuação do Battle Royale X

## APK 24 publicado — BRX-RELEASE-025 (25/12/2026)

[Versão 0.9.24-lab](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-24) com BRX-COMBAT-024. [Verificação da atualização 23 → 24](engenharia/tarefas/BRX-RELEASE-025.md). Instalação e avaliação física AGUARDANDO_VALIDACAO.

## Duelos e efeitos — BRX-COMBAT-024 (25/12/2026)

[Comparação, capturas e protocolo](engenharia/tarefas/BRX-COMBAT-024.md) e [324 lutas](engenharia/evidencias/BRX-COMBAT-024/rounds.csv). Margem média comparável de 52,4% para 31,6%. Na grade completa houve 92 vitórias com até 15% de vida restante. Guerreiro × Assassino ainda tem margem média de 36,4%. Corrigido o descarte dos efeitos do Assassino no Royale. Testes no aparelho AGUARDANDO_VALIDACAO.

## APK 23 publicado — BRX-RELEASE-023 (22/12/2026)

**0.9.23-lab, código 23** com as mudanças de BRX-COMBAT-022. O [canal público](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-23) oferece 22 → 23. [Verificações](engenharia/tarefas/BRX-RELEASE-023.md) e [recibo](engenharia/releases/android-lab-23.json). Instalação e avaliação física AGUARDANDO_VALIDACAO.

## Combate, equipamento e Ecos — BRX-COMBAT-022 (22/12/2026)

[Regras e testes](engenharia/tarefas/BRX-COMBAT-022.md) e [captura dos Ecos](engenharia/evidencias/BRX-COMBAT-022/br-ecos.png). No Royale, passe perto para coletar e toque em EQUIPAR. Defesa de 35% + 30%, cura 5 + 6 s, básicos mais largos, mira por analógico, precisão do Arqueiro por distância e três saltos com raio no centro original. Unity com 477/477 em Play Mode e 48/48 verificações visuais. Android AGUARDANDO_VALIDACAO. O APK 22 publicado é anterior a estas mudanças.

## APK 22 publicado — BRX-RELEASE-021 (22/12/2026)

**0.9.22-lab, código 22** disponível em ATUALIZAÇÃO e no [GitHub](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-22). Inclui o mapa de 270 × 270 m, conjuntos elementais, ajustes na mira e colisões de BRX-ROYALE-020. [Conferência da publicação](engenharia/tarefas/BRX-RELEASE-021.md) e [recibo](engenharia/releases/android-lab-22.json). O canal público oferece 21 → 22. Instalação e avaliação no aparelho AGUARDANDO_VALIDACAO.

## Mapa e conjuntos — BRX-ROYALE-020 (22/12/2026)

[Regras, parâmetros e limites](engenharia/tarefas/BRX-ROYALE-020.md) e [vídeo comentado](engenharia/evidencias/BRX-ROYALE-020/combate.mp4). Royale de 270 × 270 m, 324 pontos renováveis, conjuntos ofensivo e defensivo, mira corpo a corpo, colisões de habilidades e Guarda esférica. Toque em PEGAR e depois no item. MENU / SKILLS mostra os encaixes. [Matriz](TEST_RESULTS_LAB_001.md) 456/456 e 48/48 verificações visuais. Próxima validação física pendente. O APK 21 publicado é anterior a estas mudanças.

## APK 21 publicado — BRX-RELEASE-019 (22/12/2026)

**0.9.21-lab, código 21** disponível pelo botão ATUALIZAÇÃO e no [GitHub](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-21). Confirmados os três downloads públicos e o catálogo consultado pelo jogo. A partida abre com três bots e troca de classe em MENU / SKILLS. [Conferência e limites](engenharia/tarefas/BRX-RELEASE-019.md) e [recibo](engenharia/releases/android-lab-21.json). Atualização 20 → 21 no aparelho, toque, desempenho e equilíbrio **AGUARDANDO_VALIDACAO**.

## Royale local — BRX-ROYALE-018 (22/12/2026)

[Modo e parâmetros](engenharia/tarefas/BRX-ROYALE-018.md) implementados em `C:/dev/Battle-Royale-X`. No Editor usar F7 e Tab. O próximo build mobile abrirá a partida contínua de quatro classes, com três bots, kits rotativos por morte e RESET CD + VIDA. A seleção de lado inicia uma nova partida. [Play Mode](TEST_RESULTS_LAB_001.md) 442/442, incluindo quatro mapas e 144 posições iniciais. [Vista geral](engenharia/evidencias/BRX-ROYALE-018/br-mapa.png). APK desta etapa NÃO EXECUTADO. Aceite físico AGUARDANDO_VALIDACAO. O canal continua no 20.

## APK 20 publicado — BRX-RELEASE-017 (22/12/2026)

**0.9.20-lab, código 20** é a [atualização pública](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-20). O APK, o catálogo e o inventário foram baixados sem autenticação e conferidos. O endereço consultado pelo jogo já retorna a versão 20. [Registro e limites](engenharia/tarefas/BRX-RELEASE-017.md) e [recibo](engenharia/releases/android-lab-20.json). Instalação 19 → 20, toque e desempenho no celular **AGUARDANDO_VALIDACAO**.

## Projeto local e APK 20 — BRX-LOCAL-016 (22/12/2026)

Usar **`C:/dev/Battle-Royale-X`** para Git, Unity e novos builds. Entrada Battle-Royale-X no Hub com Android. A pasta anterior no OneDrive foi preservada como cópia. [Migração e verificações](engenharia/tarefas/BRX-LOCAL-016.md). Matriz local 405/405, estrutura visual 48/48. APK `Builds/Releases/20/BattleRoyaleX-20.apk` gerado da fonte limpa `3da4a6e`, mesmo pacote e certificado do 19. Log aprovado em `Logs/local016-matrix.log`.

## Arena e gestos — BRX-VISUAL-015 (21/12/2026)

[Registro, planta e projeção das estruturas](engenharia/tarefas/BRX-VISUAL-015.md). A cena existente monta quatro módulos ao iniciar. Em MENU / SKILLS, a grade MAPA / NOVA ENTRADA alterna a composição e reposiciona os dois jogadores. F6 no Editor. Novas apresentações para as quatro classes, campos do Mago e Arqueiro e seis elementos de terreno. Orbe Pesado ativa I17.

Licença liberada. Unity 6000.6.1f1 com renderização em cópia isolada, 48/48 verificações visuais de estrutura e [405/405 em Play Mode](TEST_RESULTS_LAB_001.md). Conferidas [20 capturas](engenharia/evidencias/BRX-VISUAL-015/unity/arena.png) das quatro classes e do cenário. Tempestade e Chuva ganharam contraste e comparação com o mesmo quadro sem os rastros. O indexador de busca do Editor registrou uma exceção na abertura, antes da matriz. Nenhum erro capturado pela matriz durante a execução. **AGUARDANDO_VALIDACAO** de toque, fluidez e desempenho no aparelho. Sem novo APK. A entrega 19 abaixo é anterior a estas mudanças.

## APK19 publicado — BRX-RELEASE-014 (31/10/2026)

**0.9.19-lab/código19 publicado e verificado:** [APK](https://github.com/SbitContainer/Battle-Royale-X/releases/download/android-lab-19/BattleRoyaleX-19.apk), [release](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-19). Inclui correção dos clones BUG011 aprovada no Editor (foco10/0, matriz350/0, visuais48/0). Mesmo pacote/certificado,57.399.205bytes, SHA2564f9eed80ee3bb39209601ebde27e7fb8b1d3da5f5460ea64e63dd8be4539e4e2. Fonte limpa/tag d26581d,1158inputs conferidos no Git; publisher validou downloads públicos do APK/catálogo/inventário. Tentativa18 falhou em temporário Gradle, preservada e nunca publicada;19 concluiu sem erros. Registros em [BRX-RELEASE-014](engenharia/tarefas/BRX-RELEASE-014.md) e [recibo](engenharia/releases/android-lab-19.json). Nenhuma instalação; Android clones/toque/GPU/FPS e atualização A→B **AGUARDANDO_VALIDACAO** pelo usuário. Abrir o jogo e aceitar atualização ou instalar pelo link sobre a versão existente, sem desinstalar. Unity encerrada normalmente para o build; OneDrive continua fechado. Históricos abaixo anteriores a esta entrega.

## Clones validados no Editor — BRX-BUG-011 (31/10/2026)

Unity6000.6.1f1 aberta em interface gráfica, licença resolvida nesta execução. Foco Ecos Arcanos: **10 PASS/0 FAIL**; matriz completa: **350 PASS/0 FAIL**; estrutura visual:48/0; engenharia Node:16/0; governança:60 referências aprovadas. Três clones visíveis confirmados por capturas com/sem projeções (5307 pixels diferentes no foco), além de básico/outra skill durante recast, arraste para escolher, expiração e troca de classe sem ação presa. Evidências e limites em [BRX-BUG-011](engenharia/tarefas/BRX-BUG-011.md). Unity deixada aberta, Play Mode encerrado. **VALIDADO_EDITOR / AGUARDANDO_VALIDACAO_ANDROID**: nenhum APK gerado/publicado/instalado; APK17 não contém a correção. Os bloqueios de ambiente abaixo são históricos e não o resultado atual do Editor. OneDrive permanece fechado.

Estado de sincronização31/10 apósMAINT013: usuário pediu pausar processo OneDrive; app temporariamente encerrado (zero OneDrive.exe após verificação), sem alterar conta/autostart/Desktop nem apagar arquivos. Desktop26itens visíveis preservado,15,86GiB livres. Pode retomar ao abrir OneDrive/iniciar Windows; não é pausa24h configurada. Fonte Unity continua aguardando testes do BUG011.

## Segunda limpeza local — BRX-MAINT-013 (31/10/2026)

Removido apenas cache Gradle8.14.3/transforms (2,07GiB lógicos), após comprovar que o único PEM bloqueado era certificado público Expo idêntico ao original preservado. Sem exceção genérica a chaves/PEM. Oito hashes protegidos e digest CNCtracked/index iguais, zero erros; espaço livre14,10->16,14GiB durante Execute. npm cache verify coletou mais63,2MiB desnecessários. Nenhuma fonte/dado/SDK/dependência instalada/OneDrive foi alvo de exclusão; caches regeneram e próximo build pode demorar mais. Sem novo APK/teste de gameplay. Plano, revisão, limitações e resultado em [BRX-MAINT-013](engenharia/tarefas/BRX-MAINT-013.md). Usuário confirmou que Desktop voltou após reinício do Explorer.

Ambiente Desktop31/10: OneDrive reaberto a pedido; apontamento Desktop restaurado para OneDrive/Desktop com autorização, sem mover arquivos. Após relato de ícones ainda ausentes, usuário autorizou reinício; reiniciado somente Explorer da sessão, processo novo respondendo e pasta correta com26itens visíveis/27totais. Usuário confirmou “voltou” antes da MAINT013; não reiniciar PC nem alterar conta. Não houve novo teste Unity/BUG011 nesta recuperação.

## Espaço local liberado — BRX-MAINT-012 (31/10/2026)

Após autorização explícita de limpar caches/antigos sem afetar projetos, removidas24folhas geradas: binários/builds históricos INDUSTRIOM54–60 e Gradle9.1transforms. Espaço livre2,88->11,66GiB, ganho observado8,78GiB; zero erros. Código CNCtracked/index e7arquivos protegidos (instaladores66/65/64, app instalado, BRX17, lockfile/config) idênticos antes/depois; fontes congeladas preservadas, nenhum banco/backup/OneDrive alvo. Cache8.14.3 preservado por guarda conservadora. Exclusão permanente: builds históricos exigem download/rebuild se necessários; transforms regeneram. Scripts, revisão independente e lista exata em [BRX-MAINT-012](engenharia/tarefas/BRX-MAINT-012.md). Não equivale a teste de produto nem restauração visual do Desktop. BUG011 continua pendente abaixo.

## Correção de clones preparada — BRX-BUG-011 (31/10/2026)

Atualização de ambiente: Hub aberto a pedido do usuário; tela Licenças mostra Personal cadastrada, sem login solicitado. Licença do Editor/batch ainda não retestada. Apenas122–129MB de RAM física livres de7530MB e alerta Hub mínimo512MB: não iniciar Editor/build pesado até liberar memória. Nenhum app encerrado/conta alterada. Pedir autorização específica antes de fechar apps do usuário.

Continuação31/10: usuário autorizou encerrar somente OneDrive. Saída normal não concluiu; finalizados dois processos OneDrive.exe verificados, sem apagar/mover arquivos ou alterar conta/configuração persistente. Após10s:995MB livres versus187MB antes, compressão caiu para137MB e zero processos OneDrive. Sincronização permanece interrompida até reabrir aplicativo. Outros apps preservados; testes/Editor ainda não reiniciados.

Relato humano: Ecos Arcanos recebe toque, não mostra clones e bloqueia outras skills. Fonte corrigida de forma delimitada para usar o shader Resources/BRXCombatFx já incluído no Android, em vez de Shader.Find em shader não referenciado pelo APK17. Afeta as projeções de Ecos/Blink; sem alterar dano/timing/dados. Testes preparados: botão real via EventSystem, diferença de pixels com/sem clones, recast por arraste, básico e outra skill durante escolha, expiração e troca de classe. **Não executados:** Unity encerrou198 por licença inválida antes de compilar/PlayMode. Usuário deve entrar no Unity Hub e verificar Licenças. Node16/0 e governança60 referências passaram, apenas estáticos. Estado PARCIALMENTE_VERIFICADO / AGUARDANDO_VALIDACAO, sem captura gerada, APK/publicação/instalação. Histórico/arquivos em [BRX-BUG-011](engenharia/tarefas/BRX-BUG-011.md).

Próximas partes ainda pendentes: reproduzir fluidez da animação dos básicos versus cadência (não mudar dano), confirmar visual das skills no aparelho e só depois criar pranchas Mago/Arqueiro. Revisão estática não encontrou ID de skill ligado ao básico. Não transferir efeitos entre slots por hipótese. Último APK público continua17 abaixo; não contém esta correção preparada.

## APK publicado — BRX-RELEASE-010 (04/10/2026 local)

**0.9.17-lab/código17 publicado e verificado:** [release](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-17), [APK](https://github.com/SbitContainer/Battle-Royale-X/releases/download/android-lab-17/BattleRoyaleX-17.apk). Inclui VISUAL-009 e dois materiais técnicos Resources que retêm Lit transparente com/sem normal map, aprovados após permissão do usuário. Sem alteração de gameplay, aparência aprovada ou configurações globais. APK16 foi preservado mas nunca publicado pelo risco detectado de stripping.

342 PASS / 0 FAIL na matriz,48/0 visuais,16/0 engenharia,10/0 publisher. Unity saída0/zero erros; pacote/certificado original e1156 inputs Git conferidos. ForwardLit80 variantes por API,32 adicionais versus16. Fonte/tag970ded62; downloads públicos APK/catálogo/inventário e API latest17 verificados. Recibo [android-lab-17.json](engenharia/releases/android-lab-17.json), histórico [BRX-RELEASE-010](engenharia/tarefas/BRX-RELEASE-010.md). **Não instalado; aparência/toque/FPS e ciclo Android A→B NÃO EXECUTADOS / AGUARDANDO_VALIDACAO.** Abrir jogo e aceitar atualização, ou instalar APK pelo navegador sobre a versão existente, sem desinstalar. Próximo teste físico: Execução translúcida por2s, fumaça local legível/ocultação adversária e restauração após efeito/troca de classe.

## Entrega atual — BRX-VISUAL-009 (04/10/2026)

Assassino recebeu efeitos violeta/prata/grafite inspirados nas seis referências: conjuração, rastros reais de avanço, três silhuetas sombrias procedurais, contatos de Execução/Caçada/Cinco Cortes, marcador de Retorno e adagas facetadas com trilhas violetas. Modelo atual preservado. Contra-Sombra usa fumaça orgânica mais densa de fora, mais leve para o proprietário, com borda suave no chão. Execução mostra o próprio personagem realmente translúcido (alpha .34) durante os mesmos dois segundos de furtividade; adversário continua sem enxergar modelo/adagas/efeitos vinculados. Texturas, materiais/propriedades e sombras são restaurados ao terminar o estado.

**Candidato final: 340 PASS / 0 FAIL na matriz de combate/UI, 48 PASS / 0 FAIL estruturais visuais, 16 PASS / 0 FAIL de engenharia.** Unity6000.6.1f1, log Logs/visual009-matrix3.log; 14 capturas finais inspecionadas em Docs/engenharia/evidencias/BRX-VISUAL-009. Duas rodadas anteriores339/1 pelo contraste local legado; hipótese inicial incompleta e causa real (componente vermelho .62 acima do limite .6) registradas/corrigidas, sem modificar o teste. Revisão independente aprovada. SHA256136/136 GeneratedData e5/5 AbilityController*.cs idênticos à entrada. Nenhuma alteração de dano/timing/alcance/cooldown ou regeneração de dados/cena.

Registro/arquivos em [BRX-VISUAL-009](engenharia/tarefas/BRX-VISUAL-009.md); fontes, metas e capturas entram no commit da tarefa conforme autorização vigente. **Nenhum novo APK/build/publicação/instalação nesta etapa.** Release15 abaixo continua sendo o APK distribuído, não contém esta nova etapa até nova geração/publicação autorizada. Android aparência/toque/FPS NÃO EXECUTADOS / AGUARDANDO_VALIDACAO. Próximo passo: pedir autorização para gerar/publicar novo APK, depois teste físico.

## Entrega atual — BRX-RELEASE-008 (03/10/2026 local)

Pedido explícito do usuário: publicar efeitos VISUAL-007 e registrar todo trabalho no Git. Fonte integrada e histórico local enviados a `origin/main`: commit `0d28b6b` (398 arquivos), seguido de `f60282a` com lockfile idêntico e quinze capturas reais em Docs/engenharia/evidencias/BRX-VISUAL-007. Regra de registro contínuo no Git salva em AGENTS.md; caches/temporários/anexos não entram na fonte. Nada foi rebalanceado nesta entrega.

**APK 0.9.15-lab/código15 publicado e verificado:** [release](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-15), [APK](https://github.com/SbitContainer/Battle-Royale-X/releases/download/android-lab-15/BattleRoyaleX-15.apk). Registro em [android-lab-15.json](engenharia/releases/android-lab-15.json), tarefa [BRX-RELEASE-008](engenharia/tarefas/BRX-RELEASE-008.md). Zero erros de build; mesmo pacote/assinatura; downloads públicos APK/catálogo/inventário validados por SHA256 e latest API15 confirmada. Tag remota aponta f60282a: todos os 1144 inputs recuperáveis no Git, sem diferenças canônicas/inventário. Matriz314/0 e48/0, Node16/0 e publisher10/0. Quinze capturas do Editor, não do celular.

Sem instalação ADB nesta entrega; instalar sobre versão existente (não desinstalar) pelo APK ou confirmar atualização no jogo. Android pode pedir consentimento/permissão de instalação. Toque, FPS, aparência física e ciclo real A→B **AGUARDANDO_VALIDACAO**. Release14 abaixo é histórica. Publicador desta entrega executado com Windows PowerShell5: PS7 rejeitou corretamente sem sobrescrever por diferença cosmética de indentação JSON; não alteramos a ferramenta fora do escopo.

## Etapa visual concluída — BRX-VISUAL-007 (03/10/2026)

Adaptação visual autorizada das três referências fornecidas: básico crescente/cross/espiral, Guarda curva azul/dourada, Usurpador com meia-cúpula hexagonal, Fortaleza com os três escudos chanfrados originais em azul translúcido, Bastião com coluna/fragmentos, Domínio com oito lâminas espectrais e Ruptura com dupla hélice. Carga, execução e contato continuam separados. Geometria/shader procedurais originais, sem importar JPEG como plano ou adicionar pacote. Dano, alcance, timing, energia, cooldown e interações preservados: SHA256 de 136 arquivos GeneratedData e cinco AbilityController*.cs idênticos à entrada desta tarefa.

Compilação inicial falhou CS0266 no novo helper (literal double); corrigido para float. Candidato final: **314 testes combate/UI e 48 verificações estruturais visuais, zero falhas**, `Logs/visual007-matrix2.log`; 15 capturas inspecionadas em `Logs/Warrior007`. Revisão estática independente aprovada. Novo shader em `Assets/Resources/WarriorEnergy.shader`, helper em Runtime/Abilities; lifecycle sem autoridade de dano e sem destruir hosts físicos. Registro/files em [BRX-VISUAL-007](engenharia/tarefas/BRX-VISUAL-007.md). Sem APK/publicação/instalação nova, commit ou push. Qualidade artística final, toque e FPS no Android **AGUARDANDO_VALIDACAO**; latest release permanece 14 histórica abaixo. Próximo passo requer autorização de gerar/publicar APK.

## Etapa anterior — BRX-VISUAL-006 (03/10/2026)

Revisão autorizada dos efeitos do Guerreiro: escudos retangulares chanfrados com faces translúcidas e bordas, gestos/carga de conjuração e impacto no alvo, explosão/campo/ondas distintos. Ultimates agora locais ao Guerreiro: Bastião 18 dano/raio 2,2; Domínio 3 × 5 pulsos/raio 2,5; Ruptura 6 × 3 ondas/raio máximo 3. Centro nasce na posição real ao ativar e fica no chão; não permite lançamento remoto. Cooldowns, energia, lentidão e proteção preservados. Outras classes sem alteração (30 assets comparados por SHA256). Registro completo e arquivos em [BRX-VISUAL-006](engenharia/tarefas/BRX-VISUAL-006.md).

Candidato final validado Editor: 294 combate/interface e 48 estrutural visual, zero falhas (`Logs/visual006-matrix4.log`). Primeira compilação falhou CS0136 no gesto e foi corrigida; giro Fortaleza e cancelamento visual revisados. Capturas reais revelaram sobreposição do apresentador legado; removida apenas nos eventos das habilidades dedicadas Warrior. Dez capturas finais em `Logs/Warrior006`, com escudos e fases das ultimates inspecionados. Após autorização explícita "pode publicar", APK **0.9.14-lab/código14** gerado e publicado: [release](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-14), [registro](engenharia/releases/android-lab-14.json). Pacote/assinatura compatíveis, APK/catálogo/inventário públicos conferidos por SHA256 e latest API confirmado. Sem instalação ADB, commit ou push da fonte. Instalar sobre a versão existente pelo link, sem desinstalar; consentimento Android pode ser necessário. Qualidade visual/toque/FPS/ciclo de atualização no Android AGUARDANDO_VALIDACAO. Release13 abaixo é histórica.

Atualizado em 03/10/2026. Pedido vigente: reformulação autorizada do Guerreiro/mira/básicos em [BRX-COMBAT-004](engenharia/tarefas/BRX-COMBAT-004.md), seguida de correção do analógico e nova publicação GitHub sem depuração em [BRX-INPUT-005](engenharia/tarefas/BRX-INPUT-005.md). Papéis executados em rodadas, não serviços permanentes. A release 12 abaixo é histórica; não aprova a fonte nova.

## Candidato novo em validação

Analógico sincroniza somente seu fingerId físico; linha de mira não captura toques. Guarda 2 s, Fortaleza 1,5 s/três escudos, Usurpador reenvia comportamento capturado manualmente em 2 s; Arremesso de Escudo não desloca o Guerreiro; perseguições curta/longa e três ultimates de área. Básicos sem cooldown de habilidade, limitados por cadência, repetidos ao segurar. Mira compartilhada para áreas/rotas e contato do Gancho. Imunidade própria da Fortaleza é limpa na troca; não altera estado genérico de esquiva.

Matriz final: 278/0 e 48/0 visual estrutural (Logs/input005-matrix4.log), compilação sem erros. Única falha da rodada anterior era fixture da Chuva de Flechas: troca de classe reativava bot, que saía da área e defendia. Isolamento corrigido, sem alterar habilidade. APK 0.9.13-lab/código13 publicado e downloads públicos verificados: [release](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-13), [registro](engenharia/releases/android-lab-13.json). Mesma assinatura/pacote da versão12, shader de mira incluído e compilado no Android. Nenhuma instalação ADB nesta entrega. Logs anteriores preservados. Validação real de dois dedos/qualidade visual/FPS e ciclo do atualizador permanecem AGUARDANDO_VALIDACAO_ANDROID. Abrir jogo com internet e confirmar download/instalador; alternativa pelo link do APK, sem desinstalar.

## Release Android em execução

Runtime consulta nova versão, baixa após confirmação e verifica bytes/hash/pacote/código/certificado. Ponte privada chama instalador Android com consentimento; primeiro APK deve ser instalado pelo link do navegador. Builder gera a cena existente em pasta por código, sem sobrescrever APK anterior. Publisher precisa `-Publish`, mantém credenciais somente em memória no computador e verifica downloads públicos. Assinatura debug preservada; catálogo não assinado separadamente; não é Addressables/Expo.

Evidência atual: 35 testes puros do contrato passaram; matriz reexecutada na fonte runtime atual: 237 combate/UI e 48 visual estrutural passaram, zero falhas. Java compilou; 10 testes do publisher e 16 Node passaram. Revisões independentes estáticas aprovadas, incluindo distinção cloud OneDrive versus junction/symlink no builder. APK 0.9.12-lab/código 12 compilado, pacote/certificado verificados, provider/permissões/classes Java conferidos no APK. [Release publicada](https://github.com/SbitContainer/Battle-Royale-X/releases/tag/android-lab-12); downloads públicos de APK/catálogo/inventário conferidos por hash. [Registro exato](engenharia/releases/android-lab-12.json). Continuação: instalação ADB autorizada no Moto G54 terminou com Success, código 11→12 e activity/processo ativos. Porém logcat mostrou shader null em MobileAbilityAimPreview.Awake e ClassNotFoundException de AssetPackManager. Não corrigidos: pedido atual só instalação; solicitar autorização. Toque/visual/layout salvo e ciclo pelo atualizador do jogo continuam NÃO EXECUTADOS. Editor verde não invalida esse erro Android.

## Gameplay e mapa de interações

Execução persegue/golpeia por 18 e oculta por 2 s. Travessia lança adaga por 4 e permite segundo toque em 3 s para teleportar/golpear por 12. Duplo Passo foi substituído pelo Círculo de Adagas: cinco lâminas, 3 s, 2 de dano por pulso de 0,5 s, raio 1,8 m, 50% por golpe elegível. Esquiva Sombria, fumaça, Caçada, Retorno e outras classes preservados.

Inventário de 19 mecanismos existentes em [INTERACTION_RULES.md](INTERACTION_RULES.md); I20 identifica a nova órbita. [ABILITY_INTERACTIONS.md](ABILITY_INTERACTIONS.md) mapeia as 40 habilidades por ID/flags/códigos I. R00 preserva compatibilidade antiga; R01/R02 são perfis reutilizáveis de elegibilidade. Nenhuma ultimate foi excluída automaticamente; lista R02 da órbita vazia aguardando decisão do usuário.

Registro e limites da tarefa de gameplay anterior: [BRX-COMBAT-002](engenharia/tarefas/BRX-COMBAT-002.md). Atualização de dados limitada às três variantes, sem rebuild de cena. Naquela tarefa: 237 casos de combate/UI passaram, zero falhas, 48 verificações estruturais visuais passaram; sem APK, instalação ou teste de toque. A tarefa atual reexecutou a matriz e prepara release separadamente. Relatório em [TEST_RESULTS_LAB_001.md](TEST_RESULTS_LAB_001.md). Estado do gameplay: VALIDADO_EDITOR / AGUARDANDO_VALIDACAO_ANDROID.

## Estado

Governança local adicionada, preservando a arquitetura Unity. Entrada: AGENTS.md → PROJETO.md → MAPA.md → política do setor. Relatório da adoção em [engenharia/ADOCAO.md](engenharia/ADOCAO.md). O mapa possui referências verificáveis em `engenharia/mapa.json`; ferramentas ficam fora de Assets, em `Tools/Engineering`.

Baseline: branch main, HEAD d2b0b067fe7613523c1d740351699f7a7fe63d9c; mudanças anteriores de Mago/Arqueiro, assets e dados preservadas. Não sincronizado com remoto nesta tarefa.

## Evidências e limites

A entrega anterior [EFFECTS_LAB_092.md](EFFECTS_LAB_092.md) registra 214 testes de combate/UI, 48 verificações da cena e instalação da versão 0.9.2-effects-lab em 26/09. São resultados históricos; não foram reexecutados como parte da adoção documental. Não representam aceite humano de todas as skills ou qualidade visual final.

As ferramentas novas validam referências e integridade de bytes; não aprovam gameplay nem substituem assinatura de APK. Componentes de rede/sync do kit foram classificados, não instalados no runtime.

## Próximo passo seguro

APK 12 já instalado por ADB a pedido do usuário. Pedir autorização para corrigir o erro real de shader do indicador de mira; investigar separadamente o aviso/erro AssetPackManager antes de classificá-lo ou mexer em dependências. Validar toque/visual e preservação do layout com usuário. Em uma futura versão maior autorizada, testar também o ciclo pelo atualizador do jogo. Não gerar versão vazia para afirmar validação física nem desinstalar para contornar certificado incompatível.

Pendências: validação humana do Mago/Arqueiro, medição real de FPS/memória e reprodutibilidade do lockfile. Builder novo grava hashes da fonte real, não backup recuperável. Não ampliar escopo para resolver pendências automaticamente. A adoção documental anterior não autorizava release; a autorização de build/canal da BRX-RELEASE-003 veio do pedido atual.
