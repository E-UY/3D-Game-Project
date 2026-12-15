using UnityEngine;

public class TargetHealth : MonoBehaviour
{
    public float maxHealth = 50f;
    public Rigidbody body;

    private float health;

    // Live count of everything shootable. Used by the win screen.
    public static int AliveCount { get; private set; }

    private void OnEnable() { AliveCount++; }
    private void OnDisable() { AliveCount--; }

    private void Awake()
    {
        if (body == null)
            body = GetComponent<Rigidbody>();
    }

    // Start (not Awake) so maxHealth assigned right after AddComponent is respected.
    private void Start()
    {
        health = maxHealth;
    }

    public void TakeDamage(
        float amount,
        Vector3 force,
        Vector3 hitPoint)
    {
        health -= amount;

        if (body != null)
        {
            body.AddForceAtPosition(
                force,
                hitPoint,
                ForceMode.Impulse
            );
        }

        if (health <= 0f)
        {
            if (GameEffects.Instance != null)
                GameEffects.Instance.DeathBurst(transform.position);

            Destroy(gameObject);
        }
    }
}
