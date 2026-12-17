using UnityEngine;

public class ExplosionEffect : MonoBehaviour
{
    public Sprite[] frames;
    public float frameRate = 12f;

    private SpriteRenderer sr;
    private float timer = 0f;
    private int currentFrame = 0;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null && frames != null && frames.Length > 0)
        {
            sr.sprite = frames[0];
        }
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || sr == null)
        {
            Destroy(gameObject);
            return;
        }

        timer += Time.unscaledDeltaTime;
        float frameDuration = 1f / Mathf.Max(1f, frameRate);

        if (timer >= frameDuration)
        {
            timer -= frameDuration;
            currentFrame++;

            if (currentFrame >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            sr.sprite = frames[currentFrame];
        }
    }
}
