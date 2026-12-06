using System;
using System.Collections.Generic;

namespace Cloud2026.Services
{
    [Serializable] public sealed class PerfilProgresion
    {
        public int version = 1;
        public int nivelCuenta = 1;
        public int experiencia;
    }

    [Serializable] public sealed class HeroeProgresado
    {
        public string id;
        public int nivelAntes;
        public int nivel;
        public int experiencia;
        public int experienciaGanada;
        public int subidas;
    }

    [Serializable] public sealed class PremioOtorgado
    {
        public string id;
        public string tipo;
        public int cantidad;
    }

    [Serializable] public sealed class ProgresoJugadorDto
    {
        public int version = 1;
        public int ganados;
        public int perdidos;
        public int trofeos;
        public List<string> desbloqueos = new();
    }

    [Serializable] public sealed class ResultadoNodo
    {
        public bool Exito;
        public string Mensaje;
        public string IdNodo;
        public SaldosJugador Saldos;
        public ProgresoJugadorDto Progreso;
    }
}
