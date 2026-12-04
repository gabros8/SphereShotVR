using TMPro;
using UnityEngine;

namespace SphereShotVR
{
    [CreateAssetMenu(menuName = "SphereShot VR/Tema de interfaz")]
    public sealed class SpatialUiTheme : ScriptableObject
    {
        [SerializeField] internal TMP_FontAsset font = null;
        [SerializeField] internal Color panel = SpatialUiArt.Surface;
        [SerializeField] internal Color text = SpatialUiArt.Ink;
        [SerializeField] internal Color secondary = SpatialUiArt.Secondary;
        [SerializeField] internal Color accent = SpatialUiArt.Secondary;
        [SerializeField] internal Color action = SpatialUiArt.Secondary;
    }
}
