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

        if (!Physics.Raycast(
                origin,
                direction,
                out RaycastHit hit,
                range,
                ~0,
                QueryTriggerInteraction.Ignore))
        {
            return;
        }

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

        if (player != null)
        {
            Vector3 recoilDirection =
                (-direction + Vector3.up * upwardBias).normalized;

            player.AddImpulse(recoilDirection * playerImpulse);
            player.AddCameraKick(recoilKick);
        }

        if (recoil != null)
            recoil.Kick();
    }
}
