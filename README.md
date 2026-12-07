# Ps5FtpDrive

**A raiz do PS5 (via `ftpsrv.elf`) montada como uma unidade de rede no Windows.**
Abra, edite, renomeie e apague arquivos de qualquer programa — Notepad, VS Code, Explorer — sem precisar de cliente FTP.

```
P:\  →  [proxy local 127.0.0.1:2122]  →  ftpsrv.elf  192.168.100.113:2121
```

---

## O problema que isso resolve

O `ftpsrv.elf` do PS5 responde `226` para `MKD`, `RMD`, `RNFR` e `RNTO`, mas o protocolo FTP exige `257` / `250` / `350` / `250`. Todo cliente sério lê isso como falha — no Windows Explorer aparece:

> *"The request could not be performed because of an I/O device error."*

…mesmo a pasta/renomeação **tendo sido criada no PS5**. Além disso, o suporte nativo do Explorer a FTP é limitado (sem edição real, sem letra de unidade, lento).

A solução tem três peças:

| Peça | Papel |
|---|---|
| `bin/ps5-ftp-proxy.exe` | Escuta em `127.0.0.1:2122`, repassa tudo para o PS5 e **reescreve só esses códigos de resposta** (e as respostas PASV/EPSV). O PS5 não é modificado. |
| `bin/rclone.exe` + WinFsp | Transformam o FTP em uma unidade de rede de verdade (`P:`). |
| `config.ini` | IP, porta, letra da unidade — tudo em um só lugar. |

---

## Requisitos

- Windows 10/11 (x64)
- PS5 ligado, na mesma rede, com o payload **`ftpsrv.elf`** rodando (porta 2121)
- Administrador **uma vez** (só para instalar o WinFsp)

Não precisa de Python, .NET SDK, Visual Studio nem winget. O tradutor é compilado com o `csc.exe` que já existe em qualquer Windows.

---

## Instalação (máquina nova)

1. Copie esta pasta para o computador (ex.: `Desktop\projetos\Ps5FtpDrive`).
2. Abra `config.ini` e ajuste o **IP do PS5** (e a letra da unidade, se quiser).
3. Dê duplo clique em **`instalar.cmd`** e aceite a elevação.

O instalador:

- instala o **WinFsp** (via winget ou direto do GitHub);
- baixa o **rclone** para `bin\`;
- compila o **tradutor FTP** (`build.ps1`);
- gera o `rclone.conf` local (nada é gravado na configuração global do rclone);
- cria os atalhos na Área de Trabalho e um atalho de boot;
- testa a conexão com o PS5 e mostra a raiz lida.

---

## Uso diário

| Atalho | O que faz |
|---|---|
| **PS5 (P)** | Monta a raiz do PS5 em `P:` e abre o Explorer |
| **Desmontar PS5** | Desmonta a unidade e encerra o tradutor |
| **PS5 auto** (pasta Iniciar) | Monta sozinho quando o Windows liga |

Também dá para rodar direto:

```bat
montar-ps5.cmd        :: monta e mostra erros na tela
desmontar-ps5.cmd     :: desmonta
build.bat             :: recompila o tradutor depois de alterar src\
```

### Exemplos

```powershell
notepad P:\data\PS5LM\settings.json     # abre e salva de volta
code P:\data\PS5LM                      # pasta inteira no VS Code
copy .\build.pkg P:\data\pkg\           # arrastar/soltar também funciona
```

---

## Configuração (`config.ini`)

```ini
ps5_ip=192.168.100.113   ; IP do PS5
ps5_port=2121            ; porta do ftpsrv.elf
drive=P:                 ; letra da unidade
proxy_port=2122          ; porta local do tradutor
```

Se o PS5 usar usuário/senha (não é o caso do `ftpsrv` padrão, que aceita anônimo), gere a senha ofuscada e cole no `rclone.conf`:

```bat
bin\rclone.exe obscure "SUA_SENHA"
```

```ini
[ps5]
type = ftp
host = 127.0.0.1
port = 2122
user = SEU_USUARIO
pass = COLE_AQUI_O_RESULTADO_DO_OBSCURE
```

> A chave `pass` precisa existir e conter um valor ofuscado, mesmo para senha vazia — senão o rclone falha com *"input too short when revealing password"*. O instalador já grava o valor correto para acesso anônimo.

---

## Estrutura

```
Ps5FtpDrive\
├─ instalar.cmd / instalar.ps1   instalação
├─ montar-ps5.cmd / .vbs         monta a unidade
├─ desmontar-ps5.cmd             desmonta
├─ auto-ps5.vbs                  versão para o boot
├─ build.bat / build.ps1         compila o tradutor
├─ config.ini                    configuração
├─ rclone.conf                   gerado na instalação
├─ src\Ps5FtpProxy.cs            código do tradutor
├─ bin\                          rclone.exe + ps5-ftp-proxy.exe
└─ logs\                         ps5-mount.log, ps5-proxy.log
```

---

## Solução de problemas

**A unidade não monta / mensagem "PS5 não respondeu"**
Ligue o PS5 e confira se o `ftpsrv.elf` está rodando. Teste no navegador: `ftp://192.168.100.113:2121/`. Confirme o IP em `config.ini`.

