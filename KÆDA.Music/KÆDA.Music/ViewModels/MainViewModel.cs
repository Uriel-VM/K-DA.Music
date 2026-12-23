using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KÆDA.Music.Models;
using KÆDA.Music.Services;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Windows.Input;
using System.Text;

namespace KÆDA.Music.ViewModels
{

    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool mostrarCola;

        [ObservableProperty]
        private bool mostrarPreguntaFormato;

        [ObservableProperty]
        private string formatoPreferidoPropuesto = string.Empty;

        [ObservableProperty]
        private bool mostrarErrorReproduccion;

        [ObservableProperty]
        private string mensajeErrorReproduccion = string.Empty;

        [ObservableProperty]
        private string formatoError = string.Empty;

        [ObservableProperty]
        private bool tieneAlternativas;

        [ObservableProperty]
        private double progreso;

        [ObservableProperty]
        private double duracion;

        [ObservableProperty]
        private Cancion? cancionActual;

        [ObservableProperty]
        private Cancion? cancionSeleccionada;

        [ObservableProperty]
        private bool estaReproduciendo;

        [ObservableProperty]
        private string estadoReproduccion = "Detenido";

        public ObservableCollection<ElementoCola> Cola => colaService.Cola;
        public ObservableCollection<Cancion> Canciones { get; } = new();
        public ObservableCollection<CarpetaMusical> Carpetas { get; } = new();

        private readonly ColaReproduccionService colaService;
        private readonly Dictionary<string, int> intentosAlternativosExitosos = new();
        private readonly Dictionary<string, string> formatosPreferidos = new();
        private readonly IDispatcherTimer temporizadorProgreso;
        private readonly BibliotecaService bibliotecaService;
        private readonly SelectorCarpetaService selectorCarpetaService;
        private readonly ReproductorService reproductorService;

        private bool procesandoFinReproduccion;
        public int CantidadCanciones => Canciones.Count;
        private string? rutaCancionEnReproduccion;
        public bool EstaArrastrandoProgreso { get; private set; }

        public bool MostrarAvisoReproduccion =>
    MostrarErrorReproduccion || MostrarPreguntaFormato;

        partial void OnMostrarErrorReproduccionChanged(bool value)
        {
            OnPropertyChanged(nameof(MostrarAvisoReproduccion));
        }

        partial void OnMostrarPreguntaFormatoChanged(bool value)
        {
            OnPropertyChanged(nameof(MostrarAvisoReproduccion));
        }

