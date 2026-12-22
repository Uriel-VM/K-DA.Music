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

}