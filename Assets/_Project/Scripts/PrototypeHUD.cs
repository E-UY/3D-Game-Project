using UnityEngine;
using UnityEngine.UI;

public class PrototypeHUD : MonoBehaviour
{
    public static PrototypeHUD Instance { get; private set; }

    public Text healthText;
    public Text messageText;
    public Text crosshair;

    private PlayerHealth playerHealth;
    private float messageTimer;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (playerHealth != null && healthText != null)
        {
            healthText.text =
                "VECTOR//RUN  |  HP " +
                Mathf.CeilToInt(playerHealth.CurrentHealth);
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;

            if (messageTimer <= 0f &&
                messageText != null)
            {
                messageText.text =
                    "Reach the extraction zone.";
            }
        }
    }

    public void SetPlayerHealth(PlayerHealth health)
    {
        playerHealth = health;
    }

    // sticky = true keeps the message on screen (used for the win message).
    public void ShowMessage(string message, bool sticky = false)
    {
        if (messageText == null)
            return;

        messageText.text = message;
        messageTimer = sticky ? 0f : 4f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
