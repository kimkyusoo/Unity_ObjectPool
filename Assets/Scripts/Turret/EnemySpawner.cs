using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace TurretDemo
{
    /// <summary>
    /// 랜덤 SpawnPoint에서 Enemy를 생성하고 최대 개수를 관리합니다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private GameObject enemyPrefab;

        [SerializeField]
        [Tooltip("랜덤 생성 위치 목록.")]
        private Transform[] spawnPoints;

        [SerializeField]
        [Tooltip("생성된 Enemy의 부모(선택).")]
        private Transform enemyRoot;

        [Header("Spawn Settings")]
        [SerializeField]
        [Min(1)]
        private int initialSpawnCount = 4;

        [SerializeField]
        [Min(1)]
        private int maxAliveCount = 8;

        [SerializeField]
        [Min(0.1f)]
        private float spawnIntervalSeconds = 1f;

        [SerializeField]
        [Tooltip("생성 시 Turret 중앙점을 향하도록 forward를 배치합니다.")]
        private Transform lookAtCenter;

        [SerializeField]
        [Min(0.1f)]
        private float enemyMoveSpeedUnitsPerSecond = 5f;

        [SerializeField]
        [Min(0.1f)]
        private float enemyLifeTimeSeconds = 10f;

        private float nextSpawnTimeSeconds;

        private ObjectPool<GameObject> enemyPool;

        private void Awake()
        {
            enemyPool = new ObjectPool<GameObject>(
            createFunc: CreateEnemy,
            actionOnGet: OnGet,
            actionOnRelease: OnRelease,
            actionOnDestroy: OnDestroyEnemy,
            collectionCheck: true, // helps catch double-release mistakes
            defaultCapacity: initialSpawnCount,
            maxSize: maxAliveCount
        );
        }

        private void Start()
        {
            for (int spawnIndex = 0; spawnIndex < initialSpawnCount; spawnIndex++)
            {
                if (!TrySpawnOneEnemy())
                {
                    break;
                }
            }
        }

        private void Update()
        {
            if (Time.time < nextSpawnTimeSeconds)
            {
                return;
            }

            if (enemyPool.CountActive >= maxAliveCount)
            {
                return;
            }

            if (TrySpawnOneEnemy())
            {
                nextSpawnTimeSeconds = Time.time + spawnIntervalSeconds;
            }
        }

        private GameObject CreateEnemy()
        {
            GameObject enemy = Instantiate(enemyPrefab, enemyRoot);

            var mover = enemy.GetComponent<EnemyLinearMover>();
            if (mover != null) mover.SetManagedPool(enemyPool);

            enemy.SetActive(false);

            return enemy;
            
        }

        private void OnGet(GameObject enemy)
        {
            enemy.SetActive(true);
        }

        private void OnRelease(GameObject enemy)
        {
            enemy.SetActive(false);
        }

        private void OnDestroyEnemy(GameObject enemy)
        {
            Destroy(enemy);
        }

        private bool TrySpawnOneEnemy()
        {
            if (enemyPrefab == null || spawnPoints == null || spawnPoints.Length == 0)
            {
                return false;
            }

            Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
            if (spawnPoint == null)
            {
                return false;
            }

            GameObject spawned = enemyPool.Get();

            spawned.transform.position = spawnPoint.position;
            Quaternion rotation = spawnPoint.rotation;

            if (lookAtCenter != null)
            {
                Vector3 toCenter = lookAtCenter.position - spawnPoint.position;
                if (toCenter.sqrMagnitude > 1e-8f)
                {
                    rotation = Quaternion.LookRotation(toCenter.normalized, Vector3.up);
                }
            }
            spawned.transform.rotation = rotation;

            EnemyLinearMover mover = spawned.GetComponent<EnemyLinearMover>();
            if (mover != null)
            {
                mover.Initialize(enemyMoveSpeedUnitsPerSecond, enemyLifeTimeSeconds);
            }
            return true;
        }
    }
}
