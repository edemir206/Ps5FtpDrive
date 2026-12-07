// Strings.cs - textos da interface em ingles, portugues (BR) e espanhol.
//
// O idioma e detectado pela cultura do Windows (CultureInfo.CurrentUICulture)
// e pode ser forçado com --lang en|pt|es ou pelo seletor na janela.

using System;
using System.Globalization;

namespace Ps5FtpDrive
{
    internal abstract class Strings
    {
        /// <summary>Instancia ativa.</summary>
        public static Strings S = new En();

        /// <summary>Codigo ativo: "en", "pt" ou "es".</summary>
        public static string Code = "en";

        public static Strings For(string code)
        {
            switch ((code ?? "").Trim().ToLowerInvariant())
            {
                case "pt":
                case "pt-br":
                case "pt_br":
                case "portugues":
                case "português":
                    return new PtBr();
                case "es":
                case "es-es":
                case "espanol":
                case "español":
                    return new Es();
                default:
                    return new En();
            }
        }

        /// <summary>Idioma do sistema: pt -> pt, es -> es, resto -> en.</summary>
        public static string Detect()
        {
            try
            {
                string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                if (two == "pt") return "pt";
                if (two == "es") return "es";
            }
            catch
            {
            }
            return "en";
        }

        public static void Set(string code)
        {
            Code = code;
            S = For(code);
        }

        // --- janela ---
        public abstract string IpLabel { get; }
        public abstract string PortLabel { get; }
        public abstract string PathLabel { get; }
        public abstract string PathTip { get; }
        public abstract string Browse { get; }
        public abstract string DriveLabel { get; }
        public abstract string LangLabel { get; }
        public abstract string Auto { get; }
        public abstract string AutoLang { get; }
        public abstract string Mount { get; }
        public abstract string Unmount { get; }
        public abstract string OpenFolder { get; }
        public abstract string Details { get; }
        public abstract string AutoStartCheck { get; }
        public abstract string SafeCheck { get; }
        public abstract string SafeTip { get; }

        // --- status ---
        public abstract string Disconnected { get; }
        public abstract string Mounting { get; }
        public abstract string Unmounting { get; }
        public abstract string MountedAt { get; }        // {0} = unidade, {1} = pasta
        public abstract string MountFailed { get; }
        public abstract string WaitingPs5 { get; }
        public abstract string Reconnecting { get; }
        public abstract string Remounting { get; }

        // --- mensagens ---
        public abstract string InvalidIp { get; }
        public abstract string InvalidIpBrowse { get; }
        public abstract string BrowseOpenError { get; }

        // --- bandeja ---
        public abstract string TrayOpen { get; }
        public abstract string TrayShow { get; }
        public abstract string TrayUnmount { get; }
        public abstract string TrayExit { get; }
        public abstract string TrayConnected { get; }    // {0} = pasta, {1} = unidade
        public abstract string TrayOffline { get; }
        public abstract string TrayIdle { get; }

        // --- balões ---
        public abstract string BalMountedTitle { get; }
        public abstract string BalMountedText { get; }   // {0} = unidade
        public abstract string BalStillTitle { get; }
        public abstract string BalStillText { get; }
        public abstract string BalBackTitle { get; }
        public abstract string BalBackText { get; }      // {0} = unidade

        // --- log ---
        public abstract string LogStarted { get; }
        public abstract string LogMounting { get; }      // {0} ip, {1} porta, {2} pasta
        public abstract string LogError { get; }
        public abstract string LogPs5Lost { get; }
        public abstract string LogPs5Back { get; }
        public abstract string LogReconnected { get; }
        public abstract string LogRemounting { get; }
        public abstract string LogAutoOn { get; }
        public abstract string LogAutoOff { get; }
        public abstract string LogOpenFail { get; }
        public abstract string LogTesting { get; }       // {0} host:porta
        public abstract string LogPs5Ok { get; }
        public abstract string LogProxy { get; }         // {0} porta
        public abstract string LogCheckingPath { get; }  // {0} pasta
        public abstract string LogRcloneStart { get; }   // {0} unidade
        public abstract string LogMounted { get; }       // {0} unidade
        public abstract string LogUnmountingDrive { get; } // {0} unidade

        // --- navegador de pastas ---
        public abstract string BrowseTitle { get; }
        public abstract string BrowseSelect { get; }
        public abstract string BrowseCancel { get; }
        public abstract string BrowseReadError { get; }  // {0} pasta

