using System;
using System.Collections.Generic;
using System.Linq;
using Cloud2026.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Services.Authentication;

namespace Cloud2026.UI
{
    public sealed class UGSCombatePanel : MonoBehaviour
    {
        [SerializeField] private UGSCombateService combateService;
        [SerializeField] private UGSEconomiaService economiaService;
        [SerializeField] private TMP_InputField teamInput;
        [SerializeField] private TMP_InputField rivalInput;
        [SerializeField] private TMP_Text stateText;
        [SerializeField] private TMP_Text logText;
        [SerializeField] private Button fightButton;
        [SerializeField] private Button repeatButton;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject mainMenuRoot;
        private bool busy;

        private void OnEnable()
        {
            if (combateService == null) combateService = FindFirstObjectByType<UGSCombateService>();
            if (economiaService == null) economiaService = FindFirstObjectByType<UGSEconomiaService>();
            if (combateService != null)
            {
                combateService.AccionReproducida -= OnAction;
                combateService.AccionReproducida += OnAction;
                combateService.CombateTerminado -= OnFinished;
                combateService.CombateTerminado += OnFinished;
            }
            if (teamInput != null && string.IsNullOrWhiteSpace(teamInput.text))
                teamInput.text = "HEROE_GUERRERO";
            if (rivalInput != null && string.IsNullOrWhiteSpace(rivalInput.text)) rivalInput.text = "bandidos";
            if (logText != null) logText.text = "El servidor crea la semilla y calcula cada acción.";
            SetState("Elige héroes que ya posees y un id de rivales_npc.");
        }

        private void OnDisable()
        {
            if (combateService == null) return;
            combateService.AccionReproducida -= OnAction;
            combateService.CombateTerminado -= OnFinished;
        }

        public async void Resolver()
        {
            if (busy || combateService == null) return;
            var team = (teamInput?.text ?? string.Empty).Split(',')
                .Select(id => id.Trim()).Where(id => id.Length > 0).ToList();
            var rival = (rivalInput?.text ?? string.Empty).Trim();
            busy = true;
            SetButtons(false);
            if (logText != null) logText.text = string.Empty;
            SetState("El servidor valida posesión y estadísticas; después enviará el battle log.");
            try
            {
                var result = await combateService.PelearAsync(team, rival);
                if (result != null) SetState($"Combate {result.Resultado}; semilla {result.Semilla}; premio {result.RecompensaOro} ORO.");
            }
            catch (Exception exception)
            {
                SetState("Combate rechazado: " + exception.Message);
                Debug.LogWarning("[Combate] " + exception.Message);
            }
            finally { busy = false; SetButtons(true); }
        }

        public async void Repetir()
        {
            if (busy || combateService == null) return;
            busy = true;
            SetButtons(false);
            if (logText != null) logText.text = string.Empty;
            SetState("Reproduciendo otra vez el último combate con la misma semilla.");
            try
            {
                var result = await combateService.RepetirAsync();
                if (result != null) SetState($"Repetición {(result.Repeticion ? "idéntica" : "no marcada")}; no se vuelve a premiar.");
            }
            catch (Exception exception) { SetState("No se pudo repetir: " + exception.Message); }
            finally { busy = false; SetButtons(true); }
        }

        public void Volver()
        {
            gameObject.SetActive(false);
            if (mainMenuRoot != null) mainMenuRoot.SetActive(true);
        }

        private void OnAction(AccionCombate action)
        {
            if (logText == null) return;
            logText.text += $"T{action.Turno}: {action.Atacante} → {action.Objetivo}, daño {action.Dano}, vida {action.VidaRestante}\n";
        }

        private void OnFinished(ResultadoCombate result)
        {
            if (stateText != null) stateText.text = $"{result.Resultado.ToUpperInvariant()} · {result.Turnos} turnos · semilla {result.Semilla} · premio {result.RecompensaOro} ORO";
            if (result.Saldos?.Monedas != null)
            {
                var gold = result.Saldos.Monedas.FirstOrDefault(currency => currency.Id == "ORO");
                if (gold != null && economiaService != null) Debug.Log($"[Combate] Saldo ORO del resultado: {gold.Cantidad}.");
            }
        }

        private void SetState(string text) { if (stateText != null) stateText.text = text; }
        private void SetButtons(bool enabled)
        {
            if (fightButton != null) fightButton.interactable = enabled;
            if (repeatButton != null) repeatButton.interactable = enabled;
        }
    }
}
