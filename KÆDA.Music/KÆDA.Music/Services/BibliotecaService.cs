using KÆDA.Music.Models;
using System.Collections.ObjectModel;
using TagLibSharp2.Core;
using System.Security.Cryptography;
using System.Text;


namespace KÆDA.Music.Services
{

    public class BibliotecaService
    {
        private readonly HashSet<string> extensionesAudio = new()
        {
            ".mp3",
            ".flac",
            ".wav",
            ".m4a",
            ".aac",
            ".ogg",
            ".wma"
        };

        public ObservableCollection<CarpetaMusical> Carpetas { get; } = new();

        public void AgregarCarpeta(string nombre, string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta))
                return;

            if (!Directory.Exists(ruta))
                return;

            bool existe = Carpetas.Any(c =>
                string.Equals(c.Ruta, ruta, StringComparison.OrdinalIgnoreCase));

            if (existe)
                return;

            Carpetas.Add(new CarpetaMusical
            {
                Nombre = nombre,
                Ruta = ruta
            });
        }

        public void EliminarCarpeta(string ruta)
        {
            var carpeta = Carpetas.FirstOrDefault(c =>
                string.Equals(c.Ruta, ruta, StringComparison.OrdinalIgnoreCase));

            if (carpeta != null)
                Carpetas.Remove(carpeta);
        }

        public async Task<List<Cancion>> ObtenerCancionesAsync()
        {
            var carpetas = Carpetas.ToList();

            return await Task.Run(() =>
            {
                var canciones = new List<Cancion>();
                var rutasRegistradas = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                foreach (var carpeta in carpetas)
                {
                    var archivos = ObtenerArchivos(carpeta.Ruta);

                    foreach (var archivo in archivos)
                    {
                        string extension = Path.GetExtension(archivo);

                        if (!extensionesAudio.Contains(extension))
                            continue;

                        string rutaCompleta = Path.GetFullPath(archivo);

                        if (!rutasRegistradas.Add(rutaCompleta))
                            continue;

                        canciones.Add(LeerMetadatos(rutaCompleta));
                    }
                }

                return canciones;
            });
        }


        private Cancion LeerMetadatos(string ruta)
        {
            var cancion = new Cancion
            {
                Nombre = Path.GetFileNameWithoutExtension(ruta),
                Artista = "Desconocido",
                Album = "Desconocido",
                RutaArchivo = ruta
            };

            try
            {
                var resultado = MediaFile.Read(ruta);

                if (!resultado.IsSuccess)
                    return cancion;

                var tag = resultado.Tag;

                if (tag is not null)
                {
                    if (!string.IsNullOrWhiteSpace(tag.Title))
                        cancion.Nombre = tag.Title;

                    if (!string.IsNullOrWhiteSpace(tag.Artist))
                        cancion.Artista = tag.Artist;

                    if (!string.IsNullOrWhiteSpace(tag.Album))
                        cancion.Album = tag.Album;

                    var portada = tag.Pictures
                        .FirstOrDefault(p =>
                            p.PictureType == PictureType.FrontCover)
                        ?? tag.Pictures.FirstOrDefault();

                    if (portada is not null)
                    {
                        string carpetaPortadas = Path.Combine(
                            FileSystem.CacheDirectory,
                            "Portadas");

                        Directory.CreateDirectory(carpetaPortadas);

                        string identificador = Convert.ToHexString(
                            SHA256.HashData(
                                Encoding.UTF8.GetBytes(ruta)));

                        string extension = portada.MimeType switch
                        {
                            "image/png" => ".png",
                            "image/webp" => ".webp",
                            _ => ".jpg"
                        };

                        string rutaPortada = Path.Combine(
                            carpetaPortadas,
                            identificador + extension);

                        if (!File.Exists(rutaPortada))
                        {
                            File.WriteAllBytes(
                                rutaPortada,
                                portada.PictureData.ToArray());
                        }

                        cancion.RutaPortada = rutaPortada;
                    }
                }
                IMediaFile archivo = (IMediaFile)resultado.File!;

                var propiedades = archivo.AudioProperties;

                if (propiedades is not null)
                {
                    cancion.Duracion = propiedades.Duration;
                }
            }
            catch (Exception)
            {
                // Conservamos los datos básicos si falla la lectura.
            }

            return cancion;
        }


        private List<string> ObtenerArchivos(string ruta)
        {
            var archivos = new List<string>();

            try
            {
                archivos.AddRange(Directory.GetFiles(ruta));
            }
            catch (UnauthorizedAccessException) { }
            catch (DirectoryNotFoundException) { }
            catch (IOException) { }

            try
            {
                var directorios = Directory.GetDirectories(ruta);

                foreach (var directorio in directorios)
                {
                    archivos.AddRange(ObtenerArchivos(directorio));
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (DirectoryNotFoundException) { }
            catch (IOException) { }

            return archivos;
        }
    }

}