        private string ObtenerClavePreferencia(Cancion cancion)
        {
            string hash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(cancion.RutaArchivo)));

            return $"FormatoPreferido_{hash}";
        }

        public ICommand AgregarCarpetaCommand { get; }

        public MainViewModel(
            BibliotecaService bibliotecaService,
            SelectorCarpetaService selectorCarpetaService,
            ReproductorService reproductorService,
            ColaReproduccionService colaService)
        {
            this.bibliotecaService = bibliotecaService;
            this.selectorCarpetaService = selectorCarpetaService;
            this.reproductorService = reproductorService;
            this.colaService = colaService;
            this.reproductorService.ReproduccionTerminada += 
                AlTerminarReproduccion;

            AgregarCarpetaCommand = new Command(async () =>
                await AgregarCarpetaAsync());

            temporizadorProgreso = Application.Current!.Dispatcher.CreateTimer();
            temporizadorProgreso.Interval = TimeSpan.FromMilliseconds(500);
            temporizadorProgreso.IsRepeating = true;
            temporizadorProgreso.Tick += (s, e) =>
            
            {

                if (EstaReproduciendo && !EstaArrastrandoProgreso)
                {
                    Progreso = reproductorService.Posicion;
                    Duracion = reproductorService.Duracion;
                }
            };
        }

        private void AlTerminarReproduccion(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                if (procesandoFinReproduccion)
                    return;

                procesandoFinReproduccion = true;

                try
                {
                    EstaReproduciendo = false;

                    if (colaService.Cola.Count > 0)
                    {
                        await SiguienteAsync();
                    }
                    else
                    {
                        temporizadorProgreso.Stop();
                        Progreso = Duracion;
                        EstadoReproduccion = "Finalizado";
                    }
                }
                finally
                {
                    procesandoFinReproduccion = false;
                }
            });
        }

        public async Task ActualizarBibliotecaAsync()
        {
            var canciones = await bibliotecaService.ObtenerCancionesAsync();

            Canciones.Clear();

            foreach (var cancion in canciones)
                Canciones.Add(cancion);
            
            OnPropertyChanged(nameof(CantidadCanciones));
        }

        public async Task AgregarCarpetaAsync()
        {
            var ruta = await selectorCarpetaService.SeleccionarCarpetaAsync();

            if (string.IsNullOrWhiteSpace(ruta))
                return;

            var nombre = Path.GetFileName(ruta.TrimEnd(
                Path.DirectorySeparatorChar));

            bibliotecaService.AgregarCarpeta(nombre, ruta);

            Carpetas.Clear();

            foreach (var carpeta in bibliotecaService.Carpetas)
                Carpetas.Add(carpeta);

            await ActualizarBibliotecaAsync();
        }

        public void IniciarBusqueda()
        {

            EstaArrastrandoProgreso = true;
        
        }

        public void FinalizarBusqueda(double posicion)
        {
            reproductorService.Buscar(posicion);

            Progreso = posicion;
            EstaArrastrandoProgreso = false;
        }


        [RelayCommand]
        private async Task ReproducirAsync()
        {
            if (CancionSeleccionada is null)
                return;

            MostrarErrorReproduccion = false;

            string clavePreferencia =
                ObtenerClavePreferencia(CancionSeleccionada);

            string rutaPreferida = Preferences.Get(
                clavePreferencia,
                string.Empty);

            string rutaAReproducir =
                !string.IsNullOrEmpty(rutaPreferida) &&
                File.Exists(rutaPreferida)
                    ? rutaPreferida
                    : CancionSeleccionada.RutaArchivo;

            if (!string.IsNullOrEmpty(rutaPreferida) &&
                !File.Exists(rutaPreferida))
            {
                Preferences.Remove(clavePreferencia);
                formatosPreferidos.Remove(CancionSeleccionada.RutaArchivo);
            }

            try
            {
                await reproductorService.ReproducirAsync(rutaAReproducir);

                rutaCancionEnReproduccion = rutaAReproducir;

                CancionActual = CancionSeleccionada;

                EstaReproduciendo = true;
                EstadoReproduccion = "Reproduciendo";

                Duracion = reproductorService.Duracion;
                Progreso = 0;

                temporizadorProgreso.Start();
            }
            catch (Exception ex)
            {
                EstaReproduciendo = false;
                rutaCancionEnReproduccion = string.Empty;
                temporizadorProgreso.Stop();

                EstadoReproduccion = "Error al reproducir";

                FormatoError = Path.GetExtension(
                    rutaAReproducir).ToUpperInvariant();

                MensajeErrorReproduccion =
                    $"No se pudo abrir el archivo de audio: {ex.Message}";

                if (!string.Equals(
                    rutaAReproducir,
                    CancionSeleccionada.RutaArchivo,
                    StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(CancionSeleccionada.RutaArchivo) &&
                        !CancionSeleccionada.RutasAlternativas.Contains(
                            CancionSeleccionada.RutaArchivo))
                    {
                        CancionSeleccionada.RutasAlternativas.Add(
                            CancionSeleccionada.RutaArchivo);
                    }
                }

                TieneAlternativas =
                    CancionSeleccionada.RutasAlternativas.Count > 0;

                MostrarErrorReproduccion = true;

                System.Diagnostics.Debug.WriteLine(
                    $"Error reproduciendo {FormatoError}: {ex}");
            }
        }

        [RelayCommand]
        private void Pausar()
        {
            reproductorService.Pausar();

            EstaReproduciendo = false;
            EstadoReproduccion = "En pausa";
        }

        [RelayCommand]
        private void Reanudar()
        {
            reproductorService.Reanudar();

            EstaReproduciendo = true;
            EstadoReproduccion = "Reproduciendo";
        }

        [RelayCommand]
        private void Detener()
        {
            reproductorService.Detener();

            temporizadorProgreso.Stop();
            Progreso = 0;
            Duracion = 0;

            rutaCancionEnReproduccion = null;

            EstaReproduciendo = false;
            EstadoReproduccion = "Detenido";
        }

        [RelayCommand]
        private async Task AlternarReproduccionAsync()
        {
            if (CancionSeleccionada is null)
                return;

            // Comprobar si seleccionamos una canción diferente.
            if (CancionActual != CancionSeleccionada ||
                string.IsNullOrEmpty(rutaCancionEnReproduccion))
            {
                await ReproducirAsync();
                return;
            }

            // Si es la misma canción, alternar reproducción y pausa.
            if (EstaReproduciendo)
            {
                Pausar();
            }
            else if (EstadoReproduccion == "En pausa")
            {
                Reanudar();
            }
            else
            {
                await ReproducirAsync();
            }
        }

        [RelayCommand]
        private async Task ReproducirCancionAsync(Cancion cancion)
        {
            if (cancion is null)
                return;

            CancionSeleccionada = cancion;

            await ReproducirAsync();
        }
        
        [RelayCommand]
        private async Task SiguienteAsync()
        {
            if (Canciones.Count == 0)
                return;

            Cancion? referencia = MostrarErrorReproduccion                
                ? CancionSeleccionada
                : CancionActual ?? CancionSeleccionada;

            Cancion? siguiente;

            if (colaService.Cola.Count > 0)
            {
                siguiente = colaService.ObtenerSiguiente();
            }
            else
            {
                int indiceActual = Canciones.IndexOf(referencia!);

                int siguienteIndice = indiceActual < 0
                    ? 0
                    : (indiceActual + 1) % Canciones.Count;

                siguiente = Canciones[siguienteIndice];
            }

            if (siguiente is null)
                return;

            CancionSeleccionada = siguiente;

            MostrarErrorReproduccion = false;

            await ReproducirAsync();
        }

        [RelayCommand]
        private async Task AnteriorAsync()
        {
            if (Canciones.Count == 0)
                return;

            Cancion? referencia = MostrarErrorReproduccion
                ? CancionSeleccionada
                : CancionActual ?? CancionSeleccionada;

            int indiceActual = Canciones.IndexOf(referencia!);

            int anterior = indiceActual < 0
                ? 0
                : (indiceActual - 1 + Canciones.Count) % Canciones.Count;

            CancionSeleccionada = Canciones[anterior];

            MostrarErrorReproduccion = false;

            await ReproducirAsync();
        }

        [RelayCommand]
        private void CerrarErrorReproduccion()
        {
            MostrarErrorReproduccion = false;
        }

        [RelayCommand]
        private async Task ReproducirAlternativaAsync()
        {
            if (CancionSeleccionada is null ||
                CancionSeleccionada.RutasAlternativas.Count == 0)
                return;

            var rutasPendientes =
                CancionSeleccionada.RutasAlternativas.ToList();

            MostrarErrorReproduccion = false;

            foreach (var ruta in rutasPendientes)
            {
                try
                {
                    await reproductorService.ReproducirAsync(ruta);

                    rutaCancionEnReproduccion = ruta;
                    CancionActual = CancionSeleccionada;

                    EstaReproduciendo = true;
                    EstadoReproduccion = "Reproduciendo";

                    Duracion = reproductorService.Duracion;
                    Progreso = 0;

                    TieneAlternativas = true;
                    temporizadorProgreso.Start();

                    string clave = CancionSeleccionada.RutaArchivo;

                    if (!intentosAlternativosExitosos.ContainsKey(clave))
                        intentosAlternativosExitosos[clave] = 0;

                    intentosAlternativosExitosos[clave]++;

                    if (intentosAlternativosExitosos[clave] >= 2)
                    {
                        FormatoPreferidoPropuesto =
                            Path.GetExtension(ruta).TrimStart('.').ToUpperInvariant();

                        MostrarPreguntaFormato = true;
                    }

                    return;
                }
                catch (Exception ex)
                {
                    CancionSeleccionada.RutasAlternativas.Remove(ruta);

                    FormatoError = Path.GetExtension(ruta).ToUpperInvariant();

                    MensajeErrorReproduccion =
                        $"No se pudo reproducir esta versión: {ex.Message}";

                    System.Diagnostics.Debug.WriteLine(
                        $"Error reproduciendo alternativa {ruta}: {ex}");
                }
            }

            EstaReproduciendo = false;
            temporizadorProgreso.Stop();

            Duracion = 0;
            Progreso = 0;

            TieneAlternativas =
                CancionSeleccionada.RutasAlternativas.Count > 0;

            EstadoReproduccion = "Error al reproducir";
            MostrarErrorReproduccion = true;
        }

        [RelayCommand]
        private void AceptarFormatoPreferido()
        {
            if (CancionSeleccionada is null ||
                string.IsNullOrEmpty(rutaCancionEnReproduccion))
                return;

            formatosPreferidos[CancionSeleccionada.RutaArchivo] =
                rutaCancionEnReproduccion;

            Preferences.Set(
                ObtenerClavePreferencia(CancionSeleccionada),
                rutaCancionEnReproduccion);

            MostrarPreguntaFormato = false;
            MostrarErrorReproduccion = false;

            intentosAlternativosExitosos.Remove(
                CancionSeleccionada.RutaArchivo);
        }

        [RelayCommand]
        private void RechazarFormatoPreferido()
        {
            MostrarPreguntaFormato = false;

            if (CancionSeleccionada is not null)
            {
                intentosAlternativosExitosos.Remove(
                    CancionSeleccionada.RutaArchivo);
            }
        }

        [RelayCommand]
        private void AgregarACola(Cancion cancion)
        {
            if (cancion is null)
                return;

            colaService.Agregar(cancion);
        }

        [RelayCommand]
        private void EliminarDeCola(ElementoCola elemento)
        {
            colaService.Eliminar(elemento);
        }

        [RelayCommand]
        private void LimpiarCola()
        {
            colaService.Limpiar();
        }

        [RelayCommand]
        private void AlternarCola()
        {
            MostrarCola = !MostrarCola;
        }

    }

}
