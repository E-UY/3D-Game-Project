using UnityEngine;

public class TargetHealth : MonoBehaviour
{
    public float maxHealth = 50f;
    public Rigidbody body;

    private float health;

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
            Destroy(gameObject);
    }
}
