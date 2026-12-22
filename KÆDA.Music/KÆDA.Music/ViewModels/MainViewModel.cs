using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KÆDA.Music.Models;
using KÆDA.Music.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace KÆDA.Music.ViewModels
{

    public partial class MainViewModel : ObservableObject
    {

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

        public ObservableCollection<Cancion> Canciones { get; } = new();
        public ObservableCollection<CarpetaMusical> Carpetas { get; } = new();

        private readonly IDispatcherTimer temporizadorProgreso;
        private readonly BibliotecaService bibliotecaService;
        private readonly SelectorCarpetaService selectorCarpetaService;
        private readonly ReproductorService reproductorService;

        public ICommand AgregarCarpetaCommand { get; }

        public MainViewModel(
            BibliotecaService bibliotecaService,
            SelectorCarpetaService selectorCarpetaService,
            ReproductorService reproductorService)
        {
            this.bibliotecaService = bibliotecaService;
            this.selectorCarpetaService = selectorCarpetaService;
            this.reproductorService = reproductorService;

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
            if (CancionSeleccionada is null) return;

            try
            {
                await reproductorService.ReproducirAsync(
                    CancionSeleccionada.RutaArchivo);

                rutaCancionEnReproduccion = CancionSeleccionada.RutaArchivo;

                CancionActual = CancionSeleccionada;

                EstaReproduciendo = true;
                EstadoReproduccion = "Reproduciendo";

            }
            catch (Exception ex)
            {
                EstadoReproduccion = "Error al reproducir";
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }

            CancionActual = CancionSeleccionada;

            Duracion = reproductorService.Duracion;
            Progreso = 0;

            temporizadorProgreso.Start();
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
            bool esOtraCancion = !string.Equals(
                rutaCancionEnReproduccion,
                CancionSeleccionada.RutaArchivo,
                StringComparison.OrdinalIgnoreCase);

            if (esOtraCancion)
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

        public int CantidadCanciones => Canciones.Count;
        private string? rutaCancionEnReproduccion;
        public bool EstaArrastrandoProgreso { get; private set; }
    }

}
