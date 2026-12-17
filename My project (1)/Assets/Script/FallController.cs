using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class FallController : MonoBehaviour
{

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            PlayerAttributes player = collision.GetComponent<PlayerAttributes>();
            if (player != null)
            {
                player.TakeDamage(5);
            }
        }
    }
}
