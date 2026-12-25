using UnityEngine;

namespace Echi.Gameplay
{
    internal enum Gesture { Welcome, Cheer, Approve, Disagree }

    internal static class VillageReactions
    {
        // Only a few onlookers respond, nearest first. Never redirect a worker.
        internal static void Nearby(PrototypeBootstrap village, Vector2 focus, Gesture gesture,
            int count, float radius, WorkerController newcomer = null, Petition? group = null)
        {
            if (village.Residents == null || village.Residents.Count == 0) return;
            var chosen = new VillagerVisual[count];
            for (int i = 0; i < count; i++)
            {
                float best = radius * radius;
                foreach (var person in village.Residents)
                {
                    if (person == null || person == newcomer || person.Routine == null ||
                        person.Routine.IsChild || person.Routine.Retired || person.Routine.Resting) continue;
                    float distance = ((Vector2)person.transform.position - focus).sqrMagnitude;
                    if (distance > best || !person.TryGetComponent<VillagerVisual>(out var visual) ||
                        !visual.CanReact || System.Array.IndexOf(chosen, visual) >= 0) continue;
                    if (group == Petition.Farmers && !person.IsFarmer ||
                        group == Petition.Woodcutters && !village.Jobs.IsLumberjack(person)) continue;
                    best = distance;
                    chosen[i] = visual;
                }
                if (chosen[i] == null) break;
                chosen[i].React(gesture, focus, i * .16f);
            }
            if (newcomer != null && !newcomer.Routine.IsChild && newcomer.TryGetComponent<VillagerVisual>(out var arrival))
                arrival.React(Gesture.Welcome, chosen[0] == null ? village.VillageCenter :
                    (Vector2)chosen[0].transform.position, .28f);
        }

        // Columns in villager_reactions.png. -1 returns to the current locomotion frame.
        private const float StepSeconds = .16f;
        internal const float Duration = 7 * StepSeconds;
        private static readonly int[][] Poses = {
            new[] { 0, 1, 2, 1, 2, 1, 0 },
            new[] { 4, 0, 3, 3, 3, 1, 0 },
            new[] { 4, 4, -1, 4, -1, 1, 0 },
            new[] { 5, 5, -1, 5, 5, -1, 6 }
        };
        private static readonly Sprite[,] frames = new Sprite[15, 7];

        internal static Sprite Frame(Gesture gesture, float elapsed, bool hungry, bool farmer, bool era, int stride)
        {
            int step = Mathf.FloorToInt(elapsed / StepSeconds);
            var sequence = Poses[(int)gesture];
            int column = step >= 0 && step < sequence.Length ? sequence[step] : hungry ? 6 : -1;
            if (column < 0) return null;
            int row = (farmer ? 10 : era ? 5 : 0) + stride;
            if (frames[row, column] == null)
            {
                var sheet = Resources.Load<Texture2D>("villager_reactions");
                frames[row, column] = Sprite.Create(sheet, new Rect(column * 16, (14 - row) * 16, 16, 16),
                    new Vector2(.5f, 1f / 16), 16, 0, SpriteMeshType.FullRect);
            }
            return frames[row, column];
        }
    }
}
