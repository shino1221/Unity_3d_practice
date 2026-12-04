
using UnityEngine;
using UnityEngine.Rendering;

public class CameraSporeEnvironment : MonoBehaviour
{
    [Header("카메라 설정")]
    [SerializeField] private Camera targetCamera;

    [Header("포자 개수")]
    [SerializeField] private int targetParticleCount = 40;
    [SerializeField] private int maxParticles = 50;

    [Header("포자 생성 거리")]
    [SerializeField] private float minSpawnDistance = 2f;
    [SerializeField] private float maxSpawnDistance = 20f;

    [Header("포자 관리")]
    [SerializeField] private float checkInterval = 0.5f;
    [SerializeField] private float particleLifetime = 10f;

    [Header("포자 외형")]
    [SerializeField] private float minSize = 0.04f;
    [SerializeField] private float maxSize = 0.09f;
    [SerializeField] private float particleSpeed = 0.02f;

    [Header("기본 포자 색상")]
    [SerializeField]
    private Color baseSporeColor =
    new Color(0.30f, 0.38f, 0.30f, 0.05f);

    private Color litSporeColor =
    new Color(0.65f, 0.78f, 0.52f, 0.8f);

    private ParticleSystem sporeSystem;
    private ParticleSystem.Particle[] particles;

    private float checkTimer;

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        if (targetCamera == null)
        {
            Debug.LogError("카메라를 찾을 수 없습니다.");
            enabled = false;
            return;
        }

        maxParticles = Mathf.Max(1, maxParticles);

        targetParticleCount =
            Mathf.Clamp(targetParticleCount, 1, maxParticles);

        CreateSporeSystem();
        UpdateSpores();
    }

    private void CreateSporeSystem()
    {
        GameObject sporeObject =
            new GameObject("Camera_Spores");

        sporeObject.transform.SetParent(transform, false);

        sporeSystem =
            sporeObject.AddComponent<ParticleSystem>();

        var main = sporeSystem.main;

        main.loop = true;
        main.playOnAwake = false;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.maxParticles = maxParticles;
        main.startLifetime = particleLifetime;
        main.startSpeed = particleSpeed;

        main.startSize =
            new ParticleSystem.MinMaxCurve(minSize, maxSize);

        main.startColor = baseSporeColor;

        var emission = sporeSystem.emission;
        emission.enabled = false;

        // 포자 렌더러 설정
        var particleRenderer =
            sporeSystem.GetComponent<ParticleSystemRenderer>();

        particleRenderer.renderMode =
            ParticleSystemRenderMode.Billboard;

        particleRenderer.shadowCastingMode =
            ShadowCastingMode.Off;

        particleRenderer.receiveShadows = false;

        // URP 파티클 셰이더 설정
        Shader particleShader =
            Shader.Find("Universal Render Pipeline/Particles/Lit");

        if (particleShader != null)
        {
            Material runtimeMaterial =
                new Material(particleShader);

            runtimeMaterial.color = Color.white;

            particleRenderer.material = runtimeMaterial;
        }
        else
        {
            Debug.LogError(
                "URP Particles Unlit 셰이더를 찾을 수 없습니다."
            );
        }

        // 포자 움직임
        var noise = sporeSystem.noise;

        noise.enabled = true;
        noise.strength = 0.12f;
        noise.frequency = 0.2f;
        noise.scrollSpeed = 0.1f;
        noise.damping = true;
        noise.quality = ParticleSystemNoiseQuality.Low;

        particles =
            new ParticleSystem.Particle[maxParticles];

        sporeSystem.Play();
    }

    private void Update()
    {
        checkTimer += Time.deltaTime;

        if (checkTimer < checkInterval)
            return;

        checkTimer = 0f;

        UpdateSpores();
    }

    private void UpdateSpores()
    {
        if (sporeSystem == null || targetCamera == null)
            return;

        int count =
            sporeSystem.GetParticles(particles);

        int removedCount = 0;

        for (int i = 0; i < count; i++)
        {
            Vector3 viewportPosition =
                targetCamera.WorldToViewportPoint(
                    particles[i].position
                );

            bool outsideView =
                viewportPosition.z <= 0f ||
                viewportPosition.x < -0.05f ||
                viewportPosition.x > 1.05f ||
                viewportPosition.y < -0.05f ||
                viewportPosition.y > 1.05f;

            if (outsideView)
            {
                particles[i].remainingLifetime = 0f;
                removedCount++;
            }
        }

        if (removedCount > 0)
        {
            sporeSystem.SetParticles(particles, count);
        }

        int aliveCount = count - removedCount;

        int missingCount =
            targetParticleCount - aliveCount;

        for (int i = 0; i < missingCount; i++)
        {
            SpawnSpore();
        }
    }


    private void SpawnSpore()
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            float viewportX = Random.Range(0f, 1f);
            float viewportY = Random.Range(0f, 1f);

            float distance = Random.Range(
                minSpawnDistance,
                maxSpawnDistance
            );

            Vector3 spawnPosition =
                targetCamera.ViewportToWorldPoint(
                    new Vector3(
                        viewportX,
                        viewportY,
                        distance
                    )
                );

            Vector3 direction =
                spawnPosition - targetCamera.transform.position;

            float spawnDistance = direction.magnitude;

            // 카메라와 포자 사이에 벽이 있는지 검사
            if (Physics.Raycast(
                targetCamera.transform.position,
                direction.normalized,
                out RaycastHit hit,
                spawnDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                // 벽이나 장애물이 있으면 생성하지 않음
                continue;
            }

            ParticleSystem.EmitParams emitParams =
                new ParticleSystem.EmitParams();

            emitParams.position = spawnPosition;

            emitParams.velocity =
                Random.insideUnitSphere * particleSpeed;

            emitParams.startSize =
                Random.Range(minSize, maxSize);

            emitParams.startColor = baseSporeColor;

            sporeSystem.Emit(emitParams, 1);

            return;
        }
    }

}
