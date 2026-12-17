using System.Collections;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    protected Animator anim;
    protected Rigidbody2D rb;
    protected Collider2D col;
    protected SpriteRenderer sr;
    private Color originalColor = Color.white;
    private Coroutine flashCoroutine;

    [Header("Health Settings")]
    [Tooltip("Jumlah hit yang dibutuhkan untuk membunuh enemy ini.")]
    [Min(1)]
    public int Health = 1;

    [Tooltip("Apakah enemy ini bisa dibunuh/diserang dengan cara diinjak.")]
    public bool canBeStomped = true;

    public bool IsDead { get; protected set; }

    protected int initialHealth;
    protected Vector3 spawnPosition;
    protected RigidbodyConstraints2D initialConstraints;

    protected virtual void Start()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();

        if (sr != null)
        {
            originalColor = sr.color;
        }

        if (Health < 1)
        {
            Health = 1;
        }

        initialHealth = Health;
        spawnPosition = transform.position;

        if (rb != null)
        {
            initialConstraints = rb.constraints;
        }
    }

    public bool JumpedOn()
    {
        if (IsDead) return true;

        Health -= 1;

        if (Health > 0)
        {
            SoundEffectManager.Play("Hurt");
            TriggerHitFlash();
            return false;
        }

        Health = 0;
        Die();
        return true;
    }

    public void Damaged()
    {
        JumpedOn();
    }

    protected virtual void Die()
    {
        IsDead = true;

        if (col != null)
        {
            col.enabled = false;
        }

        if (anim != null)
        {
            anim.SetTrigger("Death");
        }

        SoundEffectManager.Play("Explode");

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }
    }

    public void Death()
    {
        gameObject.SetActive(false);
    }

    private void TriggerHitFlash()
    {
        if (sr == null || !gameObject.activeInHierarchy) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        sr.color = Color.red;
        yield return new WaitForSeconds(0.15f);
        if (sr != null)
        {
            sr.color = originalColor;
        }
        flashCoroutine = null;
    }

    public virtual void ApplySaveState(bool alive, int savedHealth, Vector3 savedPosition)
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        if (sr != null)
        {
            sr.color = originalColor;
        }

        transform.position = savedPosition;
        Health = Mathf.Max(alive ? 1 : 0, savedHealth);
        IsDead = !alive;

        gameObject.SetActive(alive);

        if (col != null)
        {
            col.enabled = alive;
        }

        if (rb != null)
        {
            rb.constraints = initialConstraints;
            rb.linearVelocity = Vector2.zero;
        }

        if (alive && anim != null)
        {
            anim.Rebind();
            anim.Update(0f);
        }
    }
}
