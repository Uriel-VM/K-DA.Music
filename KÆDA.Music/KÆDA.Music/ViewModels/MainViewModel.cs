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
        private Cancion? cancionSeleccionada;

        [ObservableProperty]
        private bool estaReproduciendo;

        [ObservableProperty]
        private string estadoReproduccion = "Detenido";

        public ObservableCollection<Cancion> Canciones { get; } = new();
        public ObservableCollection<CarpetaMusical> Carpetas { get; } = new();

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


        [RelayCommand]
        private async Task ReproducirAsync()
        {
            if (CancionSeleccionada is null) return;

            try
            {
                await reproductorService.ReproducirAsync(
                    CancionSeleccionada.RutaArchivo);

                rutaCancionEnReproduccion = CancionSeleccionada.RutaArchivo;

                EstaReproduciendo = true;
                EstadoReproduccion = "Reproduciendo";

            }
            catch (Exception ex)
            {
                EstadoReproduccion = "Error al reproducir";
                System.Diagnostics.Debug.WriteLine(ex.Message);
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

        public int CantidadCanciones => Canciones.Count;
        private string? rutaCancionEnReproduccion;
    }

}
