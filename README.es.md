# Ps5FtpDrive

[English](README.md) · [Português (BR)](README.pt-BR.md) · **Español**

**Un único `Ps5FtpDrive.exe`: escribe la IP del PS5, elige la carpeta, pulsa Montar — y aparece como una unidad de red (`P:`) en Windows.**

<p align="center">
  <img src="docs/shot-es.png" alt="Ps5FtpDrive montado en /data/homebrew" width="554" />
  <br/>
  <sub>panel de detalles omitido en la captura</sub>
</p>

Abre, edita y organiza archivos directamente en Notepad, VS Code o el Explorador — sin cliente FTP, sin arrastrar archivos. Puedes montar la raíz de la consola o **solo una carpeta** (p. ej. `/data`, `/data/homebrew`).

## Descarga

Descarga el `Ps5FtpDrive.exe` más reciente en **[Releases](../../releases/latest)**. Es un único archivo (~33 MB) con todo incluido — no hay que instalar nada, salvo WinFsp en la primera ejecución, que el propio programa instala.

## Cómo usar

1. Doble clic en **`Ps5FtpDrive.exe`**.
2. Confirma la **IP del PS5** (p. ej. `192.168.1.100`) y el puerto (`2121`).
3. En **Carpeta en el PS5**, deja `/` para la raíz o escribe la carpeta — o pulsa **Elegir...** para navegar por las carpetas de la consola.
4. Pulsa **Montar**.

La unidad (automática = primera libre, desde `P:`) se abre ya en la carpeta seleccionada.

| Para... | Haz |
|---|---|
| Montar solo una carpeta (`/data`, `/data/homebrew`…) | escribe **Carpeta en el PS5** y pulsa **Montar** (la carpeta se comprueba antes) |
| Explorar el PS5 | **Elegir...** → doble clic entra, `..` sube, **Seleccionar esta carpeta** confirma |
| Volver a la raíz | borra el campo o escribe `/` |
| Cambiar la IP | **Desmontar**, edita el campo, **Montar** (la última configuración se guarda) |
| Desconectar | **Desmontar** |
| Salir de verdad | cierra la ventana desmontada, o **Salir** en el icono de la bandeja |

Con la unidad montada, cerrar la ventana **no desmonta**: la app pasa a la bandeja y sigue sirviendo la unidad. Abrir el EXE otra vez solo trae la ventana de vuelta.

## Idioma

La interfaz sigue el idioma de Windows — **inglés, portugués (Brasil) y español** están incluidos (cualquier otro usa inglés). También puedes cambiarlo al momento con el selector **Idioma**, que se guarda, o forzarlo con `--lang en|pt|es`.

<p align="center">
  <img src="docs/shot-en.png" alt="Interface in English" width="420" />
  &nbsp;&nbsp;
  <img src="docs/shot-pt.png" alt="Interface em português" width="420" />
</p>

## Primera ejecución

El EXE ya trae todo dentro:

- **rclone** (incluido) — se extrae a `%APPDATA%\Ps5FtpDrive\bin\rclone.exe` en el primer uso;
- **WinFsp** (incluido) — el controlador que crea la unidad. La primera vez Windows pide **administrador** (UAC). Una vez por equipo.

Después de eso: sin dependencias, sin instalador, sin Python. Para usarlo en otro equipo, **copia solo el EXE**.

## Si el PS5 se apaga, entra en reposo o se cae la red

La unidad **no se desmonta**: la letra `P:` sigue ahí. Lo que cambia es que las operaciones fallan rápido (8 s para conectar, 30 s por lectura) en vez de quedarse colgadas minutos — antes el valor por defecto de rclone era 1 minuto por intento.

La app comprueba la consola cada 6 segundos con una **prueba FTP real** (espera el banner `220` a través del traductor interno), no solo ping/TCP. Eso cubre también el PS5 **en reposo**, que a veces acepta la conexión TCP pero no responde nada:

