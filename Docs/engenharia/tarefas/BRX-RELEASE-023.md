# BRX-RELEASE-023 — APK 23 publicado em 22/12/2026

Publicação Android do [combate e equipamento](BRX-COMBAT-022.md) autorizada pelo usuário no canal GitHub do Battle Royale X. O atualizador e o instalador Android consomem esta entrega. Preservados os dados, a cena existente e o APK 22.

- A tag android-lab-23 aponta para 370aea5c00c273fc0f10d168d695cc9b5e183694, fonte limpa em main. Todos os 1.188 caminhos de Assets, Packages e ProjectSettings conferem com o Git e seus hashes locais conferem com source-inputs.json após o build.
- Reutilizada a [matriz do candidato](../../TEST_RESULTS_LAB_001.md) em Logs/element020-combat22-3.log com 477 aprovações em Play Mode e 48 verificações visuais sem falhas. Os 10 testes offline do publicador passaram.
- Unity 6000.6.1f1 com alvo Android e PrototypeApkReleaseBuild.BuildVersionedApk. Logs/release023-apk23.log, saída 0 e zero erros de build. Builds/Releases/23/BattleRoyaleX-23.apk tem 57.455.049 bytes. aapt e apksigner confirmaram com.sbitcontainer.battleroyalex.prototype, código 23, nome 0.9.23-lab e o mesmo certificado de teste do APK 22.
- Tools/Release/Publish-GitHubApk.ps1 com o diretório 23 e o log aprovado retornou VERIFIED_NOT_PUBLISHED e depois PUBLISHED_VERIFIED com -Publish. [Recibo com SHA-256](../releases/android-lab-23.json). Os downloads públicos do APK, do catálogo e do inventário foram conferidos por hash. Consulta anônima de releases/latest confirmou a versão 23 e os campos do catálogo para uma atualização a partir da 22.
- Reabra o jogo conectado à internet. Após a consulta, toque em ATUALIZAÇÃO, confirme o download e siga o instalador Android. [Download direto](https://github.com/SbitContainer/Battle-Royale-X/releases/download/android-lab-23/BattleRoyaleX-23.apk).
- Instalação, teste no aparelho, recuperação e revisão independente NÃO EXECUTADOS. Toque, desempenho, preferências e equilíbrio AGUARDANDO_VALIDACAO. Em regressão, preservar dados e publicar correção com código superior.
