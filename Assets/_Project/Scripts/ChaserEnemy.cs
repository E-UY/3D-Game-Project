using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ChaserEnemy : MonoBehaviour
{
    public Transform target;
    public PlayerHealth playerHealth;
    public float speed = 3.2f;
    public float attackDistance = 1.8f;
    public float attackDamage = 50f;
    public float attackCooldown = 1f;
    public float gravity = -25f;
    public float maxVerticalReach = 2.5f;
    public float edgeDistance = 0.6f;  // how far ahead it looks for floor
    public float maxDrop = 4f;         // it can step down this far, but no farther

    private CharacterController controller;
    private float verticalVelocity;
    private float nextAttackTime;
    private Vector3 lastSafeSpot;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        lastSafeSpot = transform.position;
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

        horizontal = StayOnFloor(horizontal);

        controller.Move(
            (horizontal + Vector3.up * verticalVelocity) * Time.deltaTime
        );

        ReturnIfFallen();
    }

    // Stops at edges. If straight ahead is empty, it tries to walk along the edge.
    private Vector3 StayOnFloor(Vector3 move)
    {
        if (HasFloorAhead(move))
            return move;

        Vector3 sideways = new Vector3(move.x, 0f, 0f);
        if (HasFloorAhead(sideways))
            return sideways;

        Vector3 forward = new Vector3(0f, 0f, move.z);
        if (HasFloorAhead(forward))
            return forward;

        return Vector3.zero;
    }

    private bool HasFloorAhead(Vector3 move)
    {
        Vector3 spot = transform.position +
            move.normalized * edgeDistance +
            move * Time.deltaTime;

        return HasFloorBelow(spot);
    }

    private bool HasFloorBelow(Vector3 spot)
    {
        return Physics.Raycast(
            spot,
            Vector3.down,
            controller.height / 2f + maxDrop,
            ~0,
            QueryTriggerInteraction.Ignore
        );
    }

    // Backup: if it still ends up falling, put it back where it last stood.
    private void ReturnIfFallen()
    {
        if (controller.isGrounded && HasFloorBelow(transform.position))
        {
            lastSafeSpot = transform.position;
        }
        else if (transform.position.y < lastSafeSpot.y - maxDrop - 1f)
        {
            controller.enabled = false;
            transform.position = lastSafeSpot;
            controller.enabled = true;
            verticalVelocity = 0f;
        }
    }
}
