using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Bẫy xoay, có thể di chuyển vòng qua các điểm <c>movePoint</c>.
    /// </summary>
    public sealed class MovingTrap : Trap
    {
        private const float ArriveDistance = 0.25f;

        [SerializeField] private float speed;
        [SerializeField] private float rotationSpeed;
        [SerializeField] private Transform[] movePoint;

        private int _index;

        private void Start()
        {
            if (movePoint.Length > 0) transform.position = movePoint[0].position;
        }

        private void Update()
        {
            if (movePoint.Length == 0)
            {
                transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
                return;
            }

            Vector3 target = movePoint[_index].position;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            if (Vector2.Distance(transform.position, target) < ArriveDistance) _index = (_index + 1) % movePoint.Length;

            float direction = transform.position.x > movePoint[_index].position.x ? 1f : -1f;
            transform.Rotate(0f, 0f, direction * rotationSpeed * Time.deltaTime);
        }
    }
}
