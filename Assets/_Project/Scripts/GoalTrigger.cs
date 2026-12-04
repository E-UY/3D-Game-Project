using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    private bool completed;

    private void OnTriggerEnter(Collider other)
    {
        if (completed || !other.CompareTag("Player"))
            return;

        completed = true;

        if (PrototypeHUD.Instance != null)
        {
            PrototypeHUD.Instance.ShowMessage(
                "EXTRACTION COMPLETE",
                true
            );
        }

        if (GameMenu.Instance != null)
            GameMenu.Instance.ShowWin();
    }
}
