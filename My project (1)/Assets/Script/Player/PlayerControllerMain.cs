using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerControllerMain : PlayerAttributes
{
    #region FiniteStateMachine
    private enum State
    { idle, running, jumping, falling, hurt }
    private State state = State.idle;
    #endregion

    protected override void Awake()
    {
        base.Awake();
    }

    private void Update()
    {
        if (Time.deltaTime != 0)
        {
            if (state != State.hurt)
            {
                Movement();
            }
            AnimationState();
            anim.SetInteger("state", (int)state);
        }

        UpdateFireCooldown();

        if (Input.GetKeyDown(KeyCode.E) && fireCooldown == 0)
        {
            ResetFireCooldown(3f);
            ShootFireball();
        }

        if (Input.GetMouseButtonDown(0) && Time.timeScale > 0f)
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                ShootCherry();
            }
        }
    }

    private void Movement()
    {
        float hDirection = Input.GetAxisRaw("Horizontal");

        if (hDirection < 0)
        {
            rb.linearVelocity = new Vector2(-speed, rb.linearVelocity.y);
            transform.localScale = new Vector2(-1, 1);
        }
        else if (hDirection > 0)
        {
            rb.linearVelocity = new Vector2(speed, rb.linearVelocity.y);
            transform.localScale = new Vector2(1, 1);
        }
        else if (Input.GetButtonUp("Horizontal") && isJumping == false)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }
        if (Input.GetButtonDown("Jump") && coll.IsTouchingLayers(ground))
        {
            SoundEffectManager.Play("Jump");
            Jump();
        }
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        state = State.jumping;
        isJumping = true;
    }

    private void AnimationState()
    {
        if (state == State.jumping)
        {
            if (rb.linearVelocity.y < .3f)
            {
                state = State.falling;
            }
        }
        else if (state == State.falling)
        {
            if (coll.IsTouchingLayers(ground))
            {
                state = State.idle;
                isJumping = false;
            }
        }
        else if (state == State.hurt)
        {
            if (Mathf.Abs(rb.linearVelocity.x) < .1f)
            {
                state = State.idle;
            }
        }
        else if (Mathf.Abs(rb.linearVelocity.x) > 2f)
        {
            state = State.running;
        }
        else
        {
            state = State.idle;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Collectable"))
        {
            Debug.Log("Kena collectable: " + collision.name);
            SpriteRenderer sr = collision.GetComponentInChildren<SpriteRenderer>();
            Sprite icon = sr != null ? sr.sprite : null;

            if (collision.name.Contains("Cherry"))
            {
                AddCherry(1);
            }
            else if (collision.name.Contains("Heart"))
            {
                AddHealth(1);
            }
            else if (collision.name.Contains("Gem"))
            {
                AddGem(1);
                AddToInventory("Gem", icon, 1);
            }
            SoundEffectManager.Play("Pickup");
            collision.gameObject.SetActive(false);
        }
    }

    public void ResetControlState()
    {
        state = State.idle;
        isJumping = false;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        if (anim != null)
        {
            anim.SetInteger("state", (int)state);
        }
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Enemy"))
        {
            Enemy enemy = other.gameObject.GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) return;

            if (state == State.falling && enemy.canBeStomped)
            {
                enemy.JumpedOn();
                Jump();
            }
            else
            {
                state = State.hurt;
                if (other.gameObject.transform.position.x > transform.position.x)
                {
                    rb.linearVelocity = new Vector2(-hurtForce, rb.linearVelocity.y);
                    TakeDamage(1);
                    SoundEffectManager.Play("Hurt");
                }
                else
                {
                    rb.linearVelocity = new Vector2(hurtForce, rb.linearVelocity.y);
                    TakeDamage(1);
                    SoundEffectManager.Play("Hurt");
                }
            }
        }
    }

    private void ShootFireball()
    {
        GameObject fireball = Instantiate(fireballPrefab, fireballSpawnPoint.position, Quaternion.identity);
        Rigidbody2D rb = fireball.GetComponent<Rigidbody2D>();

        rb.linearVelocity = new Vector2(fireballSpeed * transform.localScale.x, 0);
        fireball.transform.localScale = new Vector2(transform.localScale.x, 1);

        Destroy(fireball, 2.5f);
    }

    private void ShootCherry()
    {
        if (cherryProjectilePrefab == null) return;
        if (!ConsumeCherry(1)) return;

        Vector2 shootDir = GetMouseAimDirection();
        Vector3 spawnPos = transform.position + (Vector3)(shootDir * 0.6f);
        spawnPos.z = 0f;

        GameObject cherryObj = Instantiate(cherryProjectilePrefab, spawnPos, Quaternion.identity);

        Rigidbody2D cherryRb = cherryObj.GetComponent<Rigidbody2D>();
        if (cherryRb != null)
        {
            cherryRb.linearVelocity = shootDir * cherrySpeed;
        }

        SoundEffectManager.Play("Jump");
    }

    private Vector2 GetMouseAimDirection()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 mouseScreenPos = Input.mousePosition;
            mouseScreenPos.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
            Vector3 mouseWorldPos = cam.ScreenToWorldPoint(mouseScreenPos);
            Vector2 dir = (Vector2)mouseWorldPos - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                return dir.normalized;
            }
        }

        float facing = transform.localScale.x >= 0f ? 1f : -1f;
        return new Vector2(facing, 0f);
    }
}
