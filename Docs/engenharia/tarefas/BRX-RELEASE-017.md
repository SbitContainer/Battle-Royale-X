# BRX-RELEASE-017 — Publicação Android 20

Em 22/12/2026 o usuário autorizou publicar o [APK local 20](BRX-LOCAL-016.md) para atualização pelo jogo. Setor de entrega Android, com o catálogo GitHub e o instalador como consumidores. Um responsável pela publicação e conferência. Sem reconstruir o APK, substituir a versão 19, alterar o jogo ou instalar em dispositivo.

## Conferência

- Fonte limpa `3da4a6e0b49e686556f973b38b0a396159fd41da`. Tag remota `android-lab-20` criada pelo publicador na ponta da main `e590eb0e33c12f44114d3ea18767d32c9aaefb8e`. O diff entre ambas em Assets, Packages e ProjectSettings está vazio. O commit intermediário registrou a migração.
- Log aprovado `Logs/local016-matrix.log` com 405/405 em Play Mode e 48/48 de estrutura. O publicador conferiu novamente o manifesto, pacote, código, assinatura, log e inventário. Mesmo certificado do APK 19. Nenhum novo build ou revisão independente.
- Windows PowerShell executou `Tools/Release/Publish-GitHubApk.ps1 -ReleaseDirectory Builds/Releases/20 -TestsLog Logs/local016-matrix.log` e depois o mesmo comando com `-Publish`. Resultado **PUBLISHED_VERIFIED**. [Recibo](../releases/android-lab-20.json). O download público dos três arquivos corresponde aos hashes locais. APK de 57.428.661 bytes.
- A primeira consulta pública após a publicação ainda indicou 19. Na repetição, tanto `releases/latest` quanto a consulta por tag retornaram 20 pública e estável no canal de laboratório. O catálogo público tem código maior que 19 e corresponde ao pacote, URL, tamanho e SHA-256 do APK.

## Uso e recuperação

Abrir o jogo conectado à internet, tocar em **ATUALIZAÇÃO**, confirmar o download e aceitar a instalação no Android. Se necessário, usar o [APK público](https://github.com/SbitContainer/Battle-Royale-X/releases/download/android-lab-20/BattleRoyaleX-20.apk) sobre a instalação existente. Preservar dados e layout. Em caso de regressão, investigar e preferir uma versão corretiva de código superior. A entrega 19 foi preservada.

**NÃO EXECUTADO** — instalação física, atualização 19 → 20 no aparelho e uso de ADB. **AGUARDANDO_VALIDACAO** de toque, gráficos e desempenho.
