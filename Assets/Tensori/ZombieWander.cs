using UnityEngine;
using UnityEngine.AI;

public class ZombieWalkWander : MonoBehaviour
{
    [Header("遊蕩設定")]
    public float wanderRadius = 10f;
    public float wanderInterval = 3f;
    public float moveSpeed = 2.0f;
    public float turnSpeed = 5f;

    private NavMeshAgent agent;
    private Animator animator;
    private float timer;
    private Vector3 targetPosition;
    private bool useNavMesh = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        if (agent != null && agent.isOnNavMesh)
        {
            useNavMesh = true;
            agent.speed = moveSpeed;
        }

        PickNewDestination();
    }

    void Update()
    {
        timer += Time.deltaTime;
        float currentSpeed = 0f;

        if (useNavMesh && agent != null && agent.isOnNavMesh)
        {
            currentSpeed = agent.velocity.magnitude;

            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f || timer >= wanderInterval)
            {
                PickNewDestination();
            }
        }
        else
        {
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.04f)
            {
                Quaternion targetRot = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
                transform.position += transform.forward * moveSpeed * Time.deltaTime;
                currentSpeed = moveSpeed;
            }

            if (direction.sqrMagnitude <= 0.25f || timer >= wanderInterval)
            {
                PickNewDestination();
            }
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", currentSpeed);
        }
    }

    void PickNewDestination()
    {
        timer = 0f;

        Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;
        Vector3 candidate = new Vector3(
            transform.position.x + randomCircle.x,
            transform.position.y,
            transform.position.z + randomCircle.y
        );

        if (useNavMesh && agent != null && agent.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(candidate, out hit, wanderRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                return;
            }
        }

        targetPosition = candidate;
    }
}