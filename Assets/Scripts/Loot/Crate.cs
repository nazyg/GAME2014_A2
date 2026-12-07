using UnityEngine;

// supply crate, the player can stand on it or shoot it to get random loot
public class Crate : MonoBehaviour
{
    [SerializeField] private int scoreValue = 10;
    [SerializeField] private GameObject breakEffect;

    private bool broken;

    public void Break()
    {
        if (broken) return;
        broken = true;

        GameSession.AddScore(scoreValue);
        if (breakEffect != null) Instantiate(breakEffect, transform.position, Quaternion.identity);
        SoundManager.PlaySfx(SoundManager.Sound.Crumble);

        // turn off the collider first so the loot falls to the floor and not on top of the crate
        GetComponent<Collider2D>().enabled = false;
        LootDropper loot = GetComponent<LootDropper>();
        if (loot != null) loot.Drop();

        Destroy(gameObject);
    }
}
