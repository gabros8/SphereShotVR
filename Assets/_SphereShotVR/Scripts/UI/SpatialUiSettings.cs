using UnityEngine;

namespace SphereShotVR
{
    internal static class SpatialUiSettings
    {
        internal static SpectatorMode? SessionMode { get; private set; }
        internal static SpectatorMode Mode => SessionMode ?? SpectatorMode.StaticSpectator;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() => SessionMode = null;

        internal static void Show(SpatialPanel panel, XRViewCoordinator views, System.Action back)
        {
            panel.Show("Ajustes", DescribeVolume(), SpatialPanelLayout.Settings,
                (DescribeMode(views != null ? views.Mode : Mode), () =>
                {
                    SpectatorMode current = views != null ? views.Mode : Mode;
                    SessionMode = current == SpectatorMode.StaticSpectator ? SpectatorMode.BallFollow : SpectatorMode.StaticSpectator;
                    if (views != null)
                        views.SetSpectatorMode(SessionMode.Value);
                    panel.SetButtonLabel(0, DescribeMode(SessionMode.Value));
                }, "settings"),
                ("Bajar volumen", () => AdjustVolume(panel, -0.1f), "minus"),
                ("Subir volumen", () => AdjustVolume(panel, 0.1f), "plus"),
                ("Volver", back, "back"));
        }

        private static string DescribeMode(SpectatorMode mode) =>
            mode == SpectatorMode.StaticSpectator ? "Vista: Espectador fijo" : "Vista: Seguir bola";

        private static string DescribeVolume() => $"Vista durante el movimiento de la bola.\nVolumen general: {AudioListener.volume:P0}";

        private static void AdjustVolume(SpatialPanel panel, float delta)
        {
            AudioListener.volume = Mathf.Clamp01(Mathf.Round((AudioListener.volume + delta) * 10f) / 10f);
            panel.SetDetails(DescribeVolume());
        }
    }
}