        // --- erros do controlador ---
        public abstract string ErrNoResponse { get; }    // {0} host, {1} porta
        public abstract string ErrCheckConsole { get; }
        public abstract string ErrNoDrive { get; }
        public abstract string ErrPathMissing { get; }   // {0} pasta
        public abstract string ErrRcloneExited { get; }
        public abstract string ErrTimeoutDrive { get; }  // {0} unidade
        public abstract string ErrTimeoutList { get; }
        public abstract string ErrBadPath { get; }
        public abstract string ErrProtected { get; }   // {0} = pasta

        // --- dependencias ---
        public abstract string DepExtractRclone { get; }
        public abstract string DepDownloadRclone { get; }
        public abstract string DepRcloneOk { get; }
        public abstract string DepExtractWinFsp { get; }
        public abstract string DepDownloadWinFsp { get; }
        public abstract string DepInstallWinFsp { get; }
        public abstract string DepWinFspOk { get; }
        public abstract string DepErrRcloneMissing { get; }
        public abstract string DepErrWinFspUrl { get; }
        public abstract string DepErrWinFspInstall { get; }
        public abstract string DepErrWinFspUnavailable { get; }

        // =====================================================================
        private sealed class En : Strings
        {
            public override string IpLabel { get { return "PS5 IP:"; } }
            public override string PortLabel { get { return "Port:"; } }
            public override string PathLabel { get { return "Folder on PS5:"; } }
            public override string PathTip { get { return "Empty or / = PS5 root. E.g.: data/homebrew"; } }
            public override string Browse { get { return "Browse..."; } }
            public override string DriveLabel { get { return "Drive:"; } }
            public override string LangLabel { get { return "Language:"; } }
            public override string Auto { get { return "Automatic (first free)"; } }
            public override string AutoLang { get { return "Automatic (system)"; } }
            public override string Mount { get { return "Mount"; } }
            public override string Unmount { get { return "Unmount"; } }
            public override string OpenFolder { get { return "Open folder"; } }
            public override string Details { get { return "Details"; } }
            public override string AutoStartCheck { get { return "Mount automatically when Windows starts"; } }
            public override string SafeCheck { get { return "Hide system folders (recommended)"; } }
            public override string SafeTip { get { return "Hides /system, /system_data, /preinst, /update and similar, so an accidental delete cannot brick the console."; } }

            public override string Disconnected { get { return "Disconnected"; } }
            public override string Mounting { get { return "Mounting..."; } }
            public override string Unmounting { get { return "Unmounting..."; } }
            public override string MountedAt { get { return "Mounted at {0}   ({1})"; } }
            public override string MountFailed { get { return "Mount failed"; } }
            public override string WaitingPs5 { get { return "PS5 disconnected — waiting for it to come back..."; } }
            public override string Reconnecting { get { return "Reconnecting..."; } }
            public override string Remounting { get { return "Remounting..."; } }

            public override string InvalidIp { get { return "Enter a valid PS5 IP address (e.g. 192.168.1.100)."; } }
            public override string InvalidIpBrowse { get { return "Enter a valid PS5 IP address before browsing folders."; } }
            public override string BrowseOpenError { get { return "Could not open the folder browser:"; } }

            public override string TrayOpen { get { return "Open drive"; } }
            public override string TrayShow { get { return "Show window"; } }
            public override string TrayUnmount { get { return "Unmount"; } }
            public override string TrayExit { get { return "Exit"; } }
            public override string TrayConnected { get { return "PS5 {0} at {1}"; } }
            public override string TrayOffline { get { return "PS5 offline - waiting"; } }
            public override string TrayIdle { get { return "Ps5FtpDrive - disconnected"; } }

            public override string BalMountedTitle { get { return "PS5 mounted"; } }
            public override string BalMountedText { get { return "Drive {0} is ready."; } }
            public override string BalStillTitle { get { return "Still running"; } }
            public override string BalStillText { get { return "The drive is still mounted. Use the tray icon to disconnect."; } }
            public override string BalBackTitle { get { return "PS5 is back"; } }
            public override string BalBackText { get { return "Drive {0} is available again."; } }

