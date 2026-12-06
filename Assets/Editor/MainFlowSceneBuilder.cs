using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;
using Cloud2026.Core;
using Cloud2026.Services;
using Cloud2026.UI;

namespace Cloud2026.EditorTools
{
    /// <summary>
    /// Genera la escena que unifica login y Partida en un único flujo.
    ///
    /// Reutiliza AnonymousLoginUI + AccountUI para no duplicar el login que ya trae
    /// TurnMatchPanel: aquí solo se instancian sus pantallas Lobby y Match. PartidaRoot
    /// arranca inactivo y se activa a través del gameplayRoot de AnonymousLoginUI, así
    /// que "Jugar" es simplemente el botón que ya sabía mostrar un gameplayRoot.
    ///
    /// SampleScene.unity y TurnMatch.unity no se tocan: siguen siendo el PoC de cada
    /// pieza por separado.
    /// </summary>
    public static class MainFlowSceneBuilder
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string ScenePath = ScenesFolder + "/MainFlow.unity";
        private const float PanelWidth = 860f;
        private static bool _forceRebuild;

        [MenuItem("Cloud2026/Crear escena Flujo principal")]
        public static void CreateMainFlowScene()
        {
            // En batch mode (regenerar por CLI) EditorUtility.DisplayDialog no puede
            // mostrar nada y Unity registra un warning; hay que saltarse la
            // confirmación en ese caso, no interpretarla como "cancelar".
            if (!_forceRebuild && System.IO.File.Exists(ScenePath) && !Application.isBatchMode &&
                !EditorUtility.DisplayDialog(
                    "Sobrescribir escena",
                    "Ya existe " + ScenePath + ". ¿Quieres reemplazarla?",
                    "Reemplazar", "Cancelar"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            BuildBootstrap();
            var canvas = UiFactory.CreateCanvas();
            BuildEventSystem();
            BuildUi(canvas.transform);

            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings();

            Debug.Log("[MainFlowSceneBuilder] Escena creada en " + ScenePath +
                      ". Despliega los módulos Cloud Code y valida las llaves de Remote Config y Cloud Save antes de probar las funciones.");
        }

        [MenuItem("Cloud2026/Actualizar escena Flujo principal")]
        public static void RebuildMainFlowScene()
        {
            _forceRebuild = true;
            try { CreateMainFlowScene(); }
            finally { _forceRebuild = false; }
        }

        /// <summary>
        /// El login es explícito a propósito: el flujo que se enseña empieza en la
        /// pantalla de Login, no con una sesión ya abierta.
        /// </summary>
        private static void BuildBootstrap()
        {
            var go = new GameObject("GameBootstrap",
                typeof(UGSAuthService),
                typeof(UGSCloudCodeService),
                typeof(UGSTurnMatchService),
                typeof(UGSCloudSaveService),
                typeof(UGSRemoteConfigService),
                typeof(UGSEconomiaService),
                typeof(UGSCombateService),
                typeof(UGSProgresionService),
                typeof(UGSRivalesService),
                typeof(UGSRankingService),
                typeof(EventoLiveOps),
                typeof(GameBootstrap));

            var serialized = new SerializedObject(go.GetComponent<GameBootstrap>());
            UiFactory.Wire(serialized, "authService", go.GetComponent<UGSAuthService>());
            UiFactory.Wire(serialized, "cloudCodeService", go.GetComponent<UGSCloudCodeService>());
            UiFactory.Wire(serialized, "turnMatchService", go.GetComponent<UGSTurnMatchService>());
            UiFactory.Wire(serialized, "cloudSaveService", go.GetComponent<UGSCloudSaveService>());
            UiFactory.Wire(serialized, "economiaService", go.GetComponent<UGSEconomiaService>());
            UiFactory.Wire(serialized, "remoteConfigService", go.GetComponent<UGSRemoteConfigService>());
            UiFactory.Wire(serialized, "eventoLiveOps", go.GetComponent<EventoLiveOps>());
            serialized.FindProperty("autoLoginAnonymous").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static void BuildUi(Transform canvasTransform)
        {
            var resources = UiFactory.Resources();

            // Partida y Perfil se construyen primero para poder pasar sus GameObject
            // al login (gameplayRoot de "Jugar", destino de "Ver perfil"); se
            // desactivan al final, cuando ya no hace falta que estén activos para
            // que SerializedObject pueda escribir en ellos.
            var partidaRoot = BuildPartidaRoot(canvasTransform, resources);
            var perfilRoot = BuildPerfilRoot(canvasTransform, resources);
            var tiendaRoot = BuildTiendaRoot(canvasTransform, resources);
            var combateRoot = BuildCombateRoot(canvasTransform, resources);
            var rivalesRoot = BuildRivalesRoot(canvasTransform, resources);
            var rankingRoot = BuildRankingRoot(canvasTransform, resources);
            var loginRoot = BuildLoginRoot(canvasTransform, resources, partidaRoot, perfilRoot, tiendaRoot, combateRoot, rivalesRoot, rankingRoot);

            var storeSerialized = new SerializedObject(tiendaRoot.GetComponent<UGSTiendaPanel>());
            UiFactory.Wire(storeSerialized, "mainMenuRoot", loginRoot);
            storeSerialized.ApplyModifiedPropertiesWithoutUndo();

            var combatSerialized = new SerializedObject(combateRoot.GetComponent<UGSCombatePanel>());
            UiFactory.Wire(combatSerialized, "mainMenuRoot", loginRoot);
            combatSerialized.ApplyModifiedPropertiesWithoutUndo();

            var rivalsSerialized = new SerializedObject(rivalesRoot.GetComponent<UGSRivalesPanel>());
            UiFactory.Wire(rivalsSerialized, "mainMenuRoot", loginRoot);
            UiFactory.Wire(rivalsSerialized, "rivalesService", Object.FindFirstObjectByType<UGSRivalesService>());
            rivalsSerialized.ApplyModifiedPropertiesWithoutUndo();

            var rankingSerialized = new SerializedObject(rankingRoot.GetComponent<UGSRankingPanel>());
            UiFactory.Wire(rankingSerialized, "mainMenuRoot", loginRoot);
            UiFactory.Wire(rankingSerialized, "rankingService", Object.FindFirstObjectByType<UGSRankingService>());
            rankingSerialized.ApplyModifiedPropertiesWithoutUndo();

            var turnMatchPanel = partidaRoot.GetComponent<TurnMatchPanel>();
            var partidaSerialized = new SerializedObject(turnMatchPanel);
            UiFactory.Wire(partidaSerialized, "mainMenuRoot", loginRoot);
            UiFactory.Wire(partidaSerialized, "partidaRoot", partidaRoot);
            partidaSerialized.ApplyModifiedPropertiesWithoutUndo();

            var profilePanel = perfilRoot.GetComponent<PlayerProfilePanel>();
            var perfilSerialized = new SerializedObject(profilePanel);
            UiFactory.Wire(perfilSerialized, "mainMenuRoot", loginRoot);
            UiFactory.Wire(perfilSerialized, "perfilRoot", perfilRoot);
            perfilSerialized.ApplyModifiedPropertiesWithoutUndo();

            partidaRoot.SetActive(false);
            perfilRoot.SetActive(false);
            tiendaRoot.SetActive(false);
            combateRoot.SetActive(false);
            rivalesRoot.SetActive(false);
            rankingRoot.SetActive(false);
        }

        // --- Login + Menú principal -----------------------------------------

        private static GameObject BuildLoginRoot(
            Transform parent, TMP_DefaultControls.Resources resources, GameObject partidaRoot, GameObject perfilRoot,
            GameObject tiendaRoot, GameObject combateRoot, GameObject rivalesRoot, GameObject rankingRoot)
        {
            var root = UiFactory.CreatePanel(parent, "LoginRoot", PanelWidth, withBackground: true);

            UiFactory.CreateText(root.transform, resources, "Title", "Cloud2026", 40f, 56f, Color.white);

            var loggedOut = BuildLoggedOutPanel(root.transform, resources,
                out var loginAnonymousButton, out var usernameInput, out var passwordInput,
                out var signUpButton, out var signInButton, out var signInWithUnityButton);

            var loggedIn = BuildLoggedInPanel(root.transform, resources,
                out var playerIdText, out var accountStateText, out var linkGroup,
                out var linkUsernameInput, out var linkPasswordInput, out var linkButton, out var linkWithUnityButton,
                out var playButton, out var viewProfileButton, out var storeButton,
                out var signOutButton, out var newGuestButton, out var combatButton, out var rivalsButton, out var rankingButton);

            var analyticsConsent = root.AddComponent<ConsentimientoAnalyticsUI>();
            var acceptAnalytics = UiFactory.CreateButton(loggedIn.transform, resources, "AnalyticsConsentButton", "Aceptar analítica opcional", 48f, 20f);
            var privacyButton = UiFactory.CreateButton(loggedIn.transform, resources, "AnalyticsPrivacyButton", "Ver política de privacidad", 48f, 20f);
            UnityEventTools.AddPersistentListener(acceptAnalytics.onClick, analyticsConsent.Aceptar);
            UnityEventTools.AddPersistentListener(privacyButton.onClick, analyticsConsent.VerPolitica);

            // "Ver perfil" no pasa por AnonymousLoginUI (que sólo conoce UN
            // gameplayRoot, el de "Jugar"): se engancha aquí como listener
            // persistente, igual que si se arrastraran los GameObject a mano en
            // el Inspector.
            UnityEventTools.AddBoolPersistentListener(viewProfileButton.onClick, root.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(viewProfileButton.onClick, perfilRoot.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(storeButton.onClick, root.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(storeButton.onClick, tiendaRoot.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(combatButton.onClick, root.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(combatButton.onClick, combateRoot.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(rivalsButton.onClick, root.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(rivalsButton.onClick, rivalesRoot.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(rankingButton.onClick, root.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(rankingButton.onClick, rankingRoot.SetActive, true);

            // Compartidos entre AnonymousLoginUI y AccountUI: una sola línea de
            // estado y un solo spinner para toda el área de login, no una por
            // componente. Viven fuera de los dos paneles para no desaparecer al
            // cambiar entre ellos.
            var statusText = UiFactory.CreateText(root.transform, resources, "StatusText", "", 22f, 40f, Color.white);
            var loadingIndicator = BuildLoadingIndicator(root.transform);

            var anonymousLogin = root.AddComponent<AnonymousLoginUI>();
            var anonymousSerialized = new SerializedObject(anonymousLogin);
            UiFactory.Wire(anonymousSerialized, "loggedOutPanel", loggedOut);
            UiFactory.Wire(anonymousSerialized, "loggedInPanel", loggedIn);
            UiFactory.Wire(anonymousSerialized, "loginAnonymousButton", loginAnonymousButton);
            UiFactory.Wire(anonymousSerialized, "signOutButton", signOutButton);
            UiFactory.Wire(anonymousSerialized, "newGuestButton", newGuestButton);
            UiFactory.Wire(anonymousSerialized, "playButton", playButton);
            UiFactory.Wire(anonymousSerialized, "statusText", statusText);
            UiFactory.Wire(anonymousSerialized, "playerIdText", playerIdText);
            UiFactory.Wire(anonymousSerialized, "loadingIndicator", loadingIndicator);
            UiFactory.Wire(anonymousSerialized, "gameplayRoot", partidaRoot);
            anonymousSerialized.FindProperty("hideOnPlay").boolValue = true;
            anonymousSerialized.ApplyModifiedPropertiesWithoutUndo();

            var account = root.AddComponent<AccountUI>();
            var accountSerialized = new SerializedObject(account);
            UiFactory.Wire(accountSerialized, "usernameInput", usernameInput);
            UiFactory.Wire(accountSerialized, "passwordInput", passwordInput);
            UiFactory.Wire(accountSerialized, "signUpButton", signUpButton);
            UiFactory.Wire(accountSerialized, "signInButton", signInButton);
            UiFactory.Wire(accountSerialized, "linkGroup", linkGroup);
            UiFactory.Wire(accountSerialized, "linkUsernameInput", linkUsernameInput);
            UiFactory.Wire(accountSerialized, "linkPasswordInput", linkPasswordInput);
            UiFactory.Wire(accountSerialized, "linkButton", linkButton);
            UiFactory.Wire(accountSerialized, "linkWithUnityButton", linkWithUnityButton);
            UiFactory.Wire(accountSerialized, "accountStateText", accountStateText);
            UiFactory.Wire(accountSerialized, "statusText", statusText);
            UiFactory.Wire(accountSerialized, "loadingIndicator", loadingIndicator);
            UiFactory.Wire(accountSerialized, "signInWithUnityButton", signInWithUnityButton);
            accountSerialized.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static GameObject BuildLoggedOutPanel(
            Transform parent, TMP_DefaultControls.Resources resources,
            out UnityEngine.UI.Button loginAnonymousButton,
            out TMP_InputField usernameInput, out TMP_InputField passwordInput,
            out UnityEngine.UI.Button signUpButton, out UnityEngine.UI.Button signInButton,
            out UnityEngine.UI.Button signInWithUnityButton)
        {
            var panel = UiFactory.CreatePanel(parent, "LoggedOutPanel", PanelWidth - 40f, withBackground: false);

            loginAnonymousButton = UiFactory.CreateButton(panel.transform, resources,
                "LoginAnonymousButton", "Entrar como invitado");

            UiFactory.CreateText(panel.transform, resources, "SeparatorText",
                "— o accede con tu cuenta —", 20f, 34f, UiFactory.SubtleText);

            usernameInput = UiFactory.CreateInputField(panel.transform, resources, "UsernameInput", "Usuario");
            passwordInput = UiFactory.CreateInputField(panel.transform, resources, "PasswordInput", "Contraseña");
            passwordInput.contentType = TMP_InputField.ContentType.Password;

            signUpButton = UiFactory.CreateButton(panel.transform, resources, "SignUpButton", "Crear cuenta");
            signInButton = UiFactory.CreateButton(panel.transform, resources, "SignInButton", "Iniciar sesión");

            UiFactory.CreateText(panel.transform, resources, "SeparatorUnityText",
                "— o con tu cuenta de Unity —", 20f, 34f, UiFactory.SubtleText);

            signInWithUnityButton = UiFactory.CreateButton(panel.transform, resources,
                "SignInWithUnityButton", "Iniciar sesión con Unity");

            return panel;
        }

        private static GameObject BuildLoggedInPanel(
            Transform parent, TMP_DefaultControls.Resources resources,
            out TextMeshProUGUI playerIdText, out TextMeshProUGUI accountStateText,
            out GameObject linkGroup, out TMP_InputField linkUsernameInput,
            out TMP_InputField linkPasswordInput, out UnityEngine.UI.Button linkButton,
            out UnityEngine.UI.Button linkWithUnityButton,
            out UnityEngine.UI.Button playButton, out UnityEngine.UI.Button viewProfileButton,
            out UnityEngine.UI.Button storeButton,
            out UnityEngine.UI.Button signOutButton, out UnityEngine.UI.Button newGuestButton,
            out UnityEngine.UI.Button combatButton, out UnityEngine.UI.Button rivalsButton,
            out UnityEngine.UI.Button rankingButton)
        {
            var panel = UiFactory.CreatePanel(parent, "LoggedInPanel", PanelWidth - 40f, withBackground: false);

            UiFactory.CreateText(panel.transform, resources, "MenuTitle", "Menú principal", 30f, 44f, Color.white);
            playerIdText = UiFactory.CreateText(panel.transform, resources, "PlayerIdText", "", 20f, 32f, UiFactory.SubtleText);
            accountStateText = UiFactory.CreateText(panel.transform, resources, "AccountStateText", "", 22f, 40f, Color.white);

            linkGroup = BuildLinkGroup(panel.transform, resources, out linkUsernameInput, out linkPasswordInput, out linkButton, out linkWithUnityButton);

            playButton = UiFactory.CreateButton(panel.transform, resources, "PlayButton", "Jugar partida", 72f, 30f);
            viewProfileButton = UiFactory.CreateButton(panel.transform, resources, "ViewProfileButton", "Ver perfil", 56f, 24f);
            storeButton = UiFactory.CreateButton(panel.transform, resources, "StoreButton", "Tienda segura", 56f, 24f);
            combatButton = UiFactory.CreateButton(panel.transform, resources, "CombatButton", "Combate en la nube", 56f, 24f);
            rivalsButton = UiFactory.CreateButton(panel.transform, resources, "RivalsButton", "Buscar rivales", 56f, 24f);
            rankingButton = UiFactory.CreateButton(panel.transform, resources, "RankingButton", "Ranking global", 56f, 24f);
            signOutButton = UiFactory.CreateButton(panel.transform, resources, "SignOutButton", "Cerrar sesión", 48f, 20f);
            newGuestButton = UiFactory.CreateButton(panel.transform, resources, "NewGuestButton", "Nuevo invitado", 48f, 20f);

            return panel;
        }

        private static GameObject BuildCombateRoot(Transform parent, TMP_DefaultControls.Resources resources)
        {
            var root = UiFactory.CreatePanel(parent, "CombateRoot", PanelWidth, withBackground: true);
            var panel = root.AddComponent<UGSCombatePanel>();
            UiFactory.CreateText(root.transform, resources, "Title", "Combate autoritativo · Cloud Code", 36f, 48f, Color.white);
            UiFactory.CreateText(root.transform, resources, "TeamLabel", "Equipo (ids separados por coma)", 18f, 28f, UiFactory.SubtleText);
            var team = UiFactory.CreateInputField(root.transform, resources, "TeamInput", "HEROE_GUERRERO");
            team.text = "HEROE_GUERRERO";
            UiFactory.CreateText(root.transform, resources, "RivalLabel", "Rival de rivales_npc", 18f, 28f, UiFactory.SubtleText);
            var rival = UiFactory.CreateInputField(root.transform, resources, "RivalInput", "bandidos");
            rival.text = "bandidos";
            var fight = UiFactory.CreateButton(root.transform, resources, "FightButton", "Resolver combate en el servidor", 50f, 24f);
            var repeat = UiFactory.CreateButton(root.transform, resources, "RepeatButton", "Reintentar con mismo idOperacion", 50f, 24f);
            UiFactory.CreateText(root.transform, resources, "NodeLabel", "Nodo (el servidor valida nivel, requisitos y precio)", 16f, 26f, UiFactory.SubtleText);
            var node = UiFactory.CreateInputField(root.transform, resources, "NodeInput", "TALENTO_ATAQUE_1");
            node.text = "TALENTO_ATAQUE_1";
            var unlock = UiFactory.CreateButton(root.transform, resources, "UnlockNodeButton", "Desbloquear nodo", 42f, 20f);
            var state = UiFactory.CreateText(root.transform, resources, "CombatStatus", "", 20f, 44f, Color.white);
            var log = UiFactory.CreateText(root.transform, resources, "BattleLog", "", 17f, 190f, UiFactory.SubtleText, TextAlignmentOptions.TopLeft);
            var back = UiFactory.CreateButton(root.transform, resources, "BackToMenuButton", "Volver al menú", 44f, 20f);

            var serialized = new SerializedObject(panel);
            UiFactory.Wire(serialized, "combateService", Object.FindFirstObjectByType<UGSCombateService>());
            UiFactory.Wire(serialized, "economiaService", Object.FindFirstObjectByType<UGSEconomiaService>());
            UiFactory.Wire(serialized, "progresionService", Object.FindFirstObjectByType<UGSProgresionService>());
            UiFactory.Wire(serialized, "teamInput", team);
            UiFactory.Wire(serialized, "rivalInput", rival);
            UiFactory.Wire(serialized, "stateText", state);
            UiFactory.Wire(serialized, "logText", log);
            UiFactory.Wire(serialized, "fightButton", fight);
            UiFactory.Wire(serialized, "repeatButton", repeat);
            UiFactory.Wire(serialized, "nodeInput", node);
            UiFactory.Wire(serialized, "unlockNodeButton", unlock);
            UiFactory.Wire(serialized, "backButton", back);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(fight.onClick, panel.Resolver);
            UnityEventTools.AddPersistentListener(repeat.onClick, panel.Repetir);
            UnityEventTools.AddPersistentListener(unlock.onClick, panel.DesbloquearNodo);
            UnityEventTools.AddPersistentListener(back.onClick, panel.Volver);
            return root;
        }

        private static GameObject BuildRivalesRoot(Transform parent, TMP_DefaultControls.Resources resources)
        {
            var root = UiFactory.CreatePanel(parent, "RivalesRoot", PanelWidth, withBackground: true);
            var panel = root.AddComponent<UGSRivalesPanel>();
            UiFactory.CreateText(root.transform, resources, "Title", "Defensas públicas y matchmaking PvP", 34f, 46f, Color.white);
            UiFactory.CreateText(root.transform, resources, "ProfileLabel", "Perfiles anónimos locales: A, B y C", 18f, 26f, UiFactory.SubtleText);
            var profileA = UiFactory.CreateButton(root.transform, resources, "ProfileAButton", "Perfil A", 42f, 20f);
            var profileB = UiFactory.CreateButton(root.transform, resources, "ProfileBButton", "Perfil B", 42f, 20f);
            var profileC = UiFactory.CreateButton(root.transform, resources, "ProfileCButton", "Perfil C", 42f, 20f);
            UiFactory.CreateText(root.transform, resources, "NameLabel", "Nombre público", 17f, 24f, UiFactory.SubtleText);
            var name = UiFactory.CreateInputField(root.transform, resources, "DefenseNameInput", "Defensa");
            name.text = "Defensa";
            UiFactory.CreateText(root.transform, resources, "LevelLabel", "Nivel entero indexado", 17f, 24f, UiFactory.SubtleText);
            var level = UiFactory.CreateInputField(root.transform, resources, "DefenseLevelInput", "20");
            level.text = "20";
            UiFactory.CreateText(root.transform, resources, "TeamLabel", "Equipo (HEROE_..., separado por coma; vacío para caso límite)", 17f, 25f, UiFactory.SubtleText);
            var team = UiFactory.CreateInputField(root.transform, resources, "DefenseTeamInput", "HEROE_GUERRERO");
            team.text = "HEROE_GUERRERO";
            var publish = UiFactory.CreateButton(root.transform, resources, "PublishDefenseButton", "Publicar defensa + nivel", 42f, 20f);
            UiFactory.CreateText(root.transform, resources, "RivalIdLabel", "PlayerId rival", 17f, 24f, UiFactory.SubtleText);
            var rivalId = UiFactory.CreateInputField(root.transform, resources, "RivalIdInput", "PlayerId de B o C");
            var search = UiFactory.CreateButton(root.transform, resources, "SearchRivalButton", "Buscar rivales", 42f, 20f);
            var read = UiFactory.CreateButton(root.transform, resources, "ReadDefenseButton", "Leer defensa pública", 42f, 20f);
            var probe = UiFactory.CreateButton(root.transform, resources, "ProbeOtherWriteButton", "Probar escritura ajena (403)", 42f, 20f);
            var attack = UiFactory.CreateButton(root.transform, resources, "AttackPlayerButton", "Atacar jugador seleccionado", 42f, 20f);
            var status = UiFactory.CreateText(root.transform, resources, "RivalsStatus", "", 18f, 42f, Color.white);
            var result = UiFactory.CreateText(root.transform, resources, "RivalsResults", "", 15f, 100f, UiFactory.SubtleText, TextAlignmentOptions.TopLeft);
            var back = UiFactory.CreateButton(root.transform, resources, "RivalsBackButton", "Volver al menú", 40f, 20f);

            var serialized = new SerializedObject(panel);
            UiFactory.Wire(serialized, "nameInput", name);
            UiFactory.Wire(serialized, "teamInput", team);
            UiFactory.Wire(serialized, "levelInput", level);
            UiFactory.Wire(serialized, "rivalIdInput", rivalId);
            UiFactory.Wire(serialized, "statusText", status);
            UiFactory.Wire(serialized, "resultsText", result);
            UiFactory.Wire(serialized, "publishButton", publish);
            UiFactory.Wire(serialized, "searchButton", search);
            UiFactory.Wire(serialized, "readButton", read);
            UiFactory.Wire(serialized, "writeProbeButton", probe);
            UiFactory.Wire(serialized, "attackButton", attack);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(profileA.onClick, panel.PerfilA);
            UnityEventTools.AddPersistentListener(profileB.onClick, panel.PerfilB);
            UnityEventTools.AddPersistentListener(profileC.onClick, panel.PerfilC);
            UnityEventTools.AddPersistentListener(publish.onClick, panel.Publicar);
            UnityEventTools.AddPersistentListener(search.onClick, panel.Buscar);
            UnityEventTools.AddPersistentListener(read.onClick, panel.Leer);
            UnityEventTools.AddPersistentListener(probe.onClick, panel.ProbarEscrituraAjena);
            UnityEventTools.AddPersistentListener(attack.onClick, panel.Atacar);
            UnityEventTools.AddPersistentListener(back.onClick, panel.Volver);
            return root;
        }

        private static GameObject BuildRankingRoot(Transform parent, TMP_DefaultControls.Resources resources)
        {
            var root = UiFactory.CreatePanel(parent, "RankingRoot", PanelWidth, withBackground: true);
            var panel = root.AddComponent<UGSRankingPanel>();
            UiFactory.CreateText(root.transform, resources, "Title", "Ranking global de trofeos", 34f, 46f, Color.white);
            var status = UiFactory.CreateText(root.transform, resources, "RankingStatus", "", 17f, 36f, UiFactory.SubtleText);
            var entries = UiFactory.CreateText(root.transform, resources, "RankingEntries", "", 18f, 330f, Color.white, TextAlignmentOptions.TopLeft);
            var refresh = UiFactory.CreateButton(root.transform, resources, "RankingRefreshButton", "Actualizar ranking", 44f, 20f);
            var back = UiFactory.CreateButton(root.transform, resources, "RankingBackButton", "Volver al menú", 44f, 20f);
            var serialized = new SerializedObject(panel);
            UiFactory.Wire(serialized, "statusText", status);
            UiFactory.Wire(serialized, "entriesText", entries);
            UiFactory.Wire(serialized, "refreshButton", refresh);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(refresh.onClick, panel.Refrescar);
            UnityEventTools.AddPersistentListener(back.onClick, panel.Volver);
            return root;
        }

        private static GameObject BuildLinkGroup(
            Transform parent, TMP_DefaultControls.Resources resources,
            out TMP_InputField linkUsernameInput, out TMP_InputField linkPasswordInput,
            out UnityEngine.UI.Button linkButton, out UnityEngine.UI.Button linkWithUnityButton)
        {
            var group = UiFactory.CreatePanel(parent, "LinkGroup", PanelWidth - 80f, withBackground: false);

            UiFactory.CreateText(group.transform, resources, "LinkTitle",
                "Sesión de invitado: vincula una cuenta para no perder el progreso.", 18f, 46f, UiFactory.SubtleText);

            linkUsernameInput = UiFactory.CreateInputField(group.transform, resources, "LinkUsernameInput", "Usuario");
            linkPasswordInput = UiFactory.CreateInputField(group.transform, resources, "LinkPasswordInput", "Contraseña");
            linkPasswordInput.contentType = TMP_InputField.ContentType.Password;

            linkButton = UiFactory.CreateButton(group.transform, resources, "LinkButton", "Vincular cuenta");
            linkWithUnityButton = UiFactory.CreateButton(group.transform, resources, "LinkWithUnityButton", "Vincular con Unity");

            return group;
        }

        private static GameObject BuildTiendaRoot(Transform parent, TMP_DefaultControls.Resources resources)
        {
            var root = UiFactory.CreatePanel(parent, "TiendaRoot", PanelWidth, withBackground: true);
            var panel = root.AddComponent<UGSTiendaPanel>();
            UiFactory.CreateText(root.transform, resources, "Title", "Tienda segura · Cloud Code", 38f, 54f, Color.white);
            var balances = UiFactory.CreateText(root.transform, resources, "ProtectedBalances", "Consultando saldos…", 22f, 52f, UiFactory.SubtleText);
            var inventory = UiFactory.CreateText(root.transform, resources, "ProtectedInventory", "Consultando inventario…", 20f, 90f, UiFactory.SubtleText);
            var buyHero = UiFactory.CreateButton(root.transform, resources, "BuyHeroButton", "Comprar guerrero", 52f, 24f);
            var buyBox = UiFactory.CreateButton(root.transform, resources, "BuyBoxButton", "Comprar caja básica", 52f, 24f);
            var retry = UiFactory.CreateButton(root.transform, resources, "RetryPurchaseButton", "Reenviar última compra (mismo idOperacion)", 52f, 22f);
            var status = UiFactory.CreateText(root.transform, resources, "StoreStatus", "", 18f, 58f, UiFactory.SubtleText);
            var eventStatus = UiFactory.CreateText(root.transform, resources, "EventStatus", "Sin evento activo", 18f, 42f, new Color(1f, 0.82f, 0.35f));
            var back = UiFactory.CreateButton(root.transform, resources, "BackToMenuButton", "Volver al menú", 46f, 20f);

            var serialized = new SerializedObject(panel);
            UiFactory.Wire(serialized, "economiaService", Object.FindFirstObjectByType<UGSEconomiaService>());
            UiFactory.Wire(serialized, "balanceText", balances);
            UiFactory.Wire(serialized, "inventoryText", inventory);
            UiFactory.Wire(serialized, "statusText", status);
            UiFactory.Wire(serialized, "eventText", eventStatus);
            UiFactory.Wire(serialized, "buyHeroButton", buyHero);
            UiFactory.Wire(serialized, "buyBoxButton", buyBox);
            UiFactory.Wire(serialized, "retryButton", retry);
            UiFactory.Wire(serialized, "backButton", back);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(buyHero.onClick, panel.ComprarGuerrero);
            UnityEventTools.AddPersistentListener(buyBox.onClick, panel.ComprarCajaBasica);
            UnityEventTools.AddPersistentListener(retry.onClick, panel.ReintentarUltimaCompra);
            UnityEventTools.AddPersistentListener(back.onClick, panel.VolverAlMenu);
            return root;
        }

        private static GameObject BuildLoadingIndicator(Transform parent)
        {
            var go = new GameObject("LoadingIndicator", typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<UnityEngine.UI.Image>().color = new Color(1f, 1f, 1f, 0.6f);

            UiFactory.SetPreferredHeight(go, 28f);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(28f, 28f);

            go.SetActive(false);
            return go;
        }

        // --- Partida (Lobby + Match, sin login propio) -----------------------

        private static GameObject BuildPartidaRoot(Transform parent, TMP_DefaultControls.Resources resources)
        {
            var root = UiFactory.CreatePanel(parent, "PartidaRoot", PanelWidth, withBackground: true);
            var panel = root.AddComponent<TurnMatchPanel>();

            UiFactory.CreateText(root.transform, resources, "Title",
                "Partida por turnos · idempotencia", 38f, 54f, Color.white);

            var lobby = BuildLobbyPanel(root.transform, resources,
                out var createButton, out var joinInput, out var joinButton,
                out var lobbyStatus, out var backButton);
            var match = BuildMatchPanel(root.transform, resources,
                out var codeText, out var turnLabel, out var historyText, out var outcomeText,
                out var passButton, out var resendButton, out var leaveButton);

            var serialized = new SerializedObject(panel);

            // loginPanel / guestLoginButton / loginStatusText se dejan sin asignar
            // a propósito: el login ya lo resolvió AnonymousLoginUI antes de que
            // este root se active, y TurnMatchPanel tolera esos campos en null.
            UiFactory.Wire(serialized, "lobbyPanel", lobby);
            UiFactory.Wire(serialized, "createMatchButton", createButton);
            UiFactory.Wire(serialized, "joinCodeInput", joinInput);
            UiFactory.Wire(serialized, "joinMatchButton", joinButton);
            UiFactory.Wire(serialized, "lobbyStatusText", lobbyStatus);
            UiFactory.Wire(serialized, "backToMenuButton", backButton);

            UiFactory.Wire(serialized, "matchPanel", match);
            UiFactory.Wire(serialized, "matchCodeText", codeText);
            UiFactory.Wire(serialized, "turnText", turnLabel);
            UiFactory.Wire(serialized, "historyText", historyText);
            UiFactory.Wire(serialized, "outcomeText", outcomeText);
            UiFactory.Wire(serialized, "passTurnButton", passButton);
            UiFactory.Wire(serialized, "resendTurnButton", resendButton);
            UiFactory.Wire(serialized, "leaveMatchButton", leaveButton);

            serialized.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static GameObject BuildLobbyPanel(
            Transform parent, TMP_DefaultControls.Resources resources,
            out UnityEngine.UI.Button createButton, out TMP_InputField joinInput,
            out UnityEngine.UI.Button joinButton, out TextMeshProUGUI status,
            out UnityEngine.UI.Button backButton)
        {
            var panel = UiFactory.CreatePanel(parent, "LobbyPanel", PanelWidth, withBackground: false);

            createButton = UiFactory.CreateButton(panel.transform, resources, "CreateMatchButton", "Crear partida");

            UiFactory.CreateText(panel.transform, resources, "Separator",
                "— o únete a la de otra persona —", 20f, 34f, UiFactory.SubtleText);

            joinInput = UiFactory.CreateInputField(panel.transform, resources, "JoinCodeInput", "Código de 4 letras");
            joinButton = UiFactory.CreateButton(panel.transform, resources, "JoinMatchButton", "Unirse");
            status = UiFactory.CreateText(panel.transform, resources, "LobbyStatusText", "", 22f, 40f, Color.white);

            backButton = UiFactory.CreateButton(panel.transform, resources, "BackToMenuButton", "Volver al menú", 48f, 20f);

            return panel;
        }

        private static GameObject BuildMatchPanel(
            Transform parent, TMP_DefaultControls.Resources resources,
            out TextMeshProUGUI codeText, out TextMeshProUGUI turnLabel,
            out TextMeshProUGUI historyText, out TextMeshProUGUI outcomeText,
            out UnityEngine.UI.Button passButton, out UnityEngine.UI.Button resendButton,
            out UnityEngine.UI.Button leaveButton)
        {
            var panel = UiFactory.CreatePanel(parent, "MatchPanel", PanelWidth, withBackground: false);

            codeText = UiFactory.CreateText(panel.transform, resources, "MatchCodeText", "", 30f, 44f, Color.white);
            turnLabel = UiFactory.CreateText(panel.transform, resources, "TurnText", "", 26f, 44f, Color.white);
            historyText = UiFactory.CreateText(panel.transform, resources, "HistoryText", "", 20f, 130f, UiFactory.SubtleText);

            passButton = UiFactory.CreateButton(panel.transform, resources, "PassTurnButton", "Pasar turno");

            resendButton = UiFactory.CreateButton(panel.transform, resources, "ResendTurnButton",
                "Reenviar la misma petición (simula un reintento)", 56f, 20f);

            outcomeText = UiFactory.CreateText(panel.transform, resources, "OutcomeText", "", 21f, 80f, Color.white);

            leaveButton = UiFactory.CreateButton(panel.transform, resources, "LeaveMatchButton", "Salir", 48f, 20f);

            return panel;
        }

        // --- Perfil (Cloud Save, sin login propio) ---------------------------

        private static GameObject BuildPerfilRoot(Transform parent, TMP_DefaultControls.Resources resources)
        {
            var root = UiFactory.CreatePanel(parent, "PerfilRoot", PanelWidth, withBackground: true);
            var panel = root.AddComponent<PlayerProfilePanel>();

            UiFactory.CreateText(root.transform, resources, "Title",
                "Perfil del jugador · Cloud Save", 38f, 54f, Color.white);

            var profileText = UiFactory.CreateText(root.transform, resources, "ProfileText", "",
                20f, 130f, UiFactory.SubtleText, TextAlignmentOptions.TopLeft);

            var simulateButton = UiFactory.CreateButton(root.transform, resources,
                "SimulateProgressButton", "Simular progreso y guardar");
            var loadButton = UiFactory.CreateButton(root.transform, resources,
                "LoadFromCloudButton", "Cargar desde la nube");

            var statusText = UiFactory.CreateText(root.transform, resources, "StatusText", "", 22f, 40f, Color.white);
            var loadingIndicator = BuildLoadingIndicator(root.transform);

            var backButton = UiFactory.CreateButton(root.transform, resources, "BackToMenuButton", "Volver al menú", 48f, 20f);

            var serialized = new SerializedObject(panel);

            // mainMenuRoot / perfilRoot se dejan sin asignar aquí a propósito: loginRoot
            // todavía no existe en este punto de la construcción. Los engancha BuildUi
            // después, igual que hace con mainMenuRoot/partidaRoot en TurnMatchPanel.
            UiFactory.Wire(serialized, "profileText", profileText);
            UiFactory.Wire(serialized, "simulateProgressButton", simulateButton);
            UiFactory.Wire(serialized, "loadFromCloudButton", loadButton);
            UiFactory.Wire(serialized, "statusText", statusText);
            UiFactory.Wire(serialized, "loadingIndicator", loadingIndicator);
            UiFactory.Wire(serialized, "backToMenuButton", backButton);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static void AddSceneToBuildSettings()
        {
            var current = EditorBuildSettings.scenes;

            foreach (var entry in current)
            {
                if (entry.path == ScenePath) return;
            }

            var updated = new EditorBuildSettingsScene[current.Length + 1];
            current.CopyTo(updated, 0);
            updated[current.Length] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = updated;
        }
    }
}
