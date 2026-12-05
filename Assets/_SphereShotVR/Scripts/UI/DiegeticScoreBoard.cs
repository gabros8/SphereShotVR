using TMPro;
using UnityEngine;

namespace SphereShotVR
{
    internal sealed class DiegeticScoreBoard : MonoBehaviour
    {
        private TurnCoordinator turns;
        private TurnRules rules;
        private TextMeshProUGUI data;
        private int lastShots = -1;
        private int lastStrokes = -1;
        private int lastRemaining = -1;
        private bool lastComplete;
        private string lastBilliardsSummary;

        internal static DiegeticScoreBoard Mount(TurnCoordinator turns, TurnRules rules)
        {
            bool billiards = rules is BilliardsRules;
            var board = new GameObject(billiards ? "BilliardsScoreBoard" : "GolfToyScoreBoard",
                typeof(RectTransform), typeof(Canvas), typeof(DiegeticScoreBoard));
            var view = board.GetComponent<DiegeticScoreBoard>();
            view.turns = turns;
            view.rules = rules;
            board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)board.transform;
            rect.sizeDelta = new Vector2(680, 300);
            rect.localScale = Vector3.one * 0.001f;
            Vector3 position = rules is BilliardsRules table
                ? Vector3.Scale(new Vector3(-2.95f, 0.5f, -1.15f), table.TablePresentationScale)
                : new Vector3(2.65f, 1.05f, 2.2f);
            if (billiards)
                rect.localScale *= 0.60f;
            rect.SetPositionAndRotation(position,
                Quaternion.Euler(52f, billiards ? -22f : 22f, 0f));

            var frame = SpatialUiArt.AddImage(rect, billiards ? "Marco de madera" : "Bloque menta");
            frame.color = billiards ? SpatialUiArt.Wood : SpatialUiArt.Mint;
            SpatialUiArt.Round(frame, true);
            SpatialUiArt.Rect(frame.rectTransform, 0, 0, 680, 300);
            var surface = SpatialUiArt.AddImage(rect, billiards ? "Pizarra" : "Frontal amarillo");
            surface.color = billiards ? SpatialUiArt.Deep : SpatialUiArt.Yellow;
            SpatialUiArt.Round(surface, true);
            SpatialUiArt.Rect(surface.rectTransform, 18, 18, 644, 264);
            var stripe = SpatialUiArt.AddImage(rect, "Acento del marcador");
            stripe.color = billiards ? SpatialUiArt.Emerald : SpatialUiArt.Coral;
            SpatialUiArt.Rect(stripe.rectTransform, 28, 31, 9, 238);

            var heading = AddLabel(rect, billiards ? "MARCADOR" : "GOLPES", 44, 35, 56);
            heading.color = billiards ? SpatialUiArt.Gold : SpatialUiArt.Deep;
            view.data = AddLabel(rect, string.Empty, billiards ? 38 : 69, 92, 175);
            view.data.color = billiards ? SpatialUiArt.Ink : SpatialUiArt.Deep;
            return view;
        }

        private static TextMeshProUGUI AddLabel(Transform parent, string text, float size, float y, float height)
        {
            var label = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = text;
            SpatialUiArt.Rect(label.rectTransform, 42, y, 596, height);
            return label;
        }

        private FeelPlayer scoreFeel;

        private void LateUpdate()
        {
            if (turns == null || rules == null)
                return;

            int shots = turns.Shooter.ShotCount;
            int strokes = shots + rules.Penalties;
            BilliardsRules billiards = rules as BilliardsRules;
            int remaining = billiards != null ? billiards.RemainingColoredBalls : -1;
            string summary = billiards != null
                ? $"{remaining}/14 colores · {billiards.PhaseLabel}\nTiros: {shots} · Faltas: {billiards.Penalties}\nTiempo: {billiards.TimeLabel}"
                : null;
            bool complete = turns.State == TurnState.Victory;
            if (shots == lastShots && strokes == lastStrokes && remaining == lastRemaining && complete == lastComplete && summary == lastBilliardsSummary)
                return;

            lastShots = shots;
            lastStrokes = strokes;
            bool scored = lastRemaining >= 0 && remaining >= 0 && remaining < lastRemaining;
            if (scoreFeel != null && remaining > lastRemaining)
            {
                scoreFeel.Stop();
                data.rectTransform.localScale = Vector3.one;
            }
            lastRemaining = remaining;
            lastComplete = complete;
            lastBilliardsSummary = summary;
            data.text = summary ?? $"{strokes}\n{(complete ? "Hoyo completado" : "Meta")}";
            if (scored)
            {
                scoreFeel ??= FeelPlayer.ForScale(data.rectTransform, 0.28f, 1.10f);
                scoreFeel?.Play();
            }
        }
    }
}
