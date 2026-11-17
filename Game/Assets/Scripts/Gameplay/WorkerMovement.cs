using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class WorkerMovement : MonoBehaviour
        {
            public bool MoveTo(Vector2 destination, float speed)
            {
                transform.position = Vector2.MoveTowards(transform.position, destination, speed * Time.deltaTime);
                return Vector2.Distance(transform.position, destination) <= .04f;
            }
        }
}
