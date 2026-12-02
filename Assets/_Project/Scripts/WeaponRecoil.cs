using UnityEngine;

// Procedural viewmodel animation: the shotgun snaps back and tilts up
// when fired, then springs back to rest.
public class WeaponRecoil : MonoBehaviour
{
    public float kickBack = 0.18f;
    public float kickUpDegrees = 18f;
    public float returnSpeed = 10f;

    private Vector3 restPosition;
    private Quaternion restRotation;
    private float recoilAmount;

    private void Start()
    {
        restPosition = transform.localPosition;
        restRotation = transform.localRotation;
    }

    public void Kick()
    {
        recoilAmount = 1f;
    }

    private void Update()
    {
        recoilAmount = Mathf.MoveTowards(recoilAmount, 0f, returnSpeed * Time.deltaTime);

        // Ease-out so the snap is fast and the return is smooth.
        float t = recoilAmount * recoilAmount;

        transform.localPosition = restPosition + Vector3.back * (kickBack * t);
        transform.localRotation = restRotation * Quaternion.Euler(-kickUpDegrees * t, 0f, 0f);
    }
}
