using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerAttributes : MonoBehaviour
{
    protected Rigidbody2D rb;
    protected Collider2D coll;
    protected Animator anim;

    [SerializeField] protected float speed = 8f;
    [SerializeField] protected float jumpForce = 10f;
    [SerializeField] protected LayerMask ground;
    protected bool isJumping = false;

    [SerializeField] protected int hurtForce = 10;

    [SerializeField] protected int cherries = 0;
    [SerializeField] protected int gems = 0;
    [SerializeField] protected int health = 5;
    public HealthUI healthUI;
    public static event Action OnPlayedDied;

    [SerializeField] protected GameObject fireballPrefab;
    [SerializeField] protected Transform fireballSpawnPoint;
    [SerializeField] protected float fireballSpeed = 10f;
    [SerializeField] protected float fireCooldown = 3;
    [SerializeField] protected Text fireCooldownTXT;

    [Header("Cherry Shooting")]
    [SerializeField] protected GameObject cherryProjectilePrefab;
    [SerializeField] protected float cherrySpeed = 14f;
    [SerializeField] protected KeyCode shootCherryKey = KeyCode.F;

    [SerializeField] protected GameObject gameOverScreen;
    [SerializeField] protected AudioClip gameOverSound;
    [SerializeField][Range(0f, 1f)] protected float gameOverVolume = 0.3f;
    [SerializeField] protected GameObject deathExplosionPrefab;
    [SerializeField] protected float deathExplosionDelay = 0.55f;

    protected bool isDead = false;
    private SpriteRenderer playerSpriteRenderer;
    private Coroutine deathCoroutine;

    public Inventory inventoryPrefab;
    Inventory inventory;

    void Start()
    {
        healthUI.SetMaxHearts(5);
        inventory = Instantiate(inventoryPrefab);
    }

    protected virtual void Awake()
    {
        InitAttributes();
    }

    protected void InitAttributes()
    {
        rb = GetComponent<Rigidbody2D>();
        coll = GetComponent<Collider2D>();
        anim = GetComponent<Animator>();
        playerSpriteRenderer = GetComponent<SpriteRenderer>();

        UpdateCherryUI();
    }

    protected virtual void OnEnable()
    {
        OnPlayedDied += GameOverScreen;
        if (gameOverScreen != null)
        {
            gameOverScreen.SetActive(false);
        }
    }

    protected virtual void OnDisable()
    {
        OnPlayedDied -= GameOverScreen;
    }

    void GameOverScreen()
    {
        gameOverScreen.SetActive(true);
        Time.timeScale = 0f;

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.StopBackgroundMusic();
        }

        if (gameOverSound != null)
        {
            AudioSource.PlayClipAtPoint(gameOverSound, Camera.main.transform.position, gameOverVolume);
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayBackgroundMusic(false);
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void BackToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        health -= damage;
        if (health < 0) health = 0;

        if (healthUI != null)
        {
            healthUI.UpdateHearts(health);
        }

        if (health <= 0)
        {
            isDead = true;
            deathCoroutine = StartCoroutine(DeathExplosionRoutine());
        }
    }

    private IEnumerator DeathExplosionRoutine()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        if (coll != null)
        {
            coll.enabled = false;
        }

        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.enabled = false;
        }

        if (deathExplosionPrefab != null)
        {
            Instantiate(deathExplosionPrefab, transform.position, Quaternion.identity);
        }

        SoundEffectManager.Play("Explode");

        yield return new WaitForSecondsRealtime(deathExplosionDelay);

        deathCoroutine = null;
        OnPlayedDied?.Invoke();
    }

    public void AddCherry(int amount)
    {
        cherries += amount;
        UpdateCherryUI();
    }

    public bool ConsumeCherry(int amount = 1)
    {
        if (amount <= 0 || cherries < amount) return false;

        cherries -= amount;
        UpdateCherryUI();
        return true;
    }

    private void UpdateCherryUI()
    {
        if (fireCooldownTXT != null)
        {
            fireCooldownTXT.text = cherries.ToString();
        }
    }

    public void AddGem(int amount)
    {
        gems += amount;
    }

    public void AddHealth(int amount)
    {
        if (health <= 0) return;

        health = Mathf.Min(health + amount, 5);
        healthUI.UpdateHearts(health);
    }

    protected void UpdateFireCooldown()
    {
        if (fireCooldown > 0)
        {
            fireCooldown -= Time.deltaTime;
        }
        else
        {
            fireCooldown = 0;
        }
    }

    protected void ResetFireCooldown(float cooldown = 3f)
    {
        fireCooldown = cooldown;
    }

    public int Health => health;
    public int Cherries => cherries;
    public int Gems => gems;
    public float FireCooldown => fireCooldown;
    public Inventory CurrentInventory => inventory;

    public void ApplyLoadedState(Vector3 position, float facingScaleX, int savedHealth, int savedCherries, int savedGems, float savedFireCooldown)
    {
        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
            deathCoroutine = null;
        }

        isDead = false;
        Time.timeScale = 1f;

        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.enabled = true;
        }

        if (coll != null)
        {
            coll.enabled = true;
        }

        if (rb != null)
        {
            rb.simulated = true;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.linearVelocity = Vector2.zero;
        }

        if (gameOverScreen != null && gameOverScreen.activeSelf)
        {
            gameOverScreen.SetActive(false);
        }

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayBackgroundMusic(false);
        }

        transform.position = position;
        transform.localScale = new Vector3(facingScaleX < 0f ? -1f : 1f, 1f, 1f);

        health = Mathf.Clamp(savedHealth, 1, 5);
        cherries = Mathf.Max(0, savedCherries);
        gems = Mathf.Max(0, savedGems);
        fireCooldown = Mathf.Max(0f, savedFireCooldown);

        if (healthUI != null)
        {
            healthUI.UpdateHearts(health);
        }

        UpdateCherryUI();
    }

    public void AddToInventory(string itemName, Sprite icon, int amount)
    {
        Debug.Log("AddToInventory dipanggil: " + itemName + ", inventory null? " + (inventory == null));

        if (inventory != null)
        {
            inventory.AddItem(itemName, icon, amount);
        }
    }
}

