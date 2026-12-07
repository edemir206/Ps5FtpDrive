# Ps5FtpDrive

**Um único `Ps5FtpDrive.exe`: digite o IP do PS5, escolha a pasta, clique em Montar — e ela aparece como uma unidade de rede (`P:`) no Windows.**

<p align="center">
  <img src="docs/screenshot.png" alt="Ps5FtpDrive montado em /data/homebrew" width="520" />
  <br/>
  <sub>painel de detalhes omitido na captura</sub>
</p>

Abre, edita e organiza arquivos direto no Notepad, VS Code ou Explorer — sem cliente FTP, sem arrastar para cá e para lá. Pode montar a raiz do console ou **apenas uma pasta** (ex.: `/data`, `/data/homebrew`).

## Download

Baixe o `Ps5FtpDrive.exe` mais recente em **[Releases](../../releases/latest)**. É um arquivo único (~33 MB) com tudo embutido — não precisa instalar nada, exceto o WinFsp na primeira execução, que o próprio app instala.

---

## Como usar

1. Dê duplo clique em **`Ps5FtpDrive.exe`**.
2. Confirme o **IP do PS5** (ex.: `192.168.1.100`) e a porta (`2121`).
3. Em **Pasta no PS5**, deixe `/` para a raiz ou informe a pasta desejada — ou clique em **Escolher...** para navegar pelas pastas do console.
4. Clique em **Montar**.

Pronto: a unidade escolhida (automática = primeira livre, a partir de `P:`) abre já na pasta selecionada.

| Para... | Faça |
|---|---|
| Montar só uma pasta (`/data`, `/data/homebrew`…) | preencha **Pasta no PS5** e clique em **Montar** (a pasta é verificada antes) |
| Navegar pelo PS5 | **Escolher...** → duplo clique entra na pasta, `..` volta, **Selecionar esta pasta** confirma |
| Voltar para a raiz | apague o campo ou digite `/` |
| Trocar o IP | clique em **Desmontar**, edite o campo, **Montar** (a última configuração fica salva) |
| Desconectar | **Desmontar** |
| Sair de verdade | feche a janela com a unidade desmontada, ou use **Sair** no ícone da bandeja |

Com a unidade montada, fechar a janela **não desmonta**: o app vai para a bandeja e continua servindo a unidade. Use o ícone na bandeja para abrir a pasta, desmontar ou sair. Abrir o EXE novamente apenas traz a janela de volta.

---

## Primeira execução

O EXE já vem com tudo dentro:

- **rclone** (embutido) — extraído para `%APPDATA%\Ps5FtpDrive\bin\rclone.exe` no primeiro uso;
- **WinFsp** (embutido) — o driver que cria a unidade. Na primeira vez o Windows pede **administrador** (UAC) para instalar. É uma vez por máquina.

Depois disso, nenhuma dependência, nenhum instalador, nenhum Python. Para usar em outra máquina, **copie só o EXE**.

---

## Aviso legal

- Este é um projeto **não oficial**, sem qualquer vínculo, patrocínio ou endosso da Sony Interactive Entertainment.
- "PlayStation" e "PS5" são **marcas** da Sony Interactive Entertainment Inc., usadas aqui apenas de forma descritiva (compatibilidade).
- O projeto **não contém** código da Sony, chaves, firmware, SDK, exploits ou qualquer forma de contorno de proteção. Ele apenas conversa por **FTP** com o `ftpsrv.elf` que **você** já executa no console.
- Não há qualquer funcionalidade de pirataria: nada aqui copia, descriptografa ou instala jogos.
- Código próprio sob licença **MIT** (`LICENSE`); as dependências embutidas (rclone e WinFsp) e suas licenças estão em `THIRD_PARTY_NOTICES.md`.

---

## Se o PS5 desligar, dormir ou cair a rede

A unidade **não é desmontada**: a letra `P:` continua lá. O que muda é que as operações passam a falhar rápido (8 s para conectar, 30 s por leitura) em vez de travar por minutos — antes o padrão do rclone era 1 minuto por tentativa.

