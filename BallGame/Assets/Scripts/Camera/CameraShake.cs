using UnityEngine;
using Unity.Cinemachine;

[RequireComponent(typeof(CinemachineImpulseSource))]
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance
    {
        get;
        private set;
    }

    private CinemachineImpulseSource impulseSource;

    private void Awake()
    {
        Instance = this;

        impulseSource =
            GetComponent<CinemachineImpulseSource>();
    }

    public void Shake(float strength = 1f)
    {
        if (impulseSource == null)
            return;

        impulseSource.GenerateImpulseWithForce(
            Mathf.Max(0f, strength)
        );
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}