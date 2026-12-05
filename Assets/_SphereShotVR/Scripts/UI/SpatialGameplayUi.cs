using UnityEngine;
using UnityEngine.InputSystem;

namespace SphereShotVR
{
    internal sealed class SpatialGameplayUi : MonoBehaviour
    {
        private enum Screen { Hidden, Planning, Aim, Motion, Pause, Settings, Decision, Result }

        private readonly InputAction pause = new InputAction("Pause", InputActionType.Button,
            "<XRController>{LeftHand}/primaryButton");

        private TurnCoordinator turns;
        private TurnRules rules;
        private SpatialPanel panel;
        private XRShotInput xr;
        private DiegeticScoreBoard scoreBoard;
        private Screen current;
        private Screen modal;

#if UNITY_EDITOR
        private DesktopShotInput desktop;
#endif

        private void Awake()
        {
            turns = GetComponent<TurnCoordinator>();
            rules = GetComponent<TurnRules>();
            xr = GetComponent<XRShotInput>();
#if UNITY_EDITOR
            desktop = GetComponent<DesktopShotInput>();
#endif
            SpatialUiInput.EnsureEventSystem();
            string theme = rules is BilliardsRules ? "Billiards" : rules is GolfRules ? "Golf" : "Neutral";
            panel = SpatialPanel.Mount(turns.Views.ViewCamera, theme);
            scoreBoard = DiegeticScoreBoard.Mount(turns, rules);
        }

        private void OnEnable()
        {
            pause.Enable();
            turns.ShotAccepted += OnShotAccepted;
            if (xr != null)
                xr.AimRecenterRequested += RecenterAimPanel;
        }

        private void OnDisable()
        {
            pause.Disable();
            if (turns != null)
                turns.ShotAccepted -= OnShotAccepted;
            if (xr != null)
                xr.AimRecenterRequested -= RecenterAimPanel;
            if (turns != null)
                turns.SetPaused(false);
            if (panel != null)
                panel.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (panel != null)
                Destroy(panel.gameObject);
            if (scoreBoard != null)
                Destroy(scoreBoard.gameObject);
            pause.Dispose();
        }

        private void Update()
        {
            bool togglePause = pause.WasPressedThisFrame();
#if UNITY_EDITOR
            Keyboard keyboard = Keyboard.current;
            togglePause |= keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            if (keyboard != null && turns.State == TurnState.Decision && !turns.IsTransitioning)
            {
                if (keyboard.digit1Key.wasPressedThisFrame)
                    ChooseBreak(false);
                else if (keyboard.digit2Key.wasPressedThisFrame)
                    ChooseBreak(true);
            }
#endif
            if (togglePause && !turns.IsTransitioning && turns.State is not (TurnState.Victory or TurnState.Defeat or TurnState.Decision))
            {
                if (modal == Screen.Hidden)
                    OpenPause();
                else
                    Resume();
            }
        }

        private void LateUpdate()
        {
            if (modal != Screen.Hidden)
                return;

            if (current == Screen.Aim && turns.State == TurnState.ShotPreparing && panel.UpdatePowerPulse())
                return;

            Screen next = turns.IsTransitioning ? Screen.Hidden : turns.State switch
            {
                TurnState.Planning => Screen.Planning,
                TurnState.Aiming => Screen.Aim,
                TurnState.Moving or TurnState.Settling => Screen.Motion,
                TurnState.Victory or TurnState.Defeat => Screen.Result,
                TurnState.Decision => Screen.Decision,
                _ => Screen.Hidden
            };

            if (current != next)
                Show(next);
            else if (next == Screen.Planning)
                panel.SetDetails(PlanningText());
            if (next == Screen.Aim)
                RefreshAim();
            if (next == Screen.Decision)
                panel.SetDetails(DecisionText((BilliardsRules)rules));
        }

        private void Show(Screen screen)
        {
            current = screen;
            switch (screen)
            {
                case Screen.Hidden:
                    panel.gameObject.SetActive(false);
                    break;
                case Screen.Planning:
                    panel.Show("Planifica tu tiro", PlanningText(), SpatialPanelLayout.Planning,
                        ("Continuar", Skip, "play"), ("Pausa", OpenPause, "pause"));
                    break;
                case Screen.Aim:
                    panel.Show($"{rules.Title} · Tiro {turns.Shooter.ShotCount + 1}", string.Empty, SpatialPanelLayout.Aim, ("Pausa", OpenPause, "pause"));
                    break;
                case Screen.Motion:
                    panel.Show(string.Empty, string.Empty, SpatialPanelLayout.Motion, ("Pausa", OpenPause, "pause"));
                    break;
                case Screen.Pause:
                    panel.Show("Pausa", Score(), SpatialPanelLayout.Pause,
                        ("Reanudar", Resume, "play"), ("Reiniciar", Restart, "restart"),
                        ("Ajustes", OpenSettings, "settings"), ("Menú principal", ReturnToMenu, "back"));
                    break;
                case Screen.Settings:
                    SpatialUiSettings.Show(panel, turns.Views, OpenPause);
                    break;
                case Screen.Decision:
                    var billiards = (BilliardsRules)rules;
                    panel.Show("Decisión de saque", DecisionText(billiards), SpatialPanelLayout.Decision,
                        (billiards.NeedsBlackSpot ? "Reponer bola 8" : "Aceptar posición", () => ChooseBreak(false), "play"),
                        ("Repetir saque", () => ChooseBreak(true), "restart"),
                        ("Reiniciar partida", Restart, "restart"), ("Menú principal", ReturnToMenu, "back"));
                    break;
                case Screen.Result:
                    bool won = turns.State == TurnState.Victory;
                    string heading = !won ? "Derrota" : rules is BilliardsRules ? "¡Victoria!" : "¡Hoyo completado!";
                    string result = won ? Objective() : $"{rules.LastEvent}\n{rules.Progress}";
                    panel.Show(heading, Score() + "\n" + result, SpatialPanelLayout.Result,
                        (rules is GolfRules ? "Reintentar" : "Nueva partida", Restart, "restart"), ("Menú principal", ReturnToMenu, "back"));
                    panel.PulseResult();
                    if (won)
                        GameFeedbackAdapter.ConfirmVictory(rules is GolfRules golf ? golf.GoalFeedbackPosition : null);
                    break;
            }
        }

