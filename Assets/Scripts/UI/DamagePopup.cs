using TMPro;
using UnityEngine;

// Numero flotante de daño: sube y se desvanece, mirando a la camara. Se autodestruye.
public class DamagePopup : MonoBehaviour
{
    [SerializeField] float lifetime = 0.7f;
    [SerializeField] float riseSpeed = 1.6f;

    TMP_Text text;
    float timer;
    Color baseColor;
    Quaternion faceRotation = Quaternion.identity;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        if (text == null)
            text = GetComponentInChildren<TMP_Text>();
        if (Camera.main != null)
            faceRotation = Camera.main.transform.rotation;
    }

    public void Set(int amount)
    {
        if (text == null)
            text = GetComponentInChildren<TMP_Text>();
        if (text != null)
        {
            LevelContrastTheme theme = LevelContrastTheme.Active;
            if (theme != null && theme.overrideDamage)
                text.color = theme.damageTextColor;
            text.text = amount.ToString();
            baseColor = text.color;
        }
        transform.rotation = faceRotation;
    }

    void Update()
    {
        timer += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        transform.rotation = faceRotation;
        if (text != null)
        {
            Color c = baseColor;
            c.a = Mathf.Clamp01(1f - timer / lifetime);
            text.color = c;
        }
        if (timer >= lifetime)
            Destroy(gameObject);
    }
}
