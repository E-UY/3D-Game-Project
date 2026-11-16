using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ChaserEnemy : MonoBehaviour
{
    public Transform target;
    public PlayerHealth playerHealth;
    public float speed = 3.2f;
    public float attackDistance = 1.8f;
    public float attackDamage = 12f;
    public float attackCooldown = 1f;
    public float gravity = -25f;
    public float maxVerticalReach = 2.5f;

    private CharacterController controller;
    private float verticalVelocity;
    private float nextAttackTime;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (target == null || controller == null)
            return;

        Vector3 offset = target.position - transform.position;
        Vector3 flatOffset = new Vector3(offset.x, 0f, offset.z);
        float distance = flatOffset.magnitude;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 horizontal = Vector3.zero;

        if (distance > attackDistance)
        {
            Vector3 direction = flatOffset.normalized;
            horizontal = direction * speed;

            if (direction.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(
                    direction,
                    Vector3.up
                );
            }
        }
        else if (Time.time >= nextAttackTime &&
                 Mathf.Abs(offset.y) <= maxVerticalReach)
        {
            nextAttackTime = Time.time + attackCooldown;

            if (playerHealth != null)
                playerHealth.TakeDamage(attackDamage);
        }

        controller.Move(
            (horizontal + Vector3.up * verticalVelocity) * Time.deltaTime
        );
    }
}
