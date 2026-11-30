using System.Collections;
using UnityEngine;

public class EnemyBody : MonoBehaviour
{
    private Enemy enemy;
    private MeshRenderer body;
    public AudioClip[]damagedAudioClips;
    public Enemy Enemy { get => enemy; set => enemy = value; }
    private void Start() {
        enemy = GetComponentInParent<Enemy>();
        body = enemy.GetComponent<MeshRenderer>();
    }
    public void SetBodyColor(Color color) {
        //StartCoroutine(ChangeColorTemporarily(color, 0.2f));
        Enemy.TakeDamage(30);
        //if(!enemy.Dead)

            
    }
    IEnumerator ChangeColorTemporarily(Color color, float duration) {
        Color originalColor = body.material.color;
        body.material.color = color;
        yield return new WaitForSeconds(duration);
        body.material.color = originalColor;
    }
    public void HitReactionType(HitBoxType type) {
        switch (type) {
            case HitBoxType.Normal:
                enemy.Anim.Play("HitReaction");
                break;
            case HitBoxType.Magic:
                break;
            case HitBoxType.Heavy:
                enemy.Anim.Play("KnockedBack");
                break;
        }
        enemy.Hitbox.SetActive(false);
        if (damagedAudioClips.Length > 0) {
            var index = Random.Range(0, damagedAudioClips.Length);
            AudioSource.PlayClipAtPoint(damagedAudioClips[index], enemy.transform.position, 1);
        }
    }
}