        private string PlanningText()
        {
            int seconds = Mathf.CeilToInt(turns.PlanningRemaining);
            if (rules is BilliardsRules billiards)
                return $"{seconds} s · Estado: {billiards.PhaseLabel}\n{billiards.Progress}";
            if (rules is GolfRules { IsAdvanced: true } golf)
                return $"{seconds} s · {golf.CheckpointLabel}\n{golf.LastEvent}";
            return $"{seconds} s · Busca el camino hacia el hoyo";
        }

        private string DecisionText(BilliardsRules billiards)
        {
            string text = billiards.NeedsBlackSpot
                ? billiards.BreakScratch ? "Entraron la 8 y la blanca. Puedes reponer la 8 y la blanca detrás de la línea de cabecera."
                    : "La 8 entró en el saque. Puedes reponerla y conservar las posiciones."
                : "Saque ilegal: ninguna bola embocada y menos de cuatro bolas a banda. Puedes aceptar la posición.";
            return $"{text}\n{billiards.Progress}\n{Score()}\n{billiards.LastEvent}";
        }

        private void RecenterAimPanel()
        {
            if (current == Screen.Aim && modal == Screen.Hidden && turns.CanAim)
                panel.RecenterCompact();
        }

        private void OnShotAccepted(float power)
        {
            if (current == Screen.Aim && modal == Screen.Hidden)
                panel.PulsePower(power);
        }

        private void RefreshAim()
        {
            float yaw = xr != null ? xr.AimYaw : 0f;
            float power = xr != null ? xr.AimPower : 0f;
#if UNITY_EDITOR
            if (xr == null && desktop != null)
            {
                yaw = desktop.PreviewYaw;
                power = desktop.PreviewPower;
            }
#endif
            string hint = xr != null ? "Gira y tira del control. Suelta el gatillo." : "Ajusta y dispara desde el panel de PC.";
            panel.SetDetails($"{Score()}\n{Objective()}\nDirección {yaw:+0;-0;0}° · Potencia {power:P0}\n{hint}");
            panel.SetPower(power);
        }

        private string Score()
        {
            int shots = turns.Shooter.ShotCount;
            if (rules is BilliardsRules billiards)
                return $"Tiros: {shots} · Faltas: {rules.Penalties} · Tiempo: {billiards.TimeLabel}";
            if (rules is GolfRules { IsAdvanced: true } golf)
                return $"Golpes: {shots + golf.Penalties} · {golf.CheckpointLabel} · Penaliz.: {golf.Penalties}";
            return $"Tiros: {shots} · {rules.PenaltyLabel}: {rules.Penalties} · Golpes: {shots + rules.Penalties}";
        }

        private string Objective() => rules is BilliardsRules billiards
            ? $"{billiards.Progress} · {billiards.PhaseLabel}" :
            turns.State == TurnState.Victory ? "Meta alcanzada" :
            rules is GolfRules { IsAdvanced: true }
                ? $"Meta: emboca la bola · {(turns.Views.Mode == SpectatorMode.BallFollow ? "Seguir bola" : "Vista fija")}"
                : "Objetivo: emboca la bola en el hoyo.";

        private void ChooseBreak(bool rerack) => turns.ContinueAfterDecision(rerack);

        private void Skip()
        {
            turns.BlockShotForUiFrame();
            turns.SkipPlanning();
        }

        private void OpenPause()
        {
            turns.BlockShotForUiFrame();
            turns.SetPaused(true);
            modal = Screen.Pause;
            Show(modal);
        }

        private void OpenSettings()
        {
            modal = Screen.Settings;
            Show(modal);
        }

        private void Resume()
        {
            turns.BlockShotForUiFrame();
            turns.SetPaused(false);
            modal = Screen.Hidden;
            Show(Screen.Hidden);
        }

        private void Restart()
        {
            Resume();
            turns.Restart();
        }

        private void ReturnToMenu()
        {
            turns.BlockShotForUiFrame();
            // Keep a paused session intact if the destination is unavailable.
            GameSceneNavigation.TryOpen(GameSceneNavigation.Menu);
        }
    }
}
