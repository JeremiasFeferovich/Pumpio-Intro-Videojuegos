using System;
using UnityEngine;

// Anima un huevo en arco parabólico desde su posición actual hasta el nido y avisa al llegar.
public class EggReturnFlight : MonoBehaviour
{
    Vector3 startPos;
    Vector3 targetPos;
    float duration;
    float arcHeight;
    float elapsed;
    Vector3 spinSpeed;
    Action onArrived;
    bool flying;

    public void Launch(Vector3 target, float flightDuration, float height, Action onArrivedCallback)
    {
        startPos = transform.position;
        targetPos = target;
        duration = Mathf.Max(0.01f, flightDuration);
        arcHeight = height;
        onArrived = onArrivedCallback;
        spinSpeed = new Vector3(0f, 540f, 360f);
        elapsed = 0f;
        flying = true;
    }

    void Update()
    {
        if (!flying)
            return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        Vector3 pos = Vector3.Lerp(startPos, targetPos, t);
        pos.y += arcHeight * 4f * t * (1f - t);
        transform.position = pos;
        transform.Rotate(spinSpeed * Time.deltaTime, Space.Self);
        if (t >= 1f)
        {
            flying = false;
            Action callback = onArrived;
            onArrived = null;
            callback?.Invoke();
            Destroy(gameObject);
        }
    }
}
