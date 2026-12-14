using UnityEngine;
using UnityEngine.InputSystem;

public class ImpulseShotgun : MonoBehaviour
{
    public Camera playerCamera;
    public PrototypePlayer player;
    public float range = 60f;
    public float damage = 50f;
    public float playerImpulse = 13f;
    public float enemyImpulse = 18f;
    public float fireCooldown = 0.35f;
    public float upwardBias = 0.4f;
    public float recoilKick = 5f;
    public WeaponRecoil recoil;

    private float nextFireTime;

    // When the last shot pushed the player. GapBonus uses it to allow one shot over the gap.
    public float LastRecoilTime { get; private set; } = -100f;

    private void Update()
    {
        if (GameMenu.IsOpen || PhotoMode.Active)
            return;

        if (Mouse.current != null &&
            !Cursor.visible &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            Time.time >= nextFireTime)
        {
            Fire();
        }
    }

    private void Fire()
    {
        nextFireTime = Time.time + fireCooldown;

        Vector3 origin = playerCamera.transform.position;
        Vector3 direction = playerCamera.transform.forward;

        Debug.DrawRay(origin, direction * range, Color.cyan, 0.2f);

        if (GameAudio.Instance != null)
            GameAudio.Instance.PlayShot();

        if (GameEffects.Instance != null)
            GameEffects.Instance.MuzzleFlash();

        // Only a hit can hurt something. The push below happens on every
        // shot, so the gun also works over empty space like the gap.
        if (Physics.Raycast(
                origin,
                direction,
                out RaycastHit hit,
                range,
                ~0,
                QueryTriggerInteraction.Ignore))
        {
            HitTarget(hit, direction);
        }

        if (player != null)
        {
            Vector3 recoilDirection =
                (-direction + Vector3.up * upwardBias).normalized;

            player.AddImpulse(recoilDirection * playerImpulse);
            LastRecoilTime = Time.time;
            player.AddCameraKick(recoilKick);
        }

        if (recoil != null)
            recoil.Kick();
    }

    private void HitTarget(RaycastHit hit, Vector3 direction)
    {
        TargetHealth target =
            hit.collider.GetComponentInParent<TargetHealth>();

        if (GameEffects.Instance != null)
            GameEffects.Instance.HitSparks(hit.point, hit.normal, target != null);

        if (target != null && GameAudio.Instance != null)
            GameAudio.Instance.PlayHit();

        if (target != null)
        {
            target.TakeDamage(
                damage,
                direction * enemyImpulse,
                hit.point
            );
        }
        else if (hit.rigidbody != null &&
                 !hit.rigidbody.isKinematic)
        {
            hit.rigidbody.AddForceAtPosition(
                direction * enemyImpulse,
                hit.point,
                ForceMode.Impulse
            );
        }
    }
}
