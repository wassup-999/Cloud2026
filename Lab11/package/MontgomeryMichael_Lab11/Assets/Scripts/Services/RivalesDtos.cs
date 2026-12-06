using System;
using System.Collections.Generic;

namespace Cloud2026.Services
{
    [Serializable]
    public sealed class DefensaPublica
    {
        public string nombre;
        public int nivelCuenta;
        public int trofeos;
        public List<string> equipo = new();
        public string actualizadaUtc;
    }

    [Serializable]
    public sealed class RivalEncontrado
    {
        public string playerId;
        public int nivel;
        public DefensaPublica defensa;
    }

    [Serializable]
    public sealed class ResultadoBusquedaRival
    {
        public bool hubo;
        public string mensaje;
        public int nivelSolicitante;
        public int nivelMinimo;
        public int nivelMaximo;
        public List<RivalEncontrado> candidatos = new();
        public int consultas;
        public int lecturasConsumidas;
    }
}