            public override string LogStarted { get { return "Started in background."; } }
            public override string LogMounting { get { return "--- Mounting {0}:{1}  folder: {2}"; } }
            public override string LogError { get { return "ERROR: "; } }
            public override string LogPs5Lost { get { return "The PS5 stopped responding. The drive stays mounted and will come back on its own when the console returns."; } }
            public override string LogPs5Back { get { return "PS5 responded again. Refreshing the drive..."; } }
            public override string LogReconnected { get { return "Connection restored."; } }
            public override string LogRemounting { get { return "Remounting the drive..."; } }
            public override string LogAutoOn { get { return "Will mount automatically when Windows starts."; } }
            public override string LogAutoOff { get { return "Automatic mounting disabled."; } }
            public override string LogOpenFail { get { return "Could not open the folder: "; } }
            public override string LogTesting { get { return "Testing {0} ..."; } }
            public override string LogPs5Ok { get { return "PS5 responded."; } }
            public override string LogProxy { get { return "Local FTP translator on port {0}."; } }
            public override string LogCheckingPath { get { return "Checking folder {0} ..."; } }
            public override string LogRcloneStart { get { return "Starting rclone for {0} ..."; } }
            public override string LogMounted { get { return "Mounted at {0}."; } }
            public override string LogUnmountingDrive { get { return "Unmounting {0} ..."; } }

            public override string BrowseTitle { get { return "Choose a folder on the PS5"; } }
            public override string BrowseSelect { get { return "Select this folder"; } }
            public override string BrowseCancel { get { return "Cancel"; } }
            public override string BrowseReadError { get { return "Could not read \"/{0}\":"; } }

            public override string ErrNoResponse { get { return "The PS5 did not respond at {0}:{1}."; } }
            public override string ErrCheckConsole { get { return "Check that the console is on, on the same network, and that ftpsrv.elf is running."; } }
            public override string ErrNoDrive { get { return "No free drive letter found."; } }
            public override string ErrPathMissing { get { return "Folder {0} was not found on the PS5."; } }
            public override string ErrRcloneExited { get { return "rclone exited while mounting."; } }
            public override string ErrTimeoutDrive { get { return "Timed out waiting for drive {0}."; } }
            public override string ErrTimeoutList { get { return "Timed out reading the folder on the PS5."; } }
            public override string ErrBadPath { get { return "The path cannot contain '..'."; } }
            public override string ErrProtected { get { return "The folder /{0} is protected (it can brick the console). Uncheck \"Hide system folders\" only if you really need to access it."; } }

            public override string DepExtractRclone { get { return "extracting rclone (built in)..."; } }
            public override string DepDownloadRclone { get { return "rclone is not built in; downloading..."; } }
            public override string DepRcloneOk { get { return "rclone ready."; } }
            public override string DepExtractWinFsp { get { return "extracting WinFsp (built in)..."; } }
            public override string DepDownloadWinFsp { get { return "WinFsp is not built in; downloading..."; } }
            public override string DepInstallWinFsp { get { return "installing WinFsp (an administrator prompt will appear)..."; } }
            public override string DepWinFspOk { get { return "WinFsp installed."; } }
            public override string DepErrRcloneMissing { get { return "rclone.exe was not found in the package."; } }
            public override string DepErrWinFspUrl { get { return "Could not find the WinFsp installer."; } }
            public override string DepErrWinFspInstall { get { return "WinFsp installation was cancelled or failed: "; } }
            public override string DepErrWinFspUnavailable { get { return "WinFsp is not available after installation."; } }
        }

        // =====================================================================
        private sealed class PtBr : Strings
        {
            public override string IpLabel { get { return "IP do PS5:"; } }
            public override string PortLabel { get { return "Porta:"; } }
            public override string PathLabel { get { return "Pasta no PS5:"; } }
            public override string PathTip { get { return "Vazio ou / = raiz do PS5. Ex.: data/homebrew"; } }
            public override string Browse { get { return "Escolher..."; } }
            public override string DriveLabel { get { return "Unidade:"; } }
            public override string LangLabel { get { return "Idioma:"; } }
            public override string Auto { get { return "Automática (primeira livre)"; } }
            public override string AutoLang { get { return "Automático (sistema)"; } }
            public override string Mount { get { return "Montar"; } }
            public override string Unmount { get { return "Desmontar"; } }
            public override string OpenFolder { get { return "Abrir pasta"; } }
            public override string Details { get { return "Detalhes"; } }
            public override string AutoStartCheck { get { return "Montar automaticamente quando o Windows iniciar"; } }
            public override string SafeCheck { get { return "Ocultar pastas do sistema (recomendado)"; } }
            public override string SafeTip { get { return "Esconde /system, /system_data, /preinst, /update e similares, para que uma exclusão acidental não inutilize o console."; } }

