using System;
using System.Collections.Generic;
using System.Linq;
using Cloud2026.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cloud2026.UI
{
    /// <summary>Permite probar perfiles anónimos, publicación pública, búsqueda y combate PvP.</summary>
    public sealed class UGSRivalesPanel : MonoBehaviour
    {
        [SerializeField] private UGSRivalesService rivalesService;
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_InputField teamInput;
        [SerializeField] private TMP_InputField levelInput;
        [SerializeField] private TMP_InputField rivalIdInput;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text resultsText;
        [SerializeField] private Button publishButton;
        [SerializeField] private Button searchButton;
        [SerializeField] private Button readButton;
        [SerializeField] private Button writeProbeButton;
        [SerializeField] private Button attackButton;
        [SerializeField] private GameObject mainMenuRoot;
        private bool busy;
        private readonly List<string> searchHistory = new();

        private void OnEnable()
        {
            if (rivalesService == null) rivalesService = FindFirstObjectByType<UGSRivalesService>();
            if (nameInput != null && string.IsNullOrWhiteSpace(nameInput.text)) nameInput.text = "Defensa";
            if (teamInput != null && string.IsNullOrWhiteSpace(teamInput.text)) teamInput.text = "HEROE_GUERRERO";
            if (levelInput != null && string.IsNullOrWhiteSpace(levelInput.text)) levelInput.text = "20";
            SetStatus("Perfil público: defensa y nivel se guardan juntos.");
        }

        public async void PerfilA() => await SwitchProfile("A");
        public async void PerfilB() => await SwitchProfile("B");
        public async void PerfilC() => await SwitchProfile("C");

        public async void Publicar()
        {
            if (!Begin()) return;
            try
            {
                await rivalesService.PublicarDefensaAsync(Name(), Team(allowEmpty: true), Level());
                SetStatus($"Defensa y nivel publicados en Public para {rivalesService.CurrentPlayerId}.");
            }
            catch (Exception exception) { SetStatus("No se pudo publicar: " + exception.Message); }
            finally { End(); }
        }

        public async void Buscar()
        {
            if (!Begin()) return;
            try
            {
                var result = await rivalesService.BuscarRivalAsync();
                if (result == null) throw new InvalidOperationException("BuscarRival no devolvió respuesta.");
                if (result.candidatos != null && result.candidatos.Count > 0 && rivalIdInput != null)
                    rivalIdInput.text = result.candidatos[0].playerId;
                else if (!result.hubo && rivalIdInput != null)
                    rivalIdInput.text = "bandidos";
                var status = result.mensaje;
                if (!result.hubo) status += " Se ofrece el rival de práctica bandidos.";
                SetStatus(status);
                searchHistory.Add($"Nivel {result.nivelSolicitante}, {result.nivelMinimo}–{result.nivelMaximo}, " +
                                  $"{result.candidatos?.Count ?? 0} candidatos, {result.consultas} consultas, " +
                                  $"{result.lecturasConsumidas} lecturas.");
                if (resultsText != null) resultsText.text = $"Hubo: {result.hubo}\n" +
                    $"Nivel: {result.nivelSolicitante}, franja {result.nivelMinimo}–{result.nivelMaximo}\n" +
                    $"Consultas: {result.consultas}, lecturas consumidas: {result.lecturasConsumidas}\n" +
                    string.Join("\n", (result.candidatos ?? new List<RivalEncontrado>())
                        .Select(item => $"{item.defensa?.nombre} · Nivel {item.nivel} · {item.playerId} · {item.defensa?.equipo?.Count ?? 0} héroes")) +
                    "\n\nHistorial de búsquedas:\n" + string.Join("\n", searchHistory);
            }
            catch (Exception exception) { SetStatus("Falló BuscarRival: " + exception.Message); }
            finally { End(); }
        }

        public async void Leer()
        {
            if (!Begin()) return;
            try
            {
                var defense = await rivalesService.LeerDefensaDeAsync(RivalId());
                if (defense == null) { SetStatus("La cuenta elegida no publicó defensa."); return; }
                SetStatus($"Defensa pública de {RivalId()}: {defense.nombre}, nivel {defense.nivelCuenta}.");
                if (resultsText != null) resultsText.text =
                    $"Héroes declarados: {string.Join(", ", defense.equipo ?? new List<string>())}\n" +
                    $"Actualizada (UTC): {defense.actualizadaUtc}";
            }
            catch (Exception exception) { SetStatus("No se pudo leer la defensa pública: " + exception.Message); }
            finally { End(); }
        }

        public async void ProbarEscrituraAjena()
        {
            if (!Begin()) return;
            try
            {
                var response = await rivalesService.ProbarEscrituraAjenaAsync(RivalId());
                SetStatus("Sonda de escritura ajena: " + response);
            }
            catch (Exception exception) { SetStatus("La sonda no se pudo ejecutar: " + exception.Message); }
            finally { End(); }
        }

        public async void Atacar()
        {
            if (!Begin()) return;
            try
            {
                var result = await rivalesService.AtacarAsync(Team(), RivalId());
                if (result == null) throw new InvalidOperationException("ResolverCombate no devolvió respuesta.");
                SetStatus(result.Exito
                    ? $"Combate PvP {result.Resultado}; premio {result.RecompensaOro} ORO."
                    : result.Mensaje);
                if (resultsText != null) resultsText.text = result.Exito
                    ? $"Rival: {result.NombreRival}\nTurnos: {result.Turnos}\nAcciones: {result.BattleLog?.Count ?? 0}\nSemilla: {result.Semilla}"
                    : result.Mensaje;
            }
            catch (Exception exception) { SetStatus("No se pudo resolver el combate: " + exception.Message); }
            finally { End(); }
        }

        public void Volver()
        {
            gameObject.SetActive(false);
            if (mainMenuRoot != null) mainMenuRoot.SetActive(true);
        }

        private async System.Threading.Tasks.Task SwitchProfile(string profile)
        {
            if (!Begin()) return;
            try
            {
                var playerId = await rivalesService.CambiarPerfilAnonimoAsync(profile);
                SetStatus($"Perfil de prueba {profile} activo. PlayerId: {playerId}");
            }
            catch (Exception exception) { SetStatus($"No se pudo cambiar al perfil {profile}: " + exception.Message); }
            finally { End(); }
        }

        private bool Begin()
        {
            if (busy) return false;
            if (rivalesService == null) { SetStatus("No se encontró UGSRivalesService."); return false; }
            busy = true;
            SetButtons(false);
            return true;
        }

        private void End() { busy = false; SetButtons(true); }
        private string Name() => nameInput == null ? "Defensa" : nameInput.text.Trim();
        private string RivalId() => rivalIdInput == null ? string.Empty : rivalIdInput.text.Trim();
        private int Level() => int.TryParse(levelInput?.text, out var value) ? value : 0;
        private List<string> Team(bool allowEmpty = false) => (teamInput?.text ?? string.Empty).Split(',')
            .Select(id => id.Trim()).Where(id => id.Length > 0).ToList();
        private void SetStatus(string message) { if (statusText != null) statusText.text = message; }
        private void SetButtons(bool enabled)
        {
            if (publishButton != null) publishButton.interactable = enabled;
            if (searchButton != null) searchButton.interactable = enabled;
            if (readButton != null) readButton.interactable = enabled;
            if (writeProbeButton != null) writeProbeButton.interactable = enabled;
            if (attackButton != null) attackButton.interactable = enabled;
        }
    }
}
