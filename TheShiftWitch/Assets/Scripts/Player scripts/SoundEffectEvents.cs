using UnityEngine;

public class SoundEffectEvents : MonoBehaviour
{
    Player player;
    public AudioClip[] swordSwipesAudioClips;
    private void Start() {
        player=GetComponent<Player>();
    }
    public void PlaySwordSwing() {

        if (swordSwipesAudioClips.Length > 0) {
            var index = Random.Range(0, swordSwipesAudioClips.Length);
            AudioSource.PlayClipAtPoint(swordSwipesAudioClips[index], player.transform.position, 1);
        }
    }
}
