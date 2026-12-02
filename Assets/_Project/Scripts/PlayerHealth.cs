using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float killHeight = -20f;
    public Vector3 respawnPoint;

    public float CurrentHealth { get; private set; }

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Update()
    {
        // Falling off the map used to fall forever.
        if (transform.position.y < killHeight)
            Respawn("OUT OF BOUNDS");
    }

    public void TakeDamage(float amount)
    {
        CurrentHealth -= amount;

        if (CurrentHealth <= 0f)
            Respawn("SYSTEM RESET");
    }

    private void Respawn(string message)
    {
        CharacterController controller =
            GetComponent<CharacterController>();

        // A CharacterController overrides direct transform changes
        // unless it is disabled while teleporting.
        if (controller != null)
            controller.enabled = false;

        transform.position = respawnPoint;

        if (controller != null)
            controller.enabled = true;

        CurrentHealth = maxHealth;

        if (GameMenu.Instance != null)
            GameMenu.Instance.RegisterDeath();

        PrototypePlayer player = GetComponent<PrototypePlayer>();

        if (player != null)
            player.ResetMotion();

        if (PrototypeHUD.Instance != null)
            PrototypeHUD.Instance.ShowMessage(message);
    }
}