O app verifica o console a cada 6 segundos com um **teste de FTP de verdade** (espera o banner `220` pelo tradutor interno), e não apenas um ping/TCP. Isso pega também o caso do PS5 **em repouso**, que às vezes aceita a conexão TCP mas não responde nada:

| Situação | O que aparece |
|---|---|
| Console desligado / em repouso | status laranja **"PS5 desconectado — aguardando voltar..."**, ícone da bandeja em `PS5 offline` |
| Console volta | **"Reconectando..."** → limpa o cache do rclone → volta a verde **"Montado em P: (/data/homebrew)"** |
| Componente de montagem caiu | **"Remontando..."** e a unidade volta sozinha |

Depois que o console volta, um `F5` no Explorer (ou reabrir a pasta) atualiza a listagem — o cache de diretórios do rclone tem 30 s.

**Única coisa que não se recupera sozinha:** se o PS5 pegar **outro IP** (DHCP) depois de reiniciar. Aí é **Desmontar** → corrigir o IP → **Montar**. Dica: fixe o IP do console no roteador.

Se você estiver salvando um arquivo no exato momento da queda, o rclone guarda a escrita no cache e tenta enviar de novo; se não conseguir, registra o erro em `%APPDATA%\Ps5FtpDrive\mount.log` e o arquivo permanece no cache local.

---

## Opções

