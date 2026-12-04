using UnityEngine;
using UnityEngine.InputSystem;

namespace SphereShotVR
{
    internal sealed class SpatialGameplayUi : MonoBehaviour
    {
        private enum Screen { Hidden, Planning, Aim, Motion, Pause, Settings, Result }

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
            togglePause |= Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
            if (togglePause && !turns.IsTransitioning && turns.State != TurnState.Victory)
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
                TurnState.Victory => Screen.Result,
                _ => Screen.Hidden
            };

            if (current != next)
                Show(next);
            else if (next == Screen.Planning)
                panel.SetDetails(PlanningText());
            if (next == Screen.Aim)
                RefreshAim();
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
                case Screen.Result:
                    panel.Show(rules is BilliardsRules ? "¡Desafío completado!" : "¡Hoyo completado!",
                        Score() + "\n" + Objective(), SpatialPanelLayout.Result,
                        ("Reintentar", Restart, "restart"), ("Menú principal", ReturnToMenu, "back"));
                    panel.PulseResult();
                    GameFeedbackAdapter.ConfirmVictory(rules is GolfRules golf ? golf.GoalFeedbackPosition : null);
                    break;
            }
        }

        private string PlanningText() =>
            $"{Mathf.CeilToInt(turns.PlanningRemaining)} s · {(rules is BilliardsRules ? "Observa las bolas y las troneras" : "Busca el camino hacia el hoyo")}";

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
            return $"Tiros: {shots} · {rules.PenaltyLabel}: {rules.Penalties} · Golpes: {shots + rules.Penalties}";
        }

        private string Objective() => rules is BilliardsRules ? rules.Progress :
            turns.State == TurnState.Victory ? "Meta alcanzada" : "Objetivo: emboca la bola en el hoyo.";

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
