using UnityEngine;
using UnityEngine.UI;

public class PrototypeHUD : MonoBehaviour
{
    public static PrototypeHUD Instance { get; private set; }

    public Text healthText;
    public Text messageText;
    public Text crosshair;
    public Text dashText;

    private PlayerHealth playerHealth;
    private PrototypePlayer player;
    private float messageTimer;
    private string shownDash;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (playerHealth != null && healthText != null)
        {
            string time = GameMenu.Instance != null
                ? GameMenu.FormatTime(GameMenu.Instance.RunTime)
                : "--:--";

            healthText.text =
                "VECTOR//RUN  |  HP " +
                Mathf.CeilToInt(playerHealth.CurrentHealth) +
                "  |  TIME " + time +
                "  |  HOSTILES " + TargetHealth.AliveCount;
        }

        UpdateDash();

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

    public void SetPlayer(PrototypePlayer playerController)
    {
        player = playerController;
    }

    // One pip per dash charge: bright when ready, dim when spent, with the
    // charge that is currently recharging filling up.
    private void UpdateDash()
    {
        if (player == null || dashText == null)
            return;

        System.Text.StringBuilder pips = new System.Text.StringBuilder("DASH  ");
        float progress = player.DashRechargeProgress;
        bool recharging = false;

        for (int i = 0; i < player.MaxDashCharges; i++)
        {
            if (i < player.DashCharges)
            {
                pips.Append("<color=#0DCCFF>[#]</color>");
            }
            else if (!recharging)
            {
                recharging = true;
                string fill = progress > 0.66f ? "=" : progress > 0.33f ? "-" : ".";
                pips.Append("<color=#7A8CB0>[" + fill + "]</color>");
            }
            else
            {
                pips.Append("<color=#3A4A66>[ ]</color>");
            }
        }

        string result = pips.ToString();

        if (result == shownDash)
            return;

        shownDash = result;
        dashText.text = result;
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
