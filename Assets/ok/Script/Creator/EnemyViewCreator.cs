using UnityEngine;

public class EnemyViewCreator : Singleton<EnemyViewCreator>
{
    [SerializeField] private EnemyView enemyViewPrefab;
    public EnemyView CreateEnemyView(EnemyData enemyData, Vector3 position, Quaternion rotation)
        => CreateEnemyView(new EnemySpawnConfig(enemyData), position, rotation);

    public EnemyView CreateEnemyView(EnemySpawnConfig config, Vector3 position, Quaternion rotation)
    {
        EnemyView enemyView = Instantiate(enemyViewPrefab, position, rotation);
        enemyView.Setup(config);
        return enemyView;
    }
}