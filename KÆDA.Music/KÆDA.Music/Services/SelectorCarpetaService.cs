using CommunityToolkit.Maui.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace KÆDA.Music.Services
{

    public class SelectorCarpetaService
    {
        public async Task<string?> SeleccionarCarpetaAsync()
        {
            var resultado = await FolderPicker.Default.PickAsync();

            if (resultado.IsSuccessful)
                return resultado.Folder.Path;

            return null;
        }
    }

}
