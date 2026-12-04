// Espacios de nombres necesarios
using System;
using System.Diagnostics;            // Process (abrir Notepad / navegador)
using System.Drawing;                // Color
using System.Globalization;          // CultureInfo
using System.Linq;                   // FirstOrDefault
using System.Speech.Recognition;     // SpeechRecognitionEngine, Grammar, Choices...
using System.Windows.Forms;

namespace Voz_MarcAyala
{
    public partial class Form1 : Form
    {
        // Motor de reconocimiento y cultura (idioma) utilizada
        private SpeechRecognitionEngine _rec;
        private CultureInfo _culture;

        // Por debajo de esta confianza el comando se ignora
        private const float UmbralConfianza = 0.60f;

        // Indica si el motor está escuchando en este momento
        private bool _escuchando;

        // Comandos que forman la gramática
        private static readonly string[] Comandos =
        {
            "hola",
            "limpiar",
            "salir",
            "color rojo",
            "color verde",
            "color azul",
            "abrir bloc de notas",
            "abrir navegador"
        };

        public Form1()
        {
            InitializeComponent();
            Shown += Form1_Shown;
            FormClosing += Form1_FormClosing;
            btnStart.Click += (_, __) => StartRecognition();
            btnStop.Click += (_, __) => StopRecognition();
        }

        private void Form1_Shown(object sender, EventArgs e)
        {
            btnStart.Enabled = false;

            try
            {
                // 1. Comprobar reconocedores instalados (preferimos es-ES)
                var instalados = SpeechRecognitionEngine.InstalledRecognizers();
                if (instalados.Count == 0)
                {
                    Log("No hay ningún reconocedor de voz instalado en el sistema.", true);
                    return;
                }

                RecognizerInfo info =
                    instalados.FirstOrDefault(r => r.Culture.Name.Equals("es-ES", StringComparison.OrdinalIgnoreCase))
                    ?? instalados.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "es")
                    ?? instalados[0];

                _culture = info.Culture;
                _rec = new SpeechRecognitionEngine(info);
                Log($"Reconocedor: {info.Name} ({_culture.Name})");

                // 2. Crear gramática de comandos
                var opciones = new Choices(Comandos);
                var gb = new GrammarBuilder(opciones) { Culture = _culture };
                var gramatica = new Grammar(gb) { Name = "Comandos" };

                // 3. Cargar la gramática en el motor
                _rec.LoadGrammar(gramatica);

                // 4. Configurar el micrófono como fuente
                _rec.SetInputToDefaultAudioDevice();

                // Eventos del motor
                _rec.SpeechRecognized += Rec_SpeechRecognized;
                _rec.RecognizeCompleted += Rec_RecognizeCompleted;

                btnStart.Enabled = true;
                Log("Listo. Pulsa \"Iniciar voz\" para empezar.");
            }
            catch (Exception ex)
            {
                // Por ejemplo: no hay micrófono conectado
                Log($"No se pudo inicializar el reconocedor: {ex.Message}", true);
            }
        }

        private void StartRecognition()
        {
            if (_rec == null || _escuchando) return;

            try
            {
                // Reconocimiento asíncrono continuo (varias frases seguidas)
                _rec.RecognizeAsync(RecognizeMode.Multiple);
                _escuchando = true;
                btnStart.Enabled = false;
                btnStop.Enabled = true;
                Log("Escuchando...");
            }
            catch (Exception ex)
            {
                Log($"No se pudo iniciar el reconocimiento: {ex.Message}", true);
            }
        }

        private void StopRecognition()
        {
            if (_rec == null || !_escuchando) return;

            // Termina la frase en curso y se detiene (lanza RecognizeCompleted)
            _rec.RecognizeAsyncStop();
            _escuchando = false;
            btnStop.Enabled = false;
            Log("Reconocimiento detenido.");
        }

        private void Rec_RecognizeCompleted(object sender, RecognizeCompletedEventArgs e)
        {
            EnHiloUI(() =>
            {
                if (e.Error != null)
                    Log($"Error en el reconocimiento: {e.Error.Message}", true);

                _escuchando = false;
                btnStart.Enabled = _rec != null;
                btnStop.Enabled = false;
            });
        }

        private void Rec_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            string texto = e.Result.Text;
            float confianza = e.Result.Confidence;

            EnHiloUI(() =>
            {
                // Filtrar por confianza
                if (confianza < UmbralConfianza)
                {
                    Log($"Ignorado: \"{texto}\" (confianza {confianza:P0} < {UmbralConfianza:P0})");
                    return;
                }

                lblLast.Text = $"Último reconocido: {texto} ({confianza:P0})";
                Log($"Comando: \"{texto}\" | Confianza: {confianza:P0}");

                // Ejecutar la acción asociada
                switch (texto)
                {
                    case "hola":
                        MessageBox.Show(this, "¡Hola! Te he entendido.", "RA2 Voz WinForms",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        break;

                    case "limpiar":
                        txtLog.Clear();
                        break;

                    case "salir":
                        StopRecognition();
                        // Se cierra cuando termine este manejador
                        BeginInvoke(new Action(Close));
                        break;

                    case "color rojo":
                        pnlColor.BackColor = Color.Red;
                        break;

                    case "color verde":
                        pnlColor.BackColor = Color.Green;
                        break;

                    case "color azul":
                        pnlColor.BackColor = Color.Blue;
                        break;

                    case "abrir bloc de notas":
                        AbrirProceso("notepad.exe");
                        break;

                    case "abrir navegador":
                        AbrirProceso("https://es.wikipedia.org");
                        break;
                }
            });
        }

        private void AbrirProceso(string destino)
        {
            try
            {
                // UseShellExecute permite abrir una URL con el navegador por defecto
                Process.Start(new ProcessStartInfo(destino) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log($"No se pudo abrir \"{destino}\": {ex.Message}", true);
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_rec == null) return;

            try
            {
                _rec.SpeechRecognized -= Rec_SpeechRecognized;
                _rec.RecognizeCompleted -= Rec_RecognizeCompleted;
                _rec.RecognizeAsyncCancel();
                _rec.Dispose();
            }
            catch
            {
                // Al cerrar la aplicación no importa si falla la liberación
            }
            finally
            {
                _rec = null;
            }
        }

        // Los eventos del motor pueden llegar desde otro hilo: los pasamos al hilo de la UI
        private void EnHiloUI(Action accion)
        {
            if (IsDisposed) return;

            if (InvokeRequired)
                BeginInvoke(accion);
            else
                accion();
        }

        private void Log(string msg, bool isError = false)
        {
            // El TextBox de WinForms necesita "\r\n" (Environment.NewLine) para saltar de línea
            string prefijo = isError ? "ERROR: " : "";
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {prefijo}{msg}{Environment.NewLine}");
        }
    }
}