- **Pasta no PS5** — `/` (raiz) ou qualquer subpasta: `data`, `data/homebrew`, `user`, `data/PS5LM`… O caminho é normalizado (aceita `\` ou `/`, com ou sem barra no início) e **verificado no console antes de montar** — se não existir, o app avisa em vez de criar uma unidade vazia. O nome do volume vira `PS5 <pasta>`.
- **Unidade** — "Automática (primeira livre)" ou uma letra específica.
- **Montar automaticamente quando o Windows iniciar** — cria uma entrada em `HKCU\...\Run` com `--autostart`. Ao ligar o PC, o app monta em segundo plano e fica só na bandeja.

Configurações e logs ficam em **`%APPDATA%\Ps5FtpDrive`**:

```
settings.ini    IP, porta, pasta remota, unidade, autostart
rclone.conf     gerado a cada montagem (aponta para o tradutor interno)
browse.conf     temporário, usado só pelo navegador de pastas
mount.log       log do rclone
proxy.log       correções feitas pelo tradutor FTP
bin\rclone.exe  extraído do EXE
```

---

## Por que existe um "tradutor FTP" dentro do app

O `ftpsrv.elf` do PS5 responde `226` para `MKD`, `RMD`, `RNFR` e `RNTO`, mas o protocolo FTP exige `257` / `250` / `350` / `250` (e `250` para `DELE`). Todo cliente trata isso como erro — no Windows vira:

> *"The request could not be performed because of an I/O device error."*

…mesmo a pasta tendo sido criada no console.

O app sobe um proxy **no próprio processo**, em `127.0.0.1:<porta livre>`, que fala com o PS5 e corrige apenas esses códigos (registrando cada correção no `proxy.log`):

```
P:\  ->  rclone  ->  proxy interno (127.0.0.1)  ->  ftpsrv.elf  192.168.1.100:2121
```

Nada é instalado ou modificado no PS5.

---

## Requisitos

- Windows 10/11 (x64)
- PS5 ligado, na mesma rede, com o payload **`ftpsrv.elf`** ativo na porta 2121
- Administrador **uma vez** (instalação do WinFsp)

---

## ⚠️ Cuidado

A unidade expõe a **raiz** do PS5. Não escreva, renomeie nem apague nada em:

`system`, `system_data`, `system_ex`, `preinst`, `preinst2`, `update`, `app_temp*`, `app_tmp`, `mnt`, `devlog`, `devbin`, `original_*`

Isso pode inutilizar o console. Trabalhe em `\data`, `\user` e nas pastas de homebrew/jogos.

---

## Solução de problemas

**"O PS5 não respondeu em 192.168.x.x:2121"**
Console desligado, IP errado ou `ftpsrv.elf` não está rodando. Teste no navegador: `ftp://192.168.1.100:2121/`.

**Erro de I/O ao criar pasta ou renomear**
Veja `%APPDATA%\Ps5FtpDrive\proxy.log`. Ele deve mostrar linhas como `MKD: 226 Directory created -> 257 Directory created`. Se o arquivo não existir, o proxy não subiu — feche o app (bandeja → Sair) e abra de novo.

**UAC cancelado na primeira execução**
O WinFsp não foi instalado. Rode de novo e aceite; ou instale manualmente em <https://winfsp.dev>.

**A unidade ficou "presa" depois de reiniciar o PS5**
Desmonte e monte de novo. Em último caso, reinicie o Windows (o WinFsp libera o ponto de montagem).

**Antivírus reclamando do EXE**
Ele é um executável .NET compilado localmente e contém dois binários legítimos embutidos (rclone e o instalador do WinFsp). Se preferir, compile você mesmo (veja abaixo) — o código-fonte está em `src\`.

**Quero começar do zero**
Bandeja → Sair, apague `%APPDATA%\Ps5FtpDrive` e abra o EXE de novo.

---

## Compilar a partir do código

Requer apenas o **.NET Framework 4.x** (o `csc.exe` que já existe no Windows).

```bat
build.bat
```

O script baixa uma vez o rclone e o instalador do WinFsp para `vendor\`, e gera `Ps5FtpDrive.exe` (~33 MB) com os dois embutidos, mais ícone e manifesto.

### Estrutura

```
Ps5FtpDrive\
├─ Ps5FtpDrive.exe          o aplicativo (tudo embutido)
├─ build.bat / build.ps1    compilação
├─ src\
│  ├─ Program.cs            entrada, instância única
│  ├─ MainForm.cs           interface (WinForms) e bandeja
│  ├─ FolderBrowser.cs      navegador de pastas do PS5
│  ├─ MountController.cs    orquestra proxy -> rclone -> unidade
│  ├─ FtpProxy.cs           tradutor de respostas do ftpsrv
│  ├─ Deps.cs               extrai rclone / instala WinFsp
│  ├─ Settings.cs           preferências e autostart
│  └─ JobObject.cs          rclone morre junto com o app
├─ assets\                  ícone e manifesto
├─ docs\                    screenshot
└─ vendor\                  rclone.zip + winfsp.msi (baixados no build)
```

### Detalhes que valem saber

- **Instância única**: abrir o EXE com ele já rodando apenas mostra a janela (Mutex + evento nomeado).
- **Subpasta**: o mount usa `ps5:<pasta>` (ex.: `ps5:data/homebrew`); antes disso um `rclone lsf` confirma que a pasta existe e responde.
- **Navegador de pastas**: abre um proxy próprio em outra porta livre e usa `rclone lsf --dirs-only` para listar; fecha o proxy ao sair do diálogo.
- **Job Object** com `KILL_ON_JOB_CLOSE`: se o app morrer de qualquer forma, o rclone é encerrado junto e a unidade não fica órfã.
- **Vigia**: timer de 6 s; cada verificação abre uma conexão no proxy interno e espera o banner FTP (2,5 s). Em queda, `--contimeout 8s --timeout 30s` fazem as operações falharem rápido; na volta, `rclone rc vfs/refresh` limpa o cache. Se o processo do rclone morreu, o mount é refeito (com trava de 12 s entre tentativas).
- **Unidade automática**: primeira letra livre de `P:` a `Z:` (depois `D:` a `O:`), checando `DriveInfo`.
- **Escrita segura**: `--vfs-cache-mode writes` (o rclone grava em `.partial` e renomeia), com `--vfs-write-back 2s`.
- **Desmontagem graciosa**: via `rclone rc mount/unmount` (flush do cache antes de sair).
- **`pass` ofuscado**: senha vazia precisa ir como `tV7oaJn3TlEblv82TS7qbA`, senão o rclone falha com *"input too short when revealing password"*.
