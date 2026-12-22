using Plugin.Maui.Audio;
using System;
using System.Collections.Generic;
using System.Text;

namespace KÆDA.Music.Services
{

    public class ReproductorService
    {
        private readonly IAudioManager audioManager;
        private IAudioPlayer? reproductor;

        public ReproductorService(IAudioManager audioManager)
        {
            this.audioManager = audioManager;
        }

        public bool EstaReproduciendo =>
            reproductor?.IsPlaying ?? false;

        public double Duracion =>
            reproductor?.Duration ?? 0;

        public double Posicion =>
            reproductor?.CurrentPosition ?? 0;

        public async Task ReproducirAsync(string ruta)
        {
            if (!File.Exists(ruta))
                throw new FileNotFoundException(
                    "No se encontró el archivo de audio.", ruta);

            Detener();

            reproductor =
                await audioManager.CreatePlayerFromFileAsync(ruta);

            reproductor.Play();
        }

        public void Pausar()
        {
            reproductor?.Pause();
        }

        public void Reanudar()
        {
            reproductor?.Play();
        }

        public void Buscar(double posicion)
        {
            if (reproductor is null)
                return;

            reproductor.Seek(posicion);
        }

        public void Detener()
        {
            if (reproductor is null)
                return;

            reproductor.Stop();
            reproductor.Dispose();
            reproductor = null;
        }

      }

    }
