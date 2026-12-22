using KÆDA.Music.Models;
using KÆDA.Music.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace KÆDA.Music.ViewModels
{

    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private Cancion? cancionSeleccionada;
        private readonly BibliotecaService bibliotecaService;
        private readonly SelectorCarpetaService selectorCarpetaService;

        public ObservableCollection<Cancion> Canciones { get; } = new();
        public ObservableCollection<CarpetaMusical> Carpetas { get; } = new();

        public ICommand AgregarCarpetaCommand { get; }

        public MainViewModel(
            BibliotecaService bibliotecaService,
            SelectorCarpetaService selectorCarpetaService)
        {
            this.bibliotecaService = bibliotecaService;
            this.selectorCarpetaService = selectorCarpetaService;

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

        public int CantidadCanciones => Canciones.Count;
    }

}
