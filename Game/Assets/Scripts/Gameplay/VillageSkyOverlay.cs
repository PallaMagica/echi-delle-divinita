using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Draw daylight behind every HUD component, including the contextual inspector.</summary>
    public sealed class VillageSkyOverlay : MonoBehaviour
    {
        private PrototypeBootstrap village;
        public void Initialize(PrototypeBootstrap owner) => village = owner;
        private void OnGUI()
        {
            GUI.depth = 100;
            village?.Life?.DrawSky();
        }
    }
}
