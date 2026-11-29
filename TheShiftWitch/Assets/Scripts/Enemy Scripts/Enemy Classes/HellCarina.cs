using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HellCainaEnemy : Enemy
{
    public static readonly List<HellCainaEnemy> ActiveCainas = new List<HellCainaEnemy>();
    private static readonly HashSet<HellCainaEnemy> _attackingCainas = new HashSet<HellCainaEnemy>();

    [Header("Orbit / Circling")]
    [SerializeField] private float orbitRadius = 4.5f;
    [SerializeField] private float orbitAngularSpeedDeg = 50f;
    [SerializeField] private float radiusCorrectionSpeed = 2.5f;
    [SerializeField] private float circleMoveSpeed = 2.8f;

    [Header("Attack Distance Thresholds")]
    [SerializeField] private float slashMaxRange = 2.4f;
    [SerializeField] private float jumpSlamMinRange = 3.0f;
    [SerializeField] private float jumpSlamMaxRange = 6.5f;
    [SerializeField] private float lungeMaxRange = 11.0f;

    [Header("Jump Overhead Slam Targeting")]
    [SerializeField] private float jumpDuration = 0.55f;
    [SerializeField] private float jumpArcHeight = 2.2f;
    [Header("Jump Slam Pacing")]
    [SerializeField] private float jumpSlamCooldown = 6.0f;
    [SerializeField][Range(0f, 1f)] private float jumpSlamChance = 0.35f;
    private float _nextJumpSlamTime;

    [Header("Pacing")]
    [SerializeField] private int maxSimultaneousAttackers = 2;
    [SerializeField] private float attackCooldown = 2.2f;

    private Coroutine _attackRoutine;
    private float _orbitAngleDeg;
    private int _orbitDir = 1;
    private bool _hasAttackToken;
    private bool _isAttacking;
    private bool _lockRotationDuringStrike;
    private float _nextAttackTime;
    private Vector3 _planarVelocity;

    private enum CainaMoveType { Slash, JumpOverheadSlam, Lunge }

    private void OnEnable() {
        if (!PlayerLockOn.Enemies.Contains(this))
            PlayerLockOn.Enemies.Add(this);

        if (!ActiveCainas.Contains(this))
            ActiveCainas.Add(this);

        // Spread initial angles around the player so they form a ring instead of clumping
        int idx = Mathf.Max(0, ActiveCainas.Count - 1);
        _orbitAngleDeg = (idx * 75f + Random.Range(-15f, 15f)) % 360f;
        _orbitDir = (idx % 2 == 0) ? 1 : -1;
    }

    private void OnDisable() {
        ActiveCainas.Remove(this);
        ReleaseAttackToken();
    }

    public override void States() {
        if (Dead || Timelining || Player == null) return;

        // Keep Distance fresh before evaluating states
        Distance = Vector3.Distance(Player.transform.position, transform.position);

        StateSwitch();

        switch (State) {
            case EnemyAiStates.Idle:
            case EnemyAiStates.Chasing:
                CirclePlayer();
                break;

            case EnemyAiStates.Attacking:
                _planarVelocity = Vector3.zero;
                if (!_lockRotationDuringStrike) {
                    FacePlayerSmooth(14f);
                }
                if (_attackRoutine == null) {
                    _attackRoutine = StartCoroutine(ExecuteCainaAttack());
                }
                break;

            case EnemyAiStates.Staggered:
                _planarVelocity = Vector3.zero;
                ReleaseAttackToken();
                break;
        }

        ApplyMovementAndAnimator();
    }

    public override void StateSwitch() {
        if (Timelining || Dead || Hit || State == EnemyAiStates.Staggered) return;
        if (_isAttacking) return;

        bool canAttack = Time.time >= _nextAttackTime && Distance <= lungeMaxRange;
        CainaMoveType chosenMove;

        if (canAttack && TrySelectMove(out chosenMove) && TryAcquireAttackToken()) {
            State = EnemyAiStates.Attacking;
        }
        else {
            ReleaseAttackToken();
            State = Distance > orbitRadius + 2.5f ? EnemyAiStates.Chasing : EnemyAiStates.Idle;
        }
    }

    private bool TrySelectMove(out CainaMoveType move) {
        // 1. Close range -> Grounded Slash
        if (Distance <= slashMaxRange) {
            move = CainaMoveType.Slash;
            return true;
        }

        // 2. Mid-range -> Occasional Jump Overhead Slam (gated by cooldown & chance)
        if (Distance >= jumpSlamMinRange &&
            Distance <= jumpSlamMaxRange &&
            Time.time >= _nextJumpSlamTime &&
            Random.value <= jumpSlamChance) {
            _nextJumpSlamTime = Time.time + jumpSlamCooldown;
            move = CainaMoveType.JumpOverheadSlam;
            return true;
        }

        // 3. Longer range + solo attacker -> Lunge
        if (Distance > slashMaxRange && Distance <= lungeMaxRange && _attackingCainas.Count == 0) {
            move = CainaMoveType.Lunge;
            return true;
        }

        // Otherwise keep circling/closing in until inside slashMaxRange
        move = CainaMoveType.Slash;
        return false;
    }
    /// <summary>
    /// Circles smoothly around the player using a tangent vector + soft radial correction,
    /// avoiding zig-zagging toward a constantly moving target point.
    /// </summary>
    private void CirclePlayer() {
        Vector3 toEnemy = transform.position - Player.transform.position;
        toEnemy.y = 0f;

        if (toEnemy.sqrMagnitude < 0.01f)
            toEnemy = -Player.transform.forward;

        float currentRadius = toEnemy.magnitude;
        Vector3 radialOut = toEnemy / Mathf.Max(currentRadius, 0.001f);

        // Tangent perpendicular to radial vector in XZ plane
        Vector3 tangent = new Vector3(-radialOut.z, 0f, radialOut.x) * _orbitDir;

        // Gently pull toward orbitRadius without snapping or over-steering
        float radiusError = orbitRadius - currentRadius;
        Vector3 radialCorrection = radialOut * Mathf.Clamp(radiusError * radiusCorrectionSpeed, -circleMoveSpeed * 0.75f, circleMoveSpeed * 0.75f);

        Vector3 moveVec = tangent * circleMoveSpeed + radialCorrection;
        if (moveVec.magnitude > circleMoveSpeed * 1.25f)
            moveVec = moveVec.normalized * (circleMoveSpeed * 1.25f);

        _planarVelocity = moveVec;

        // Face movement/orbit direction while circling, keeping readable angle
        FaceDirectionSmooth(moveVec.sqrMagnitude > 0.04f ? moveVec : -radialOut, 9f);
    }

    private IEnumerator ExecuteCainaAttack() {
        _isAttacking = true;
        _lockRotationDuringStrike = false;

        TrySelectMove(out CainaMoveType move);

        // Windup phase: keep rotating to track the player right up to commitment
        float windupTime = 0.45f;
        float elapsed = 0f;
        while (elapsed < windupTime) {
            elapsed += Time.deltaTime;
            FacePlayerSmooth(16f);
            yield return null;
        }

        if (move == CainaMoveType.Slash) {
            FacePlayerImmediate();
            _lockRotationDuringStrike = true;
            Anim?.Play("Overhead"); // or your close slash trigger
            yield return new WaitForSeconds(0.55f);
        }
        else if (move == CainaMoveType.Lunge) {
            FacePlayerImmediate();
            _lockRotationDuringStrike = true;
            Anim?.Play("Lunge");

            float lungeTime = 0.35f;
            float lungeElapsed = 0f;
            Vector3 lungeDir = transform.forward;
            while (lungeElapsed < lungeTime) {
                lungeElapsed += Time.deltaTime;
                _planarVelocity = lungeDir * 11f;
                yield return null;
            }
            _planarVelocity = Vector3.zero;
            yield return new WaitForSeconds(0.25f);
        }
        else if (move == CainaMoveType.JumpOverheadSlam) {
            Anim?.Play("Overhead");
            yield return StartCoroutine(TargetedJumpSlamRoutine());
        }

        _lockRotationDuringStrike = false;
        ReleaseAttackToken();

        // Recovery + cooldown before this Caina attacks again
        yield return new WaitForSeconds(0.6f);
        _nextAttackTime = Time.time + attackCooldown;

        _isAttacking = false;
        _attackRoutine = null;
        State = EnemyAiStates.Idle;
    }

    private IEnumerator TargetedJumpSlamRoutine() {
        Vector3 startPos = transform.position;
        // Target slightly in front of player or directly at player XZ
        Vector3 targetPos = Player.transform.position;
        targetPos.y = startPos.y;

        FaceDirectionSmooth(targetPos - startPos, 20f);
        FacePlayerImmediate();

        float t = 0f;
        Vector3 prevPos = startPos;

        while (t < jumpDuration) {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / jumpDuration);

            // Track player gently during first 65% of the jump so they can still dodge late
            if (u < 0.65f && Player != null) {
                Vector3 liveTarget = Player.transform.position;
                liveTarget.y = startPos.y;
                targetPos = Vector3.Lerp(targetPos, liveTarget, Time.deltaTime * 6f);
                FaceDirectionSmooth(targetPos - transform.position, 14f);
            }

            Vector3 flatPos = Vector3.Lerp(startPos, targetPos, u);
            float arcY = 4f * jumpArcHeight * u * (1f - u);
            Vector3 desiredWorldPos = new Vector3(flatPos.x, startPos.y + arcY, flatPos.z);

            Vector3 delta = desiredWorldPos - transform.position;
            if (CharCon != null && CharCon.enabled) {
                CharCon.Move(delta);
            }
            prevPos = transform.position;
            yield return null;
        }

        // Brief slam impact hold
        _lockRotationDuringStrike = true;
        yield return new WaitForSeconds(0.25f);
    }

    private void ApplyMovementAndAnimator() {
        if (CharCon != null && CharCon.enabled) {
            // During TargetedJumpSlamRoutine, vertical arc is handled directly
            float grav = (!Timelining && !_isAttacking) ? -4f : 0f;
            Vector3 moveDelta = new Vector3(_planarVelocity.x, grav, _planarVelocity.z) * Time.deltaTime;
            CharCon.Move(moveDelta);
        }

        float planarSpeed = new Vector3(_planarVelocity.x, 0f, _planarVelocity.z).magnitude;
        Walk = planarSpeed > 0.15f && !_isAttacking && State != EnemyAiStates.Staggered;

        if (Anim != null) {
            Anim.SetFloat("Distance", Distance);
            Anim.SetBool("Walk", Walk);
        }
    }

    private void FacePlayerSmooth(float turnSpeed) {
        if (Player == null) return;
        FaceDirectionSmooth(Player.transform.position - transform.position, turnSpeed);
    }

    private void FaceDirectionSmooth(Vector3 dir, float turnSpeed) {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0025f) return;
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
    }

    private void FacePlayerImmediate() {
        if (Player == null) return;
        Vector3 dir = Player.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0025f) {
            transform.rotation = Quaternion.LookRotation(dir.normalized);
        }
    }

    private bool TryAcquireAttackToken() {
        if (_hasAttackToken) return true;
        if (_attackingCainas.Count >= maxSimultaneousAttackers) return false;
        _attackingCainas.Add(this);
        _hasAttackToken = true;
        return true;
    }

    private void ReleaseAttackToken() {
        if (!_hasAttackToken) return;
        _attackingCainas.Remove(this);
        _hasAttackToken = false;
    }
}