**Erro "I/O device error" ao criar pasta ou renomear**
O tradutor não está rodando ou está com porta errada. Rode `desmontar-ps5.cmd` e monte de novo; veja `logs\ps5-proxy.log` — cada correção aparece como `MKD: 226 ... -> 257 ...`.

**A unidade ficou "morta" depois de reiniciar o PS5**
`Desmontar PS5` e depois `PS5 (P)`. Se insistir, reinicie o Windows (o WinFsp libera o ponto de montagem).

**P: já está em uso**
Mude `drive=` em `config.ini` para `Q:`, `R:` etc. e rode `instalar.cmd` de novo (recria os atalhos com o nome novo).

**Arquivos grandes / cópia lenta**
O PS5 tem Wi-Fi/CPU modestos: ~2–6 MB/s é normal. O cache de escrita do rclone fica em `%LOCALAPPDATA%\rclone\vfs`; use `--vfs-cache-max-size` no `montar-ps5.cmd` se quiser limitar.

**Rebobinar do zero**
`desmontar-ps5.cmd`, apague `logs\` e `rclone.conf`, rode `instalar.cmd`.

---

## ⚠️ Cuidado

A unidade expõe a **raiz** do PS5. Não escreva, renomeie nem apague nada em:

`system`, `system_data`, `system_ex`, `preinst`, `preinst2`, `update`, `app_temp*`, `app_tmp`, `mnt`, `devlog`, `devbin`, `original_*`

Isso pode inutilizar o console. Trabalhe em `\data`, `\user`, e nas pastas de homebrew/jogos (`\data\pkg`, `\data\PS5LM`...).

---

## Detalhes técnicos

O tradutor (`src/Ps5FtpProxy.cs`, ~12 KB, `winexe`) faz quatro coisas:

1. **Relay do canal de controle** — one thread por direção, linha por linha.
2. **Correção de códigos** — guarda o último verbo enviado pelo cliente e converte `226` em `257` (MKD), `250` (RMD/DELE/RNTO) ou `350` (RNFR). Só nesses verbos; `226` de transferência (`STOR`/`RETR`/`LIST`) passa intacto.
3. **PASV/EPSV** — abre um listener local em `127.0.0.1:0`, reescreve o `227`/`229` com a porta local e, quando o cliente conecta, abre a conexão real com o PS5 e faz o pump nos dois sentidos (`shutdown(Send)` no fim para sinalizar EOF).
4. **Instância única** — se a porta já estiver ocupada, sai silenciosamente (o script pode chamar sem medo).

Flags do mount usadas (`montar-ps5.cmd`):

| Flag | Por quê |
|---|---|
| `--network-mode` | aparece como unidade de rede, sem exigir permissões de volume |
| `--vfs-cache-mode writes` | escrita em cache + upload atômico (`.partial` + rename) |
| `--links` | symlinks do PS5 viram arquivos em vez de erro |
| `--dir-cache-time 30s` | listagens rápidas no Explorer |
| `--transfers/--checkers 2` | o `ftpsrv` não gosta de muitas conexões simultâneas |

---

## Desinstalar

1. `desmontar-ps5.cmd`
2. Apague os atalhos `PS5 (P)`, `Desmontar PS5` (Área de Trabalho) e `PS5 auto` (pasta Iniciar).
3. Apague esta pasta.
4. Opcional: Configurações → Aplicativos → desinstalar **WinFsp** e **rclone**.
