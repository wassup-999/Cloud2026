using System;
using System.Collections.Generic;
using Unity.Services.Analytics;
using UnityEngine;

namespace Cloud2026.Services
{
    public static class Eventos
    {
        public const string JuegoIniciado = "juego_iniciado";
        public const string TutorialCompletado = "tutorial_completado";
        public const string PrimerCombateIniciado = "primer_combate_iniciado";
        public const string CombateIniciado = "combate_iniciado";
        public const string CombateGanado = "combate_ganado";
        public const string CombatePerdido = "combate_perdido";
        public const string TiendaAbierta = "tienda_abierta";
        public const string PersonajeComprado = "personaje_comprado";
        public const string CompraFallidaSinFondos = "compra_fallida_sin_fondos";
    }

    /// <summary>Analytics no recolecta hasta que una persona acepta el consentimiento en la interfaz.</summary>
    public static class Telemetria
    {
        private static bool _aceptado;
        public static string PrivacyUrl => AnalyticsService.Instance.PrivacyUrl;
        public static bool Aceptado => _aceptado;
        public static void IniciarSiAceptado()
        {
            if (!_aceptado && PlayerPrefs.GetInt("dvsc.analytics.consent.v1", 0) == 1) IniciarRecoleccion();
        }

        public static void IniciarRecoleccion()
        {
            // Analytics SDK 6.3.0 in this project no expone el wrapper EndUserConsent;
            // habilitamos la recolección únicamente tras el consentimiento del jugador.
            AnalyticsService.Instance.StartDataCollection();
            _aceptado = true;
            Debug.Log("[DVSC] consentimiento de analítica aceptado; recolección iniciada.");
            Registrar(Eventos.JuegoIniciado);
        }

        public static void Registrar(string nombre, Dictionary<string, object> parametros = null)
        {
            if (!_aceptado || string.IsNullOrWhiteSpace(nombre)) return;
            try
            {
                var evento = new CustomEvent(nombre);
                if (parametros != null)
                    foreach (var parametro in parametros) evento[parametro.Key] = parametro.Value;
                AnalyticsService.Instance.RecordEvent(evento);
                var printable = parametros == null ? "" : " " + string.Join(", ", parametros);
                Debug.Log($"[DVSC] evento registrado: {nombre}{printable}");
            }
            catch (Exception exception) { Debug.LogWarning($"[DVSC] evento no enviado ({exception.GetType().Name})."); }
        }

        public static void RegistrarCombate(bool victoria, string heroe, int nivelRival, int turnos) => Registrar(
            victoria ? Eventos.CombateGanado : Eventos.CombatePerdido,
            new Dictionary<string, object> { ["heroe"] = heroe, ["nivel_rival"] = nivelRival, ["turnos"] = turnos });

        public static void RegistrarTutorialCompletado(float segundos) => Registrar(
            Eventos.TutorialCompletado,
            new Dictionary<string, object> { ["segundos"] = Math.Max(0, (int)Math.Ceiling(segundos)) });

        public static void Enviar()
        {
            if (_aceptado) AnalyticsService.Instance.Flush();
        }
    }

    public sealed class ConsentimientoAnalyticsUI : MonoBehaviour
    {
        private const string ConsentKey = "dvsc.analytics.consent.v1";
        public void Aceptar()
        {
            PlayerPrefs.SetInt(ConsentKey, 1); PlayerPrefs.Save();
            Telemetria.IniciarRecoleccion();
        }
        public void VerPolitica()
        {
            var url = Telemetria.PrivacyUrl;
            Debug.Log("[DVSC] política de privacidad de Analytics: " + url);
            if (!string.IsNullOrWhiteSpace(url)) Application.OpenURL(url);
        }
        public void IniciarSiAceptado()
        {
            if (PlayerPrefs.GetInt(ConsentKey, 0) == 1) Telemetria.IniciarRecoleccion();
        }
    }
}
