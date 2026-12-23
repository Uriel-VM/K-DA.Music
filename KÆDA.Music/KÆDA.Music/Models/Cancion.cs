using System;
using System.Collections.Generic;
using System.Text;

namespace KÆDA.Music.Models
{

    public class Cancion
    {
        public string Nombre { get; set; } = string.Empty;

        public string Artista { get; set; } = string.Empty;
        public string Album { get; set; } = string.Empty;

        public string RutaArchivo { get; set; } = string.Empty;

        public string? RutaPortada { get; set; }

        public TimeSpan Duracion { get; set; }

        public List<string> RutasAlternativas { get; set; } = new();
    }

}
