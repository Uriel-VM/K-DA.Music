using KÆDA.Music.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace KÆDA.Music.Services
{

    public class ColaReproduccionService
    {

        public ObservableCollection<ElementoCola> Cola { get; } = new();

        public void Agregar(Cancion cancion)
        {
            if (cancion is null)
                return;

            Cola.Add(new ElementoCola
            {
                Cancion = cancion,
                Posicion = Cola.Count + 1
            });
        }

        public void Eliminar(ElementoCola elemento)
        {
            if (elemento is null)
                return;

            Cola.Remove(elemento);
            ActualizarPosiciones();
        }

        public void Limpiar()
        {
            Cola.Clear();
        }

        private void ActualizarPosiciones()
        {
            for (int i = 0; i < Cola.Count; i++)
            {
                Cola[i].Posicion = i + 1;
            }
        }

        public Cancion? ObtenerSiguiente()
        {
            if (Cola.Count == 0)
                return null;

            Cancion siguiente = Cola[0].Cancion;

            Cola.RemoveAt(0);

            ActualizarPosiciones();

            return siguiente;
        }

    }

}
