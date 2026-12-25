using UnityEngine;

namespace Echi.Gameplay
{
    // One-shot foreground puff. Loading a completed building never plays it.
    public sealed class ConstructionDust : MonoBehaviour
    {
        private SpriteRenderer artwork;
        private float elapsed;

        internal static void Play(SpriteRenderer building)
        {
            var puff = new GameObject("Construction dust").AddComponent<ConstructionDust>();
            puff.transform.SetParent(building.transform, false);
            puff.artwork = puff.gameObject.AddComponent<SpriteRenderer>();
            puff.artwork.sortingLayerID = building.sortingLayerID;
            puff.artwork.sortingOrder = building.sortingOrder + 1;
            puff.artwork.sprite = ConstructionSite.ArtFrame(10, 0);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            var frame = (int)(elapsed / .08f);
            if (frame >= 6) Destroy(gameObject);
            else artwork.sprite = ConstructionSite.ArtFrame(10, frame);
        }
    }
}
