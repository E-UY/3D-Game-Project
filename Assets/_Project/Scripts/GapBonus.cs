using UnityEngine;

// Two ways across the gap:
//   1. Dash   - the easy way, no bonus.
//   2. Recoil - the hard way, takes extra seconds off the score.
//
// The gap is too wide for jumping alone. So if the player gets across
// without dashing, the shotgun recoil did it.
//
// Only one recoil shot is allowed per crossing. Landing gives the shot back.
public class GapBonus : MonoBehaviour
{
    public PrototypePlayer player;

    public float gapStartZ = 32f;      // where the raised platform ends
    public float gapEndZ = 51f;        // where the exit platform begins
    public float platformHalfWidth = 10f;
    public float platformTop = 3f;     // height of the exit platform

    // A dash this many seconds before leaving the floor still counts as dashing.
    public float dashMemory = 0.5f;

    // A shot this many seconds before leaving the floor is the one shot for the gap.
    public float shotMemory = 0.2f;

    private CharacterController controller;
    private ImpulseShotgun shotgun;
    private float lastFloorTime;
    private int lastDashCharges;
    private float lastDashTime = -100f;
    private float leftFloorTime;
    private bool onArenaSide = true;
    private bool hintShown;

    private void Start()
    {
        controller = player.GetComponent<CharacterController>();
        shotgun = player.GetComponentInChildren<ImpulseShotgun>(true);
        lastDashCharges = player.DashCharges;
    }

    private void Update()
    {
        // One dash less than last frame means the player just dashed.
        if (player.DashCharges < lastDashCharges)
            lastDashTime = Time.time;

        lastDashCharges = player.DashCharges;

        Vector3 position = player.transform.position;

        if (controller.isGrounded && position.z < gapStartZ + 0.5f)
        {
            onArenaSide = true;
            leftFloorTime = Time.time;

            if (!hintShown && position.z > gapStartZ - 6f)
            {
                hintShown = true;
                Say("DASH ACROSS, OR USE ONE RECOIL SHOT FOR A BONUS");
            }
        }

        // Standing on the very edge of the platform counts too.
        float finishZ = controller.isGrounded ? gapEndZ - 0.5f : gapEndZ;

        bool madeIt = position.z > finishZ &&
            position.y > platformTop - 0.5f &&
            Mathf.Abs(position.x) < platformHalfWidth;

        if (onArenaSide && madeIt)
        {
            onArenaSide = false;
            Crossed();
        }

        LimitShots(position);
    }

    // Turns the shotgun off over the gap once its one shot is used.
    private void LimitShots(Vector3 position)
    {
        if (controller.isGrounded)
            lastFloorTime = Time.time;

        bool overExit = position.z > gapEndZ &&
            position.y > platformTop - 0.5f &&
            Mathf.Abs(position.x) < platformHalfWidth;

        bool overGap = !controller.isGrounded &&
            position.z > gapStartZ &&
            !overExit;

        bool shotUsed = shotgun.LastRecoilTime > lastFloorTime - shotMemory;
        bool canShoot = !(overGap && shotUsed);

        if (shotgun.enabled && !canShoot)
            Say("ONE SHOT USED - LAND TO SHOOT AGAIN");

        shotgun.enabled = canShoot;
    }

    private void Crossed()
    {
        bool dashed = lastDashTime > leftFloorTime - dashMemory;

        if (dashed)
        {
            Say("DASH CROSSING");
            return;
        }

        if (GameMenu.Instance != null)
            GameMenu.Instance.AwardRecoilBonus();

        Say("RECOIL BONUS!  " + GameMenu.SecondsSavedByRecoil + " SECONDS SAVED");
    }

    private void Say(string message)
    {
        if (PrototypeHUD.Instance != null)
            PrototypeHUD.Instance.ShowMessage(message);
    }
}
