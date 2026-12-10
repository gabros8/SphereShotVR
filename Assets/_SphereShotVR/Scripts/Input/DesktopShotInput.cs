using UnityEngine;

#if UNITY_EDITOR
using System;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#endif

namespace SphereShotVR
{
    [RequireComponent(typeof(TurnCoordinator))]
    public sealed class DesktopShotInput : MonoBehaviour
#if UNITY_EDITOR
        , IShotInputSource
#endif
    {
#if UNITY_EDITOR
        [SerializeField] private Camera previewCamera = null;
        [SerializeField] private XRShotInput xrInput = null;

        private TurnCoordinator turns;
        private TurnRules rules;
        private bool allowMenuReturn;
        private Vector2 panelScroll;
        private GUIStyle panelTitleStyle;
        private GUIStyle panelTextStyle;
        private float yaw;
        private float power = 0.5f;

        public event Action<ShotCommand> ShotRequested;
        internal float PreviewYaw => yaw;
        internal float PreviewPower => power;

        private void Awake()
        {
            turns = GetComponent<TurnCoordinator>();
            rules = GetComponent<TurnRules>();
            string path = gameObject.scene.path;
            allowMenuReturn = path == GameSceneNavigation.Billiards ||
                path == GameSceneNavigation.BilliardsPrototype || path == GameSceneNavigation.Golf;
        }

        private void Start() => GameSceneNavigation.SetSimulatorActive(xrInput != null);

        internal void UseXrInput(XRShotInput input, Camera camera)
        {
            xrInput = input;
            previewCamera = camera;
            GameSceneNavigation.SetSimulatorActive(true);
        }

        private void Update()
        {
            if (rules != null && xrInput == null && turns.Views != null)
                turns.Views.SetDesktopAimYaw(yaw, turns.CanAim);

            var keyboard = Keyboard.current;
            if (keyboard == null || turns.IsPaused)
                return;

            if (keyboard.f7Key.wasPressedThisFrame)
                turns.Restart();
            else if (keyboard.f6Key.wasPressedThisFrame)
                turns.SkipPlanning();
            else if (xrInput == null && keyboard.f5Key.wasPressedThisFrame)
                RequestShot();
        }

        private void OnGUI()
        {
            var views = turns.Views;
            if (turns.IsPaused || (views != null && views.FadeOpacity >= 0.999f))
                return;

            float shownPower = xrInput != null ? xrInput.AimPower : power;
            if (xrInput == null && turns.CanAim && shownPower > 0f && previewCamera != null && Event.current.type == EventType.Repaint)
                DrawAimIndicator(AimDirection, shownPower);

            panelTitleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, wordWrap = true };
            panelTextStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };

            const float margin = 12f;
            const float padding = 10f;
            float width = Mathf.Min(324f, Screen.width - margin * 2f);
            float height = Mathf.Min(xrInput != null ? 386f : 532f, Screen.height - margin * 2f);
            float y = xrInput != null ? Screen.height - height - margin : margin;
            var panel = new Rect(margin, y, width, height);

            int footerRows = allowMenuReturn ? 2 : 1;
            float buttonHeight = Mathf.Clamp((height - 55f) / footerRows, 16f, 30f);
            float footerHeight = footerRows * (buttonHeight + 5f);
            float bodyHeight = height - padding * 2f - footerHeight;
            if (width <= padding * 2f || bodyHeight <= 0f)
                return;

            GUI.Box(panel, GUIContent.none);
            var body = new Rect(panel.x + padding, panel.y + padding, width - padding * 2f, bodyHeight);
            bool guiEnabled = GUI.enabled;

            GUILayout.BeginArea(body);
            panelScroll = GUILayout.BeginScrollView(panelScroll, GUILayout.Width(body.width), GUILayout.Height(body.height));
            DrawPanelBody(views, shownPower, guiEnabled);
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            var footer = new Rect(body.x, body.yMax + 4f, body.width, footerHeight);
            GUILayout.BeginArea(footer);
            GUILayout.BeginHorizontal();
            GUI.enabled = guiEnabled && turns.CanSkipPlanning;
            if (GUILayout.Button("Saltar plan (F6)", GUILayout.Height(buttonHeight)))
                turns.SkipPlanning();
            GUI.enabled = guiEnabled;
            if (GUILayout.Button("Reiniciar (F7)", GUILayout.Height(buttonHeight)))
                turns.Restart();
            GUILayout.EndHorizontal();
            bool returnToMenu = allowMenuReturn && GUILayout.Button("Volver al menú", GUILayout.Height(buttonHeight));
            GUILayout.EndArea();

