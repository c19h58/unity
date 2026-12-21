using UnityEngine;

public sealed class MarketShopperLook : MonoBehaviour
{
    void Update()
    {
        float time = Time.time;
        float yaw = 28f * Mathf.Sin(time * 0.8f);
        float pitch = 4f * Mathf.Sin(time * 1.3f);
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}
