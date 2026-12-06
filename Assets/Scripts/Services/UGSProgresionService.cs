using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.CloudSave.Models.Data.Player;
using Unity.Services.Core;
using UnityEngine;
using CloudCodeSdk = Unity.Services.CloudCode.CloudCodeService;
using CloudSaveSdk = Unity.Services.CloudSave.CloudSaveService;

namespace Cloud2026.Services
{
    /// <summary>Lee las claves de progresión protegidas y solicita desbloqueos por id.</summary>
    public sealed class UGSProgresionService : MonoBehaviour
    {
        private const string ModuleName = "Tienda";
        private static readonly HashSet<string> Keys = new() { "perfil", "progreso", "inventario", "saldos" };
        public PerfilProgresion Perfil { get; private set; } = new();
        public ProgresoJugadorDto Progreso { get; private set; } = new();
        public InventarioJugador Inventario { get; private set; } = new();
        public SaldosJugador Saldos { get; private set; } = new();

        public async Task RefrescarAsync(string momento = "")
        {
            EnsureReady();
            var data = await CloudSaveSdk.Instance.Data.Player.LoadAsync(Keys,
                new LoadOptions(new ProtectedReadAccessClassOptions()));
            if (data.TryGetValue("perfil", out var perfil)) Perfil = perfil.Value.GetAs<PerfilProgresion>() ?? new PerfilProgresion();
            if (data.TryGetValue("progreso", out var progreso)) Progreso = progreso.Value.GetAs<ProgresoJugadorDto>() ?? new ProgresoJugadorDto();
            if (data.TryGetValue("inventario", out var inventario)) Inventario = inventario.Value.GetAs<InventarioJugador>() ?? new InventarioJugador();
            if (data.TryGetValue("saldos", out var saldos)) Saldos = saldos.Value.GetAs<SaldosJugador>() ?? new SaldosJugador();
            Inventario.nivelesHeroes ??= new Dictionary<string, int>();
            Inventario.experienciaHeroes ??= new Dictionary<string, int>();
            var nivelGuerrero = Inventario.nivelesHeroes.TryGetValue("HEROE_GUERRERO", out var level) ? level : 1;
            var xpGuerrero = Inventario.experienciaHeroes.TryGetValue("HEROE_GUERRERO", out var xp) ? xp : 0;
            var prefix = string.IsNullOrWhiteSpace(momento) ? "" : momento + " · ";
            Debug.Log($"[Progresion] {prefix}cuenta nivel {Perfil.nivelCuenta} xp {Perfil.experiencia}; guerrero n{nivelGuerrero} xp {xpGuerrero}.");
        }

        public async Task<ResultadoNodo> DesbloquearNodoAsync(string idNodo)
        {
            EnsureReady();
            if (string.IsNullOrWhiteSpace(idNodo)) throw new ArgumentException("Indica el id del nodo.", nameof(idNodo));
            var result = await CloudCodeSdk.Instance.CallModuleEndpointAsync<ResultadoNodo>(ModuleName,
                "DesbloquearNodo", new Dictionary<string, object> { { "idNodo", idNodo.Trim() } });
            if (result?.Exito == true) await RefrescarAsync("DESPUÉS DEL NODO");
            return result;
        }

        private static void EnsureReady()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized || !AuthenticationService.Instance.IsSignedIn)
                throw new InvalidOperationException("Inicia sesión antes de consultar o modificar la progresión.");
        }
    }
}
