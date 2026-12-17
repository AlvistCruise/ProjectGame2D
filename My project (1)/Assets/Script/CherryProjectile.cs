using UnityEngine;

public class CherryProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 3f;
    private bool hasHit = false;

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        if (other.CompareTag("Enemy"))
        {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                hasHit = true;
                enemy.Damaged();
                Destroy(gameObject);
            }
        }
        else if (other.CompareTag("Ground"))
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }
}
