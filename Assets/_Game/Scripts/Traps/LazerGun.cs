using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Súng laser xoay theo người chơi: hiện tia cảnh báo <c>timeToFire</c> giây rồi bắn laser <c>timeFireOff</c> giây, lặp lại.
    /// Laser chính chạm người chơi thì người chơi chết sau 0.1 giây.
    /// </summary>
    public sealed class LazerGun : MonoBehaviour
    {
        private const float KillDelaySeconds = 0.1f;
        private const float MaxBeamLength = 100f;

        [SerializeField] private Transform fireWarningPoint;
        [SerializeField] private Transform fireLaserPoint;
        [SerializeField] private float speedRotate;

        [Header("Use Laser")]
        [SerializeField] private bool useLaser;
        [SerializeField] private LineRenderer lineWarning;
        [SerializeField] private LineRenderer[] lineLasers;
        [Space]
        [SerializeField] private GameObject endVFXPrefab;
        [Space]
        [SerializeField] private float timeToFire;
        [SerializeField] private float timeFireOff;
        [Space]
        [SerializeField] private AnimationCurve curve;
        [SerializeField] private bool noShake;

        private Transform _player;
        private GameObject _endVfx;
        private bool _killPending;

        private void Start()
        {
            GameController game = GameController.Instance;
            _player = game.Player.transform;
            _endVfx = game.Spawn(endVFXPrefab, fireLaserPoint.position, Quaternion.identity);
            if (_endVfx != null) _endVfx.SetActive(false);

            lineWarning.gameObject.SetActive(false);
            SetLasersActive(false);
            if (useLaser) FireLoopAsync(destroyCancellationToken).Forget();
        }

        private void Update()
        {
            Vector2 direction = _player.position - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.AngleAxis(angle, Vector3.forward), speedRotate * Time.deltaTime);

            if (lineWarning.gameObject.activeSelf)
            {
                UpdateBeam(lineWarning, fireWarningPoint, false);
                return;
            }

            for (int i = 0; i < lineLasers.Length; i++)
            {
                if (lineLasers[i].gameObject.activeSelf) UpdateBeam(lineLasers[i], fireLaserPoint, i == 0);
            }
        }

        private void UpdateBeam(LineRenderer line, Transform origin, bool canKill)
        {
            line.SetPosition(0, origin.position);
            RaycastHit2D hit = Physics2D.Raycast(origin.position, origin.right);
            Vector3 end = hit.collider != null ? (Vector3)hit.point : origin.position + origin.right * MaxBeamLength;
            line.SetPosition(1, end);

            if (_endVfx != null) _endVfx.transform.SetPositionAndRotation(end, origin.rotation);
            if (canKill && hit.collider != null && hit.collider.CompareTag("Player")) KillAsync().Forget();
        }

        private async UniTaskVoid KillAsync()
        {
            if (_killPending) return;
            _killPending = true;
            bool cancelled = await UniTask.Delay(TimeSpan.FromSeconds(KillDelaySeconds), cancellationToken: destroyCancellationToken).SuppressCancellationThrow();
            if (!cancelled) GameController.Instance.KillPlayer();
            _killPending = false;
        }

        private async UniTaskVoid FireLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                UpdateBeam(lineWarning, fireWarningPoint, false);
                lineWarning.gameObject.SetActive(true);
                SetLasersActive(false);
                if (await UniTask.Delay(TimeSpan.FromSeconds(timeToFire), cancellationToken: token).SuppressCancellationThrow()) return;

                lineWarning.gameObject.SetActive(false);
                for (int i = 0; i < lineLasers.Length; i++) UpdateBeam(lineLasers[i], fireLaserPoint, i == 0);
                SetLasersActive(true);
                if (_endVfx != null) _endVfx.SetActive(true);
                if (!noShake) GameController.Instance.Shake(timeFireOff, curve);
                if (await UniTask.Delay(TimeSpan.FromSeconds(timeFireOff), cancellationToken: token).SuppressCancellationThrow()) return;

                if (_endVfx != null) _endVfx.SetActive(false);
            }
        }

        private void SetLasersActive(bool active)
        {
            foreach (LineRenderer laser in lineLasers) laser.gameObject.SetActive(active);
        }
    }
}
