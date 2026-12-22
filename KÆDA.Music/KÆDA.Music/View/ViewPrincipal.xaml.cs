using KÆDA.Music.Services;
using KÆDA.Music.ViewModels;

namespace KÆDA.Music.View;

public partial class ViewPrincipal : ContentPage
{

    public ViewPrincipal(MainViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;

        Loaded += async (sender, args) =>
        {
            await viewModel.ActualizarBibliotecaAsync();
        };
    }

    //Metodos para la funcionalidad de la barra de progreso
    private void BarraProgreso_DragStarted(
    object sender, EventArgs e)
    {
        if (BindingContext is MainViewModel vm)
            vm.IniciarBusqueda();
    }

    private void BarraProgreso_DragCompleted(
        object sender, EventArgs e)
    {
        if (BindingContext is MainViewModel vm &&
            sender is Slider slider)
        {
            vm.FinalizarBusqueda(slider.Value);
        }
    }

    //
}