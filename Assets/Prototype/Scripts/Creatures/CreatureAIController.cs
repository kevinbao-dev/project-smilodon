using System.Collections.Generic;
using UnityEngine;

public class CreatureAIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CreatureIdentity identity;
    [SerializeField] private CreatureHealth health;
    [SerializeField] private CreaturePerception perception;
    [SerializeField] private CreatureMotor motor;
    [SerializeField] private CreatureCombat combat;
    [SerializeField] private CreatureAnimator creatureAnimator;

    [Header("Debug")]
    [SerializeField] private bool logDebugInfo = false;

    private CreatureAIState currentState = CreatureAIState.Idle;

    private CreatureIdentity currentTarget;
    private CreatureIdentity currentThreat;

    private float nextDecisionTime;
    private float stateTimer;
    private float aggressionTimer;

    public CreatureAIState CurrentState => currentState;
    public CreatureIdentity CurrentTarget => currentTarget;
    public CreatureIdentity CurrentThreat => currentThreat;

    private CreatureData Data => identity != null
        ? identity.CreatureData
        : null;

    private void Awake()
    {
        if (identity == null)
        {
            identity = GetComponent<CreatureIdentity>();
        }

        if (health == null)
        {
            health = GetComponent<CreatureHealth>();
        }

        if (perception == null)
        {
            perception = GetComponent<CreaturePerception>();
        }

        if (motor == null)
        {
            motor = GetComponent<CreatureMotor>();
        }

        if (combat == null)
        {
            combat = GetComponent<CreatureCombat>();
        }

        if (creatureAnimator == null)
        {
            creatureAnimator = GetComponent<CreatureAnimator>();
        }
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }
    }

    private void Start()
    {
        EnterState(CreatureAIState.Idle);
    }

    private void Update()
    {
        if (Data == null) return;
        if (currentState == CreatureAIState.Dead) return;

        stateTimer -= Time.deltaTime;

        if (Time.time >= nextDecisionTime)
        {
            nextDecisionTime = Time.time + Data.decisionInterval;
            EvaluateSituation();
        }

        TickState();
        UpdateAnimator();
    }

    private void EvaluateSituation()
    {
        if (perception == null) return;

        List<CreaturePerceptionTarget> visibleTargets =
            perception.GetVisibleTargets(Data.detectionRange);

        if (logDebugInfo)
        {
            Debug.Log($"{name} sees {visibleTargets.Count} target(s).");
        }

        CreatureIdentity bestAttackTarget = null;
        CreatureIdentity bestFleeThreat = null;
        CreatureIdentity bestWarnTarget = null;

        float bestAttackScore = float.MinValue;
        float bestFleeScore = float.MinValue;
        float bestWarnScore = float.MinValue;

        foreach (CreaturePerceptionTarget target in visibleTargets)
        {
            if (target.identity == null) continue;
            if (target.identity.CreatureData == null) continue;

            CreatureRelationshipType relationship =
                Data.GetRelationshipTo(target.identity.Faction);

            float proximityScore = Data.detectionRange - target.distance;

            if (logDebugInfo)
            {
                Debug.Log(
                    $"{name} sees {target.identity.DisplayName} | " +
                    $"Faction: {target.identity.Faction} | " +
                    $"Relationship: {relationship} | " +
                    $"Distance: {target.distance}"
                );
            }

            switch (relationship)
            {
                case CreatureRelationshipType.Flee:
                    if (proximityScore > bestFleeScore)
                    {
                        bestFleeScore = proximityScore;
                        bestFleeThreat = target.identity;
                    }
                    break;

                case CreatureRelationshipType.Attack:
                    if (proximityScore > bestAttackScore)
                    {
                        bestAttackScore = proximityScore;
                        bestAttackTarget = target.identity;
                    }
                    break;

                case CreatureRelationshipType.Warn:
                    if (proximityScore > bestWarnScore)
                    {
                        bestWarnScore = proximityScore;
                        bestWarnTarget = target.identity;
                    }
                    break;
            }
        }

        // Priority order:
        // 1. Flee
        // 2. Attack
        // 3. Warn
        // 4. Return home / idle / continue current passive behavior

        if (bestFleeThreat != null)
        {
            currentThreat = bestFleeThreat;
            currentTarget = null;
            EnterState(CreatureAIState.Flee);
            return;
        }

        if (bestAttackTarget != null)
        {
            currentTarget = bestAttackTarget;
            currentThreat = null;

            float distanceToTarget = Vector3.Distance(
                transform.position,
                currentTarget.transform.position
            );

            if (distanceToTarget <= Data.attackRange)
            {
                EnterState(CreatureAIState.Attack);
            }
            else
            {
                EnterState(CreatureAIState.Chase);
            }

            return;
        }

        if (bestWarnTarget != null)
        {
            currentTarget = bestWarnTarget;
            currentThreat = null;

            if (currentState != CreatureAIState.Warn)
            {
                aggressionTimer = 0f;
            }

            EnterState(CreatureAIState.Warn);
            return;
        }

        currentTarget = null;
        currentThreat = null;

        if (motor != null && motor.IsFarFromHome(Data.leashRange))
        {
            EnterState(CreatureAIState.ReturnHome);
        }
    }

    private void TickState()
    {
        switch (currentState)
        {
            case CreatureAIState.Idle:
                TickIdle();
                break;

            case CreatureAIState.Wander:
                TickWander();
                break;

            case CreatureAIState.Graze:
                TickGraze();
                break;

            case CreatureAIState.Warn:
                TickWarn();
                break;

            case CreatureAIState.Flee:
                TickFlee();
                break;

            case CreatureAIState.Chase:
                TickChase();
                break;

            case CreatureAIState.Attack:
                TickAttack();
                break;

            case CreatureAIState.ReturnHome:
                TickReturnHome();
                break;
        }
    }

    private void TickIdle()
    {
        if (stateTimer > 0f) return;

        CreatureAIState nextPassiveState = Random.value > 0.5f
            ? CreatureAIState.Wander
            : CreatureAIState.Graze;

        EnterState(nextPassiveState);
    }

    private void TickGraze()
    {
        if (stateTimer > 0f) return;

        EnterState(CreatureAIState.Wander);
    }

    private void TickWander()
    {
        if (motor == null) return;

        if (!motor.HasDestination)
        {
            Vector3 wanderPoint = motor.GetRandomWanderPoint(Data.wanderRadius);
            motor.SetDestination(wanderPoint);
        }

        motor.MoveToward(
            motor.CurrentDestination,
            Data.walkSpeed,
            Data.wanderPointReachedDistance
        );

        if (motor.HasReachedDestination(Data.wanderPointReachedDistance))
        {
            motor.ClearDestination();
            EnterState(CreatureAIState.Idle);
        }
    }

    private void TickWarn()
    {
        if (currentTarget == null)
        {
            EnterState(CreatureAIState.Idle);
            return;
        }

        float distanceToTarget = Vector3.Distance(
            transform.position,
            currentTarget.transform.position
        );

        if (distanceToTarget > Data.detectionRange)
        {
            currentTarget = null;
            EnterState(CreatureAIState.Idle);
            return;
        }

        aggressionTimer += Time.deltaTime;

        if (motor != null)
        {
            motor.Stop();
            motor.FaceTarget(currentTarget.transform.position);
        }

        if (aggressionTimer >= Data.aggressionDelay)
        {
            EnterState(CreatureAIState.Chase);
        }
    }

    private void TickFlee()
    {
        if (currentThreat == null)
        {
            EnterState(CreatureAIState.Idle);
            return;
        }

        if (motor == null) return;

        float distanceToThreat = Vector3.Distance(
            transform.position,
            currentThreat.transform.position
        );

        if (distanceToThreat >= Data.fleeDistance)
        {
            currentThreat = null;
            EnterState(CreatureAIState.ReturnHome);
            return;
        }

        motor.FleeFrom(
            currentThreat.transform.position,
            Data.runSpeed
        );
    }

    private void TickChase()
    {
        if (currentTarget == null)
        {
            EnterState(CreatureAIState.Idle);
            return;
        }

        if (motor == null)
        {
            EnterState(CreatureAIState.Idle);
            return;
        }

        float distanceFromHome = Vector3.Distance(
            transform.position,
            motor.HomePosition
        );

        if (distanceFromHome > Data.leashRange)
        {
            currentTarget = null;
            EnterState(CreatureAIState.ReturnHome);
            return;
        }

        float distanceToTarget = Vector3.Distance(
            transform.position,
            currentTarget.transform.position
        );

        if (distanceToTarget <= Data.attackRange)
        {
            EnterState(CreatureAIState.Attack);
            return;
        }

        if (combat != null && combat.IsAttacking)
        {
            return;
        }

        motor.MoveToward(
            currentTarget.transform.position,
            Data.runSpeed,
            Data.attackRange
        );
    }

    private void TickAttack()
    {
        if (currentTarget == null)
        {
            EnterState(CreatureAIState.Idle);
            return;
        }

        if (motor == null || combat == null)
        {
            EnterState(CreatureAIState.Idle);
            return;
        }

        float distanceToTarget = Vector3.Distance(
            transform.position,
            currentTarget.transform.position
        );

        if (distanceToTarget > Data.attackRange)
        {
            EnterState(CreatureAIState.Chase);
            return;
        }

        motor.Stop();

        if (!motor.IsFacingTarget(currentTarget.transform.position))
        {
            motor.FaceTarget(currentTarget.transform.position);
            return;
        }

        combat.TryAttack(currentTarget);
    }

    private void TickReturnHome()
    {
        if (motor == null)
        {
            EnterState(CreatureAIState.Idle);
            return;
        }

        motor.MoveToward(
            motor.HomePosition,
            Data.walkSpeed,
            Data.stoppingDistance
        );

        if (motor.HasReachedDestination(Data.stoppingDistance))
        {
            EnterState(CreatureAIState.Idle);
        }
    }

    private void EnterState(CreatureAIState newState)
    {
        if (currentState == newState) return;

        if (logDebugInfo)
        {
            Debug.Log($"{name}: {currentState} -> {newState}");
        }

        currentState = newState;

        switch (newState)
        {
            case CreatureAIState.Idle:
                stateTimer = Random.Range(
                    Data.idleDurationMin,
                    Data.idleDurationMax
                );

                if (motor != null)
                {
                    motor.Stop();
                }

                break;

            case CreatureAIState.Graze:
                stateTimer = Random.Range(
                    Data.idleDurationMin,
                    Data.idleDurationMax
                );

                if (motor != null)
                {
                    motor.Stop();
                }

                break;

            case CreatureAIState.Wander:
                if (motor != null)
                {
                    motor.ClearDestination();
                }

                break;

            case CreatureAIState.Warn:
                aggressionTimer = 0f;

                if (motor != null)
                {
                    motor.Stop();
                }

                break;

            case CreatureAIState.Flee:
                if (motor != null)
                {
                    motor.ClearDestination();
                }

                break;

            case CreatureAIState.Chase:
                if (motor != null)
                {
                    motor.ClearDestination();
                }

                break;

            case CreatureAIState.Attack:
                if (motor != null)
                {
                    motor.Stop();
                }

                break;

            case CreatureAIState.ReturnHome:
                currentTarget = null;
                currentThreat = null;

                if (motor != null)
                {
                    motor.ClearDestination();
                }

                break;

            case CreatureAIState.Dead:
                currentTarget = null;
                currentThreat = null;

                if (motor != null)
                {
                    motor.Stop();
                }

                if (combat != null)
                {
                    combat.ResetCombatState();
                }

                break;
        }
    }

    private void HandleDamaged(DamageInfo damageInfo)
    {
        if (Data == null) return;
        if (currentState == CreatureAIState.Dead) return;

        CreatureIdentity attackerIdentity = damageInfo.attackerIdentity;

        if (attackerIdentity == null) return;
        if (attackerIdentity == identity) return;

        if (Data.fleesWhenDamaged)
        {
            currentThreat = attackerIdentity;
            currentTarget = null;
            EnterState(CreatureAIState.Flee);
            return;
        }

        if (Data.attacksWhenDamaged)
        {
            currentTarget = attackerIdentity;
            currentThreat = null;
            EnterState(CreatureAIState.Chase);
        }
    }

    private void HandleDied(CreatureIdentity deadCreature)
    {
        EnterState(CreatureAIState.Dead);
    }

    private void UpdateAnimator()
    {
        if (creatureAnimator == null || Data == null) return;

        float moveSpeed = 0f;

        switch (currentState)
        {
            case CreatureAIState.Wander:
            case CreatureAIState.ReturnHome:
                moveSpeed = Data.walkSpeed;
                break;

            case CreatureAIState.Chase:
            case CreatureAIState.Flee:
                moveSpeed = Data.runSpeed;
                break;

            default:
                moveSpeed = 0f;
                break;
        }

        creatureAnimator.SetMoveSpeed(moveSpeed);

        bool isAlert =
            currentState == CreatureAIState.Alert ||
            currentState == CreatureAIState.Warn ||
            currentState == CreatureAIState.Chase ||
            currentState == CreatureAIState.Attack ||
            currentState == CreatureAIState.Flee;

        creatureAnimator.SetAlert(isAlert);
    }

    private void OnDrawGizmosSelected()
    {
        CreatureData data = null;

        if (identity != null)
        {
            data = identity.CreatureData;
        }

        if (data == null) return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, data.detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, data.attackRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, data.leashRange);

        if (motor != null && motor.HasDestination)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawSphere(motor.CurrentDestination, 0.25f);
            Gizmos.DrawLine(transform.position, motor.CurrentDestination);
        }
    }
}