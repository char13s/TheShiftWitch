using System.ComponentModel;
using UnityEngine;

public class AnimationEvents : MonoBehaviour
{
    [Header("Hitboxes")]
    [SerializeField] private GameObject hitbox;
    [SerializeField] private GameObject parrybox;
    [SerializeField] private GameObject dodgebox;
    [SerializeField] private GameObject hurtBox;
    [Header("Footstep stuff")]
    public AudioClip LandingAudioClip;
    public AudioClip[] FootstepAudioClips;
    [Range(0, 1)] public float FootstepAudioVolume = 0.5f;
    Player player;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        player = GetComponent<Player>();
        AttackState.disableHitbox += DeactivateHitbox;
    }
    private void OnDisable() {
        AttackState.disableHitbox -= DeactivateHitbox;
    }
    public void ActivateHitbox() {
        hitbox.GetComponent<Hitbox>().Type = HitBoxType.Normal;
        hitbox.SetActive(true);
    }
    public void ActivateStrongHitBox() {
        hitbox.GetComponent<Hitbox>().Type = HitBoxType.Heavy;
        hitbox.SetActive(true);
    }
    public void DeactivateHitbox() {
        hitbox.SetActive(false);
    }
    public void Parry() {
        parrybox.SetActive(true);
    }
    public void Dodge() {
        dodgebox.SetActive(true);
    }
    public void CancelParry() {
        parrybox?.SetActive(false);
    }
    public void CancelDodge() {
        dodgebox?.SetActive(false);
    }
    public void ActivateHurtBox() {
        hurtBox.SetActive(true);
    }
    public void DeactivateHurtBox() {
        hurtBox.SetActive(false);
    }
    public void PlayFootstep() {

        if (FootstepAudioClips.Length > 0) {
            var index = Random.Range(0, FootstepAudioClips.Length);
            AudioSource.PlayClipAtPoint(FootstepAudioClips[index], player.transform.position, FootstepAudioVolume);
        }

    }
    public void PLayLand() {

        AudioSource.PlayClipAtPoint(LandingAudioClip, transform.TransformPoint(player.transform.position), FootstepAudioVolume);

    }
}
