using UnityEngine;

// Moving hazard. Its motion comes from an AnimationClip (see AnimationFactory);
// this script only handles hurting and shoving the player on contact.
[RequireComponent(typeof(Rigidbody))]
public class LaserGate : MonoBehaviour
{
    public float damage = 50f;
    public float knockback = 14f;
    public float hitCooldown = 0.75f;

    private float nextHitTime;

    private void Awake()
    {
        // A kinematic rigidbody lets a moving trigger detect the
        // player's CharacterController even when the player stands still.
        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void OnTriggerStay(Collider other)
    {
        if (Time.time < nextHitTime || !other.CompareTag("Player"))
            return;

        nextHitTime = Time.time + hitCooldown;

        PrototypePlayer player = other.GetComponent<PrototypePlayer>();

        if (player != null)
        {
            Vector3 away = other.transform.position - transform.position;
            away.y = 0f;

            if (away.sqrMagnitude < 0.01f)
                away = -other.transform.forward;

            player.AddImpulse((away.normalized + Vector3.up * 0.5f).normalized * knockback);
            player.AddCameraKick(-6f);
        }

        PlayerHealth health = other.GetComponent<PlayerHealth>();

        if (health != null)
            health.TakeDamage(damage);

        if (PrototypeHUD.Instance != null)
            PrototypeHUD.Instance.ShowMessage("LASER CONTACT  -" + damage);
    }
}