            public override string Disconnected { get { return "Desconectado"; } }
            public override string Mounting { get { return "Montando..."; } }
            public override string Unmounting { get { return "Desmontando..."; } }
            public override string MountedAt { get { return "Montado em {0}   ({1})"; } }
            public override string MountFailed { get { return "Falha ao montar"; } }
            public override string WaitingPs5 { get { return "PS5 desconectado — aguardando voltar..."; } }
            public override string Reconnecting { get { return "Reconectando..."; } }
            public override string Remounting { get { return "Remontando..."; } }

            public override string InvalidIp { get { return "Informe um IP válido do PS5 (ex.: 192.168.1.100)."; } }
            public override string InvalidIpBrowse { get { return "Informe um IP válido do PS5 antes de procurar as pastas."; } }
            public override string BrowseOpenError { get { return "Não consegui abrir o navegador de pastas:"; } }

            public override string TrayOpen { get { return "Abrir unidade"; } }
            public override string TrayShow { get { return "Mostrar janela"; } }
            public override string TrayUnmount { get { return "Desmontar"; } }
            public override string TrayExit { get { return "Sair"; } }
            public override string TrayConnected { get { return "PS5 {0} em {1}"; } }
            public override string TrayOffline { get { return "PS5 offline - aguardando"; } }
            public override string TrayIdle { get { return "Ps5FtpDrive - desconectado"; } }

            public override string BalMountedTitle { get { return "PS5 montado"; } }
            public override string BalMountedText { get { return "Unidade {0} pronta."; } }
            public override string BalStillTitle { get { return "Ainda rodando"; } }
            public override string BalStillText { get { return "A unidade continua montada. Use o ícone na bandeja para desconectar."; } }
            public override string BalBackTitle { get { return "PS5 voltou"; } }
            public override string BalBackText { get { return "A unidade {0} está disponível de novo."; } }

            public override string LogStarted { get { return "Iniciado em segundo plano."; } }
            public override string LogMounting { get { return "--- Montando {0}:{1}  pasta: {2}"; } }
            public override string LogError { get { return "ERRO: "; } }
            public override string LogPs5Lost { get { return "O PS5 parou de responder. A unidade continua montada e volta sozinha quando o console voltar."; } }
            public override string LogPs5Back { get { return "PS5 respondeu de novo. Atualizando a unidade..."; } }
            public override string LogReconnected { get { return "Conexão restabelecida."; } }
            public override string LogRemounting { get { return "Remontando a unidade..."; } }
            public override string LogAutoOn { get { return "Vai montar automaticamente ao iniciar o Windows."; } }
            public override string LogAutoOff { get { return "Montagem automática desativada."; } }
            public override string LogOpenFail { get { return "Não consegui abrir a pasta: "; } }
            public override string LogTesting { get { return "Testando {0} ..."; } }
            public override string LogPs5Ok { get { return "PS5 respondeu."; } }
            public override string LogProxy { get { return "Tradutor FTP local na porta {0}."; } }
            public override string LogCheckingPath { get { return "Verificando a pasta {0} ..."; } }
            public override string LogRcloneStart { get { return "Iniciando rclone para {0} ..."; } }
            public override string LogMounted { get { return "Montado em {0}."; } }
            public override string LogUnmountingDrive { get { return "Desmontando {0} ..."; } }

            public override string BrowseTitle { get { return "Escolher pasta no PS5"; } }
            public override string BrowseSelect { get { return "Selecionar esta pasta"; } }
            public override string BrowseCancel { get { return "Cancelar"; } }
            public override string BrowseReadError { get { return "Não consegui ler \"/{0}\":"; } }