            if (returnToMenu && GameSceneNavigation.TryOpen(GameSceneNavigation.Menu))
                GUIUtility.ExitGUI();
        }

        private void DrawPanelBody(XRViewCoordinator views, float shownPower, bool guiEnabled)
        {
            GUILayout.Label(rules != null ? rules.Title : "Prototipo de disparo", panelTitleStyle);
            GUILayout.Label(GetStatus(), panelTextStyle);
            GUILayout.Space(7f);
            GUILayout.Label($"Tiros: {turns.Shooter.ShotCount}    Velocidad: {turns.Shooter.Speed:F2} m/s", panelTextStyle);
            if (rules != null)
            {
                string progress = rules.Progress;
                if (!string.IsNullOrEmpty(progress))
                    GUILayout.Label(progress, panelTextStyle);
                if (rules is BilliardsRules billiards)
                    GUILayout.Label($"Faltas: {billiards.Penalties}    Tiempo: {billiards.TimeLabel}    {billiards.PhaseLabel}", panelTextStyle);
                else
                    GUILayout.Label($"{rules.PenaltyLabel}: {rules.Penalties}    Golpes: {turns.Shooter.ShotCount + rules.Penalties}", panelTextStyle);
                if (!string.IsNullOrEmpty(rules.LastEvent))
                    GUILayout.Label(rules.LastEvent, panelTextStyle);
            }

            GUILayout.Space(9f);
            if (xrInput == null)
            {
                GUILayout.Label($"Ángulo: {yaw:F0}°", panelTextStyle);
                float yawLimit = rules != null ? 180f : ShotGestureInterpreter.MaxYaw;
                yaw = GUILayout.HorizontalSlider(yaw, -yawLimit, yawLimit);
                if (rules != null)
                {
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("−1°", GUILayout.Height(26f)))
                        yaw = Mathf.DeltaAngle(0f, Mathf.Round(yaw) - 1f);
                    if (GUILayout.Button("+1°", GUILayout.Height(26f)))
                        yaw = Mathf.DeltaAngle(0f, Mathf.Round(yaw) + 1f);
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(5f);
                GUILayout.Label($"Potencia: {power:P0}", panelTextStyle);
                power = GUILayout.HorizontalSlider(power, 0f, 1f);
                GUILayout.Space(5f);
                GUI.enabled = guiEnabled && turns.CanAim && power > 0f;
                if (GUILayout.Button("Disparar (F5)", GUILayout.Height(32f)))
                    RequestShot();
            }
            else
                GUILayout.Label($"Control derecho · Ángulo: {xrInput.AimYaw:F0}° · Potencia: {shownPower:P0}", panelTextStyle);

            if (views != null)
            {
                GUILayout.Space(6f);
                GUI.enabled = guiEnabled && (turns.CanAim || turns.CanSkipPlanning || turns.State == TurnState.Victory);
                string mode = views.Mode == SpectatorMode.StaticSpectator ? "Espectador fijo" : "Seguir bola";
                if (GUILayout.Button($"Vista de tiro: {mode}", GUILayout.Height(30f)))
                    views.ToggleSpectatorMode();
            }

            GUI.enabled = guiEnabled;
        }

        private string GetStatus()
        {
            var shooter = turns.Shooter;
            if (shooter.IsResetPending)
                return "Reiniciando";
            return turns.State switch
            {
                TurnState.Planning => turns.IsTransitioning ? "Entrando en planificación" : $"Planificación: {Mathf.CeilToInt(turns.PlanningRemaining)} s",
                TurnState.Aiming => AimStatus(),
                TurnState.ShotPreparing => "Preparando tiro",
                TurnState.Moving => "Bola en movimiento",
                TurnState.Settling => "Comprobando reposo",
                TurnState.Victory => "Victoria",
                TurnState.Defeat => "Derrota",
                TurnState.Decision => "Elige cómo continuar en el panel de saque",
                _ => string.Empty
            };
        }

        private string AimStatus()
        {
            if (turns.IsTransitioning)
                return "Cambiando a apuntado";
            if (xrInput == null)
                return "Listo para apuntar";

            var simulator = XRInteractionSimulator.instance;
            if (simulator != null && !XRSimulatorBallView.IsRightControllerSelected(simulator))
                return "Selecciona Right Controller con ] o Tab";
            if (!Application.isFocused)
                return "Haz clic en Game para dar foco";
            if (!xrInput.HasTrackedInput)
                return "Esperando rastreo del visor y control";

            return xrInput.IsGesturing ? "Gira con ←/→ y carga con S" : "Mantén T para iniciar el gesto";
        }

        internal void SetCourseHeading(float heading) => yaw = Mathf.DeltaAngle(0f, heading);

        private Vector3 AimDirection => ShotGestureInterpreter.DirectionAtYaw(Vector3.forward, yaw);

        private void RequestShot()
        {
            if (turns.CanAim && ShotCommand.TryCreate(AimDirection, power, out ShotCommand command))
                ShotRequested?.Invoke(command);
        }

        private void DrawAimIndicator(Vector3 direction, float shownPower)
        {
            float radius = turns.Views != null ? turns.Views.BallRadius : 0.25f;
            float scale = rules is BilliardsRules billiards ? billiards.TablePresentationScale.z : 1f;
            Vector3 start = transform.position + direction * (radius + 0.03f * scale);
            if (turns.Views != null && turns.Views.BallViewActive)
                start.y = Mathf.Min(start.y + radius - 0.08f * scale, previewCamera.transform.position.y - 0.06f * scale);
            Vector3 tip = start + direction * (Mathf.Lerp(0.22f, 1.5f, shownPower) * scale);
            Vector3 wing = Vector3.Cross(Vector3.up, direction) * (0.09f * scale);
            Vector3 arrowBase = tip - direction * (0.15f * scale);

            Color previousColor = GUI.color;
            GUI.color = new Color(0.05f, 0.63f, 0.78f);
            DrawSegment(start, tip);
            DrawSegment(arrowBase + wing, tip);
            DrawSegment(arrowBase - wing, tip);
            GUI.color = previousColor;
        }

        private void DrawSegment(Vector3 from, Vector3 to)
        {
            Vector3 a = previewCamera.WorldToScreenPoint(from);
            Vector3 b = previewCamera.WorldToScreenPoint(to);
            if (a.z <= 0f || b.z <= 0f)
                return;

            Vector2 start = new Vector2(a.x, Screen.height - a.y);
            Vector2 delta = new Vector2(b.x - a.x, a.y - b.y);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
            GUI.DrawTexture(new Rect(start.x, start.y - 1.5f, delta.magnitude, 3f), Texture2D.whiteTexture);
            GUI.matrix = previousMatrix;
        }
#endif
    }
}
