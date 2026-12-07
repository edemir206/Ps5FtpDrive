# Avisos de terceiros

Este projeto (código em `src/`) é distribuído sob a licença MIT — veja `LICENSE`.

O `Ps5FtpDrive.exe` gerado pelo `build.ps1` **embute** dois programas de terceiros,
sem modificação, apenas para que o aplicativo funcione sem instalação separada:

## rclone

- Site: <https://rclone.org>
- Código-fonte: <https://github.com/rclone/rclone>
- Licença: **MIT**
- Uso aqui: é o motor que expõe o FTP como unidade de rede.
- O binário embutido é o pacote oficial `rclone-current-windows-amd64.zip`,
  extraído para `%APPDATA%\Ps5FtpDrive\bin\rclone.exe` na primeira execução.

Copyright (c) 2012 The rclone Authors — texto da licença MIT disponível em
<https://github.com/rclone/rclone/blob/master/COPYING>.

## WinFsp

- Site: <https://winfsp.dev>
- Código-fonte: <https://github.com/winfsp/winfsp>
- Licença: **GPLv3 com exceção FLOSS** (a exceção permite uso e redistribuição
  por projetos de software livre sem contaminar o licenciamento do projeto).
- Uso aqui: é o driver que cria o ponto de montagem (a unidade `P:`).
- O que é embutido é o **instalador oficial `.msi`, sem qualquer alteração**,
  que o aplicativo executa na primeira vez (com elevação/UAC). Ele é extraído
  para a pasta temporária apenas durante a instalação.

Copyright (c) 2012-2024 Bill Zissimopoulos — texto da licença em
<https://github.com/winfsp/winfsp/blob/master/License.txt>.

Se você redistribuir o `Ps5FtpDrive.exe`, mantenha este arquivo junto e não
apresente o rclone ou o WinFsp como parte original deste projeto.

---

Este projeto **não contém** código, chaves, firmware, bibliotecas ou assets da
Sony Interactive Entertainment. "PlayStation" e "PS5" são marcas registradas da
Sony Interactive Entertainment Inc. e são usadas aqui apenas de forma descritiva,
para indicar compatibilidade. Este é um projeto não oficial.
