using System;
using System.Collections.Generic;

namespace Cloud2026.Services
{
    [Serializable]
    public sealed class Combatiente
    {
        public string Id;
        public int Vida;
        public int Ataque;
        public int Defensa;
        public int Velocidad;
    }

    [Serializable]
    public sealed class AccionCombate
    {
        public int Turno;
        public string Atacante;
        public string Objetivo;
        public string EquipoObjetivo;
        public int Dano;
        public int VidaRestante;
    }

    [Serializable]
    public sealed class ProgresoCombate
    {
        public int Version;
        public int Ganados;
        public int Perdidos;
        public int Trofeos;
    }

    [Serializable]
    public sealed class ResultadoCombate
    {
        public bool Exito = true;
        public string Mensaje;
        public string PlayerId;
        public string IdRival;
        public string NombreRival;
        public int NivelRival = 1;
        public int Semilla;
        public int Turnos;
        public string Resultado;
        public List<Combatiente> EquipoPropioInicial = new();
        public List<Combatiente> EquipoRivalInicial = new();
        public List<Combatiente> EquipoPropioFinal = new();
        public List<Combatiente> EquipoRivalFinal = new();
        public List<AccionCombate> BattleLog = new();
        public int RecompensaOro;
        public int TrofeosRival;
        public string FechaUtc;
        public bool Repeticion;
        public bool Conflicto;
        public string IdOperacion;
        public int PuestoEnRanking;
        public int ExperienciaCombate;
        public int ExperienciaCuentaGanada;
        public int NivelCuentaAntes;
        public int SubidasNivelCuenta;
        public Cloud2026.Services.PerfilProgresion Perfil;
        public List<Cloud2026.Services.HeroeProgresado> HeroesProgresados = new();
        public List<int> VidaFinalPropio = new();
        public List<Cloud2026.Services.PremioOtorgado> Botin = new();
        public InventarioJugador Inventario;
        public SaldosRespuesta Saldos = new();
        public ProgresoCombate Progreso = new();
    }
}