| Situación | Qué aparece |
|---|---|
| Consola apagada / en reposo | estado naranja **"PS5 desconectado — esperando que vuelva..."**, bandeja en `PS5 sin conexión` |
| La consola vuelve | **"Reconectando..."** → limpia la caché de rclone → vuelve a verde **"Montado en P: (/data/homebrew)"** |
| El proceso de montaje se cayó | **"Remontando..."** y la unidad vuelve sola |

Cuando la consola vuelve, un `F5` en el Explorador (o reabrir la carpeta) actualiza el listado — la caché de directorios de rclone dura 30 s.

**Lo único que no se recupera solo:** si el PS5 toma **otra IP** (DHCP) tras reiniciar. Entonces: **Desmontar** → corregir la IP → **Montar**. Consejo: fija la IP de la consola en el router.

## Opciones

- **Carpeta en el PS5** — `/` (raíz) o cualquier subcarpeta: `data`, `data/homebrew`, `user`, `data/PS5LM`… La ruta se normaliza (acepta `\` o `/`, con o sin barra inicial) y **se comprueba en la consola antes de montar** — si no existe, la app avisa en vez de crear una unidad vacía. El nombre del volumen pasa a `PS5 <carpeta>`.
- **Unidad** — "Automática (primera libre)" o una letra concreta.
- **Ocultar carpetas del sistema** — activado por defecto. Oculta las carpetas que pueden inutilizar la consola (ver *Cuidado* abajo) y bloquea montarlas directamente. Se guarda como `safe_mode=` en `settings.ini`.
- **Montar automáticamente al iniciar Windows** — crea una entrada en `HKCU\...\Run` con `--autostart`. Al encender el PC, la app monta en segundo plano y queda en la bandeja.

Ajustes y registros en **`%APPDATA%\Ps5FtpDrive`**:

```
settings.ini    IP, puerto, carpeta remota, unidad, idioma, autostart
rclone.conf     se genera en cada montaje (apunta al traductor interno)
browse.conf     temporal, solo lo usa el explorador de carpetas
mount.log       registro de rclone
proxy.log       correcciones del traductor FTP
app.log         registro de la aplicación
bin\rclone.exe  extraído del EXE
```

## Por qué hay un "traductor FTP" dentro de la app

El `ftpsrv.elf` del PS5 responde `226` a `MKD`, `RMD`, `RNFR` y `RNTO`, pero el protocolo FTP exige `257` / `250` / `350` / `250` (y `250` para `DELE`). Cualquier cliente lo interpreta como error — en Windows se convierte en:

> *"The request could not be performed because of an I/O device error."*

…aunque la carpeta se haya creado en la consola.

La app levanta un proxy **dentro de su propio proceso**, en `127.0.0.1:<puerto libre>`, que habla con el PS5 y corrige solo esos códigos (cada corrección va a `proxy.log`):

```
P:\  ->  rclone  ->  proxy interno (127.0.0.1)  ->  ftpsrv.elf  192.168.1.100:2121
```

No se instala ni se modifica nada en el PS5.

## Requisitos

- Windows 10/11 (x64)
- PS5 encendido, en la misma red, con el payload **`ftpsrv.elf`** activo en el puerto 2121
- Administrador **una vez** (instalación de WinFsp)

## Aviso legal

- Este es un proyecto **no oficial**, sin vínculo, patrocinio ni respaldo de Sony Interactive Entertainment.
- "PlayStation" y "PS5" son **marcas** de Sony Interactive Entertainment Inc., usadas aquí solo de forma descriptiva (compatibilidad).
- El proyecto **no contiene** código de Sony, claves, firmware, SDK, exploits ni ninguna forma de elusión de protecciones. Solo habla **FTP** con el `ftpsrv.elf` que **tú** ya ejecutas en la consola.
- No hay ninguna función de piratería: nada aquí copia, descifra ni instala juegos.
- Código propio bajo licencia **MIT** (`LICENSE`); las dependencias incluidas (rclone y WinFsp) y sus licencias están en `THIRD_PARTY_NOTICES.md`.

## ⚠️ Cuidado

La unidad expone la **raíz** del PS5. Con **Ocultar carpetas del sistema** activado (por defecto), las carpetas peligrosas ni aparecen — se filtran con `--exclude` de rclone, y montar una de ellas directamente se rechaza con un aviso:

`system`, `system_data`, `system_ex`, `system_tmp`, `preinst`, `preinst2`, `update`, `app_temp*`, `app_tmp`, `mnt`, `devlog`, `devbin`, `original_system_data`, `original_user`, `dev`, `host`, `host0`, `hostapp`

Si de verdad necesitas acceder a alguna (para inspeccionar algo), desmarca **Ocultar carpetas del sistema** — sabiendo que una escritura equivocada ahí puede inutilizar la consola. Trabaja en `\data`, `\user` y en las carpetas de homebrew/juegos. La protección es una red de seguridad de la interfaz, no una barrera de seguridad.

## Problemas

**"El PS5 no respondió en 192.168.x.x:2121"**
Consola apagada, IP incorrecta o `ftpsrv.elf` sin ejecutar. Pruébalo en el navegador: `ftp://192.168.1.100:2121/`.

**Error de E/S al crear una carpeta o renombrar**
Mira `%APPDATA%\Ps5FtpDrive\proxy.log`. Debe mostrar líneas como `MKD: 226 Directory created -> 257 Directory created`. Si no existe, el proxy no arrancó — cierra la app (bandeja → Salir) y ábrela otra vez.

**UAC cancelado en la primera ejecución**
WinFsp no se instaló. Ejecuta de nuevo y acepta; o instálalo manualmente desde <https://winfsp.dev>.

**La unidad quedó "atascada" tras reiniciar el PS5**
Desmonta y monta otra vez. Como último recurso, reinicia Windows (WinFsp libera el punto de montaje).

**El antivirus se queja del EXE**
Es un ejecutable .NET compilado desde el código en `src\`, con dos binarios legítimos incluidos (rclone y el instalador de WinFsp). Si prefieres, compílalo tú mismo.

**Empezar de cero**
Bandeja → Salir, borra `%APPDATA%\Ps5FtpDrive` y abre el EXE de nuevo.

## Compilar desde el código

Solo requiere **.NET Framework 4.x** (el `csc.exe` que ya viene en Windows).

```bat
build.bat
```

El script descarga una vez rclone y el instalador de WinFsp en `vendor\`, y genera `Ps5FtpDrive.exe` (~33 MB) con ambos incluidos, más icono y manifiesto.

Las releases se generan automáticamente: al enviar una etiqueta `v*`, el workflow de GitHub Actions en `.github/workflows/release.yml` compila el EXE en un runner Windows y lo adjunta a la release.

```
Ps5FtpDrive\
├─ Ps5FtpDrive.exe          la aplicación (todo dentro)
├─ build.bat / build.ps1    compilación
├─ src\
│  ├─ Program.cs            entrada, instancia única, --lang
│  ├─ MainForm.cs           interfaz (WinForms) y bandeja
│  ├─ FolderBrowser.cs      explorador de carpetas del PS5
│  ├─ MountController.cs    orquesta proxy -> rclone -> unidad
│  ├─ FtpProxy.cs           traductor de respuestas de ftpsrv
│  ├─ Strings.cs            textos en / pt-BR / es
│  ├─ Deps.cs               extrae rclone / instala WinFsp
│  ├─ Settings.cs           preferencias y autostart
│  └─ JobObject.cs          rclone muere con la app
├─ assets\                  icono y manifiesto
├─ docs\                    capturas
└─ vendor\                  rclone.zip + winfsp.msi (se bajan al compilar)
```

## Desinstalar

1. Desmonta.
2. Borra `Ps5FtpDrive.exe` y el acceso directo.
3. Borra `%APPDATA%\Ps5FtpDrive`.
4. Opcional: desinstala **WinFsp** y **rclone** en Configuración → Aplicaciones.