            public override string ErrNoResponse { get { return "O PS5 não respondeu em {0}:{1}."; } }
            public override string ErrCheckConsole { get { return "Verifique se o console está ligado, na mesma rede, e se o ftpsrv.elf está rodando."; } }
            public override string ErrNoDrive { get { return "Nenhuma letra de unidade livre encontrada."; } }
            public override string ErrPathMissing { get { return "A pasta {0} não foi encontrada no PS5."; } }
            public override string ErrRcloneExited { get { return "O rclone encerrou ao montar."; } }
            public override string ErrTimeoutDrive { get { return "Tempo esgotado esperando a unidade {0}."; } }
            public override string ErrTimeoutList { get { return "Tempo esgotado ao ler a pasta no PS5."; } }
            public override string ErrBadPath { get { return "O caminho não pode conter '..'."; } }
            public override string ErrProtected { get { return "A pasta /{0} é protegida (pode inutilizar o console). Desmarque \"Ocultar pastas do sistema\" só se você realmente precisar acessá-la."; } }

            public override string DepExtractRclone { get { return "extraindo rclone (embutido)..."; } }
            public override string DepDownloadRclone { get { return "rclone não está embutido; baixando..."; } }
            public override string DepRcloneOk { get { return "rclone pronto."; } }
            public override string DepExtractWinFsp { get { return "extraindo WinFsp (embutido)..."; } }
            public override string DepDownloadWinFsp { get { return "WinFsp não está embutido; baixando..."; } }
            public override string DepInstallWinFsp { get { return "instalando WinFsp (vai abrir o pedido de administrador)..."; } }
            public override string DepWinFspOk { get { return "WinFsp instalado."; } }
            public override string DepErrRcloneMissing { get { return "rclone.exe não encontrado no pacote."; } }
            public override string DepErrWinFspUrl { get { return "Não consegui localizar o instalador do WinFsp."; } }
            public override string DepErrWinFspInstall { get { return "Instalação do WinFsp cancelada ou falhou: "; } }
            public override string DepErrWinFspUnavailable { get { return "O WinFsp não ficou disponível após a instalação."; } }
        }

        // =====================================================================
        private sealed class Es : Strings
        {
            public override string IpLabel { get { return "IP del PS5:"; } }
            public override string PortLabel { get { return "Puerto:"; } }
            public override string PathLabel { get { return "Carpeta en el PS5:"; } }
            public override string PathTip { get { return "Vacío o / = raíz del PS5. Ej.: data/homebrew"; } }
            public override string Browse { get { return "Elegir..."; } }
            public override string DriveLabel { get { return "Unidad:"; } }
            public override string LangLabel { get { return "Idioma:"; } }
            public override string Auto { get { return "Automática (primera libre)"; } }
            public override string AutoLang { get { return "Automático (sistema)"; } }
            public override string Mount { get { return "Montar"; } }
            public override string Unmount { get { return "Desmontar"; } }
            public override string OpenFolder { get { return "Abrir carpeta"; } }
            public override string Details { get { return "Detalles"; } }
            public override string AutoStartCheck { get { return "Montar automáticamente al iniciar Windows"; } }
            public override string SafeCheck { get { return "Ocultar carpetas del sistema (recomendado)"; } }
            public override string SafeTip { get { return "Oculta /system, /system_data, /preinst, /update y similares, para que un borrado accidental no inutilice la consola."; } }

            public override string Disconnected { get { return "Desconectado"; } }
            public override string Mounting { get { return "Montando..."; } }
            public override string Unmounting { get { return "Desmontando..."; } }
            public override string MountedAt { get { return "Montado en {0}   ({1})"; } }
            public override string MountFailed { get { return "Error al montar"; } }
            public override string WaitingPs5 { get { return "PS5 desconectado — esperando que vuelva..."; } }
            public override string Reconnecting { get { return "Reconectando..."; } }
            public override string Remounting { get { return "Remontando..."; } }

            public override string InvalidIp { get { return "Introduce una IP válida del PS5 (ej.: 192.168.1.100)."; } }
            public override string InvalidIpBrowse { get { return "Introduce una IP válida del PS5 antes de buscar carpetas."; } }
            public override string BrowseOpenError { get { return "No pude abrir el explorador de carpetas:"; } }

            public override string TrayOpen { get { return "Abrir unidad"; } }
            public override string TrayShow { get { return "Mostrar ventana"; } }
            public override string TrayUnmount { get { return "Desmontar"; } }
            public override string TrayExit { get { return "Salir"; } }
            public override string TrayConnected { get { return "PS5 {0} en {1}"; } }
            public override string TrayOffline { get { return "PS5 sin conexión - esperando"; } }
            public override string TrayIdle { get { return "Ps5FtpDrive - desconectado"; } }

