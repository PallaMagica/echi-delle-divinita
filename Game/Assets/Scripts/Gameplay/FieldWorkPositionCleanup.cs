using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Releases per-cell reservations when a field is destroyed.</summary>
    [ExecuteAlways]
    public sealed class FieldWorkPositionCleanup : MonoBehaviour
    {
        private FieldPlot field;
        public void Initialize(FieldPlot owner) { field = owner; }
        private void OnDestroy() { FieldWorkPositions.ReleaseField(field); }
    }
}
