# BRX-LOCAL-016 — Projeto local e APK de teste

## Migração de 22/12/2026

Pedido de retirar o desenvolvimento do OneDrive e seguir para a geração do APK. Setor A — projeto Unity local e build. Consumidores B/C — Unity Hub, Git, scripts de versão e futuro instalador Android. Um responsável pela migração e conferência. Sem mudança de combate, assets, versões de dependência, assinatura ou canal de distribuição.

- Árvore de origem em main limpa, sem stash, no mesmo commit do GitHub. Algumas capturas antigas estavam disponíveis apenas na nuvem e devolveram erro de provedor 404. Para não depender desses arquivos nem de um cache sincronizado, o clone veio de origin em `C:/dev/Battle-Royale-X`, sem referência à pasta anterior. Confirmados 1.332 arquivos rastreados, nenhum com atributo offline ou ponto de nova análise, e `git fsck --full --no-dangling` concluído.
- Transferido o cache Library da cópia de teste local de 21/12. Copiados e conferidos por SHA-256 os registros locais das reservas 12 a 19 e o APK 19. APKs antigos, projetos aninhados, anexos e demais arquivos ignorados permanecem na origem. A entrada anterior de Battle Royale X foi substituída na lista do Hub pela local, Android, Unity 6000.6.1f1. A pasta sincronizada permanece como cópia de segurança. O projeto aninhado My project não faz parte do jogo.
- Recuperação — o projeto pode ser aberto pela raiz local no Hub ou recuperado com novo clone do commit indicado. Preservar a pasta Builds/Releases para não reutilizar códigos de build, inclusive os de tentativas malsucedidas. Continuar usando a entrega 19 nos aparelhos até nova distribuição autorizada.

## Validação da pasta local

- Unity 6000.6.1f1 com alvo Android, `PrototypeLiveTestLauncher.RunBatch` com renderização, saída 0. 48/48 verificações de estrutura e [405/405 em Play Mode](../../TEST_RESULTS_LAB_001.md). Comparações no Editor detectaram 5.251 pixels diferentes nos clones, 70.538 iluminados na Tempestade e 7.511 na Chuva. O erro de indexação de busca da Unity reapareceu antes da matriz. O relatório de execução registrou zero erros durante os testes.
- `node Tools/Engineering/arena-layout.cjs` verificou 36 pares de entrada, `node --test Tools/Engineering/engineering.test.cjs` passou 16/16, `node Tools/Engineering/validate.cjs` passou e `Tools/Release/Publish-GitHubApk.tests.ps1` passou 10/10 sem publicar.
- `PrototypeApkReleaseBuild.BuildVersionedApk` com o log da matriz acima, cena existente, fonte limpa `3da4a6e0b49e686556f973b38b0a396159fd41da`. Inventário do build com 1.172 entradas únicas, sem ausentes ou extras. Todos os hashes correspondem aos blobs do commit, considerando o checkout CRLF em 1.119 arquivos de texto. Os outros 53 coincidem byte a byte.

## APK local 20

Build concluído com zero erros e saída 0. Aplicativo Battle Royale X, pacote `com.sbitcontainer.battleroyalex.prototype`, versão `0.9.20-lab`, código 20, minSDK 26 e targetSDK 36. Artefato local `Builds/Releases/20/BattleRoyaleX-20.apk` de 57.428.661 bytes. Os dois APKs (19 e 20) foram inspecionados com aapt e apksigner 36.0.0, com assinatura v2 válida, um signatário e o mesmo certificado. Publicador em modo de conferência local retornou `VERIFIED_NOT_PUBLISHED`. Sem alteração persistente dos arquivos de entrada ou do projeto Android.

| SHA-256 | Valor |
|---|---|
| APK | `40cf192d658afaab402099959b217c38b2d438830fefa85b54b66aaa6e4249eb` |
| Certificado | `9cb3ed07529afefbd8f304a78fe349484ccf445357d7f777ca530a493598dc17` |
| Inventário | `bfa223982ca4abcb17ec299763fc7f0bcdb9c48f624f0e1a22ae8e2c6bf46830` |
| Matriz local | `c0018c5cc2e4f7ae4c73c3f37dd14d77358c5260c3e0e1cc8ace0b8f9662d696` |
| Log de build | `43e680849043e489173831bc448ff5948e99921758198d71a9a5e9024afb067c` |

Logs locais em `Logs/local016-matrix.log` e `Logs/local016-build.log`. Registro de trabalho em PROJETO, HANDOFF, matriz datada e esta tarefa. Sem revisão independente. **NÃO EXECUTADO** — publicação, instalação e atualização 19 → 20. **AGUARDANDO_VALIDACAO** — toque, aparência e desempenho no aparelho.
