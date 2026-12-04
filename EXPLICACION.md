# Práctica 5 – Reconocimiento de voz en Windows Forms (RA2 Voz WinForms)

**Módulo:** M07 – Desenvolupament d'interfícies
**Alumno:** Marc Ayala

## Entorno

- Proyecto *Windows Forms App (.NET Framework 4.8)* – `Voz_MarcAyala/Voz_MarcAyala.slnx`
- Referencia `System.Speech` (Assemblies > Framework)
- Reconocedor utilizado: `MS-3082-80-DESK` (español, es-ES)

## Interfaz

| Control | Nombre | Función |
|---|---|---|
| Button | `btnStart` | Iniciar voz |
| Button | `btnStop` | Parar voz (deshabilitado mientras no se escucha) |
| Label | `lblLast` | Último comando reconocido y su confianza |
| Panel | `pnlColor` | Cambia de color con los comandos `color ...` |
| TextBox | `txtLog` | Log multilínea de solo lectura con barra de desplazamiento |

Además hay una etiqueta con la lista de comandos disponibles para ayudar al usuario.

## Cómo se ha resuelto cada hueco del código

### 1. Importar los espacios de nombres
Se han añadido `System.Speech.Recognition` (motor y gramáticas), `System.Globalization` (`CultureInfo`), `System.Diagnostics` (`Process`, para abrir programas), `System.Drawing` (`Color`) y `System.Linq` (`FirstOrDefault`, para buscar el reconocedor).

### 2. Definir el motor de reconocimiento y la cultura
Campos `SpeechRecognitionEngine _rec` y `CultureInfo _culture`. También se ha añadido una constante `UmbralConfianza = 0.60f`, un booleano `_escuchando` para saber el estado del motor y un array con los comandos.

### 3. `Form1_Shown` – inicializar el reconocedor
1. **Comprobar reconocedores instalados:** con `SpeechRecognitionEngine.InstalledRecognizers()`. Se busca primero `es-ES`, después cualquier español y, si no, el primero disponible. Si no hay ninguno, se escribe un error en el log y el botón *Iniciar voz* queda deshabilitado.
2. **Crear la gramática:** un `Choices` con los 8 comandos, dentro de un `GrammarBuilder` con la misma cultura del reconocedor y, a partir de él, un `Grammar` llamado "Comandos". Al usar una gramática cerrada, el motor solo reconoce esas frases, lo que hace el reconocimiento mucho más fiable que el dictado libre.
3. **Cargar la gramática:** `_rec.LoadGrammar(gramatica)`.
4. **Micrófono como fuente:** `_rec.SetInputToDefaultAudioDevice()`.

También se suscriben los eventos `SpeechRecognized` y `RecognizeCompleted`. Todo va dentro de un `try/catch`, para que si falta el micrófono se muestre el error en el log en vez de cerrarse la aplicación.

### 4. `StartRecognition` – iniciar reconocimiento asíncrono
`_rec.RecognizeAsync(RecognizeMode.Multiple)`: el reconocimiento es asíncrono (no bloquea la interfaz) y en modo *Multiple*, que sigue escuchando después de cada frase. Si ya está escuchando no hace nada (llamar dos veces a `RecognizeAsync` lanza una excepción). Se deshabilita *Iniciar voz* y se habilita *Parar voz*.

### 5. `StopRecognition` – parar el reconocimiento
`_rec.RecognizeAsyncStop()`, que deja terminar la frase en curso antes de parar. Cuando el motor termina de verdad se produce `RecognizeCompleted`, y ahí se vuelve a habilitar *Iniciar voz* (y se registra el error si lo hubiera).

### 6. `Rec_SpeechRecognized` – filtrar por confianza y ejecutar acciones
- Como el evento puede llegar desde un hilo distinto al de la interfaz, el código se ejecuta mediante `BeginInvoke` (método auxiliar `EnHiloUI`).
- Si `e.Result.Confidence < 0.60` se registra como "Ignorado" y no se hace nada.
- Si no, se actualiza `lblLast` y se escribe en el log **la hora, el comando y la confianza**.
- Un `switch` sobre `e.Result.Text` ejecuta la acción:

| Comando | Acción |
|---|---|
| hola | `MessageBox.Show(...)` |
| limpiar | `txtLog.Clear()` |
| salir | para el reconocimiento y cierra el formulario (`BeginInvoke(Close)`) |
| color rojo / verde / azul | `pnlColor.BackColor = Color.Red / Green / Blue` |
| abrir bloc de notas | `Process.Start("notepad.exe")` |
| abrir navegador | `Process.Start` con `https://es.wikipedia.org` y `UseShellExecute = true` (navegador por defecto) |

### Otros detalles
- **`Log`:** se usa `Environment.NewLine` en lugar de `\n`, porque el `TextBox` de WinForms necesita `\r\n` para saltar de línea. Los errores llevan el prefijo `ERROR:`.
- **`Form1_FormClosing`:** se desuscriben los eventos, se cancela el reconocimiento (`RecognizeAsyncCancel`) y se libera el motor (`Dispose`), para no dejar el micrófono ocupado.

## Pruebas

- Compilación sin errores ni avisos.
- Prueba de la gramática con audio sintetizado (voz *Microsoft Helena*, es-ES): los 8 comandos se reconocen correctamente (confianza 65–71 %) y una frase que no está en la gramática ("buenas tardes") se rechaza.

## Capturas

| Captura | Archivo |
|---|---|
| Formulario en ejecución | `capturas/01_formulario.png` |
| Log con comandos reconocidos | `capturas/02_log.png` |
| Panel con colores cambiados | `capturas/03_rojo.png`, `04_verde.png`, `05_azul.png` |