            public override string BalMountedTitle { get { return "PS5 montado"; } }
            public override string BalMountedText { get { return "La unidad {0} está lista."; } }
            public override string BalStillTitle { get { return "Sigue en ejecución"; } }
            public override string BalStillText { get { return "La unidad sigue montada. Usa el icono de la bandeja para desconectar."; } }
            public override string BalBackTitle { get { return "El PS5 volvió"; } }
            public override string BalBackText { get { return "La unidad {0} está disponible otra vez."; } }

            public override string LogStarted { get { return "Iniciado en segundo plano."; } }
            public override string LogMounting { get { return "--- Montando {0}:{1}  carpeta: {2}"; } }
            public override string LogError { get { return "ERROR: "; } }
            public override string LogPs5Lost { get { return "El PS5 dejó de responder. La unidad sigue montada y vuelve sola cuando el consola regrese."; } }
            public override string LogPs5Back { get { return "El PS5 respondió de nuevo. Actualizando la unidad..."; } }
            public override string LogReconnected { get { return "Conexión restablecida."; } }
            public override string LogRemounting { get { return "Remontando la unidad..."; } }
            public override string LogAutoOn { get { return "Se montará automáticamente al iniciar Windows."; } }
            public override string LogAutoOff { get { return "Montaje automático desactivado."; } }
            public override string LogOpenFail { get { return "No pude abrir la carpeta: "; } }
            public override string LogTesting { get { return "Probando {0} ..."; } }
            public override string LogPs5Ok { get { return "El PS5 respondió."; } }
            public override string LogProxy { get { return "Traductor FTP local en el puerto {0}."; } }
            public override string LogCheckingPath { get { return "Comprobando la carpeta {0} ..."; } }
            public override string LogRcloneStart { get { return "Iniciando rclone para {0} ..."; } }
            public override string LogMounted { get { return "Montado en {0}."; } }
            public override string LogUnmountingDrive { get { return "Desmontando {0} ..."; } }

            public override string BrowseTitle { get { return "Elegir carpeta en el PS5"; } }
            public override string BrowseSelect { get { return "Seleccionar esta carpeta"; } }
            public override string BrowseCancel { get { return "Cancelar"; } }
            public override string BrowseReadError { get { return "No pude leer \"/{0}\":"; } }

            public override string ErrNoResponse { get { return "El PS5 no respondió en {0}:{1}."; } }
            public override string ErrCheckConsole { get { return "Comprueba que la consola esté encendida, en la misma red, y que ftpsrv.elf esté en ejecución."; } }
            public override string ErrNoDrive { get { return "No se encontró ninguna letra de unidad libre."; } }
            public override string ErrPathMissing { get { return "La carpeta {0} no se encontró en el PS5."; } }
            public override string ErrRcloneExited { get { return "rclone terminó al montar."; } }
            public override string ErrTimeoutDrive { get { return "Se agotó el tiempo esperando la unidad {0}."; } }
            public override string ErrTimeoutList { get { return "Se agotó el tiempo leyendo la carpeta en el PS5."; } }
            public override string ErrBadPath { get { return "La ruta no puede contener '..'."; } }
            public override string ErrProtected { get { return "La carpeta /{0} está protegida (puede inutilizar la consola). Desmarca \"Ocultar carpetas del sistema\" solo si realmente necesitas acceder a ella."; } }

            public override string DepExtractRclone { get { return "extrayendo rclone (incluido)..."; } }
            public override string DepDownloadRclone { get { return "rclone no está incluido; descargando..."; } }
            public override string DepRcloneOk { get { return "rclone listo."; } }
            public override string DepExtractWinFsp { get { return "extrayendo WinFsp (incluido)..."; } }
            public override string DepDownloadWinFsp { get { return "WinFsp no está incluido; descargando..."; } }
            public override string DepInstallWinFsp { get { return "instalando WinFsp (aparecerá el aviso de administrador)..."; } }
            public override string DepWinFspOk { get { return "WinFsp instalado."; } }
            public override string DepErrRcloneMissing { get { return "rclone.exe no se encontró en el paquete."; } }
            public override string DepErrWinFspUrl { get { return "No pude encontrar el instalador de WinFsp."; } }
            public override string DepErrWinFspInstall { get { return "La instalación de WinFsp se canceló o falló: "; } }
            public override string DepErrWinFspUnavailable { get { return "WinFsp no está disponible después de la instalación."; } }
        }
    }
}
