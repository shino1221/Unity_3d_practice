
using UnityEngine;

namespace MinePrototype
{
    public class MushroomSporeLightScatter : MonoBehaviour
    {
        [Header("Spore Colors")]
        [SerializeField]
        private Color baseSporeColor =
            new Color(0.35f, 0.55f, 0.38f, 0f);

        [SerializeField]
        private Color litSporeColor =
            new Color(0.65f, 0.72f, 0.58f, 0.65f);

        [Header("Light Response")]
        [SerializeField]
        private float lightEffectStrength = 1f;

        [SerializeField]
        private float visibilityThreshold = 0.05f;

        [Header("Update Settings")]
        [SerializeField]
        private float updateInterval = 0.25f;

        [SerializeField]
        private float lightRefreshInterval = 1f;

        [Header("Wall Detection")]
        [SerializeField]
        private bool checkWalls = true;

        private ParticleSystem[] sporeSystems;

        private ParticleSystem.Particle[][] particleBuffers;

        private Light[] sceneLights;

        private float updateTimer;
        private float refreshTimer;

        private void Start()
        {
            FindSceneLights();
            FindSporeSystems();
        }

        private void Update()
        {
            refreshTimer += Time.deltaTime;
            updateTimer += Time.deltaTime;

            if (refreshTimer >= lightRefreshInterval)
            {
                refreshTimer = 0f;
                FindSceneLights();
            }

            if (updateTimer >= updateInterval)
            {
                updateTimer = 0f;

                FindSporeSystems();
                UpdateSporeLighting();
            }
        }

        private void FindSceneLights()
        {
            sceneLights = FindObjectsByType<Light>(
                FindObjectsSortMode.None
            );
        }

        private void FindSporeSystems()
        {
            // 이미 찾은 시스템이 있으면 다시 검색하지 않음
            if (sporeSystems != null &&
                sporeSystems.Length > 0)
                return;

            sporeSystems =
                GetComponentsInChildren<ParticleSystem>(true);

            if (sporeSystems.Length == 0)
                return;

            particleBuffers =
                new ParticleSystem.Particle[sporeSystems.Length][];

            for (int i = 0; i < sporeSystems.Length; i++)
            {
                int maxCount =
                    sporeSystems[i].main.maxParticles;

                particleBuffers[i] =
                    new ParticleSystem.Particle[maxCount];
            }
        }

        private void UpdateSporeLighting()
        {
            if (sceneLights == null ||
                sporeSystems == null)
                return;

            for (int systemIndex = 0;
                 systemIndex < sporeSystems.Length;
                 systemIndex++)
            {
                ParticleSystem ps =
                    sporeSystems[systemIndex];

                if (ps == null || !ps.isPlaying)
                    continue;

                ParticleSystem.Particle[] particles =
                    particleBuffers[systemIndex];

                int count =
                    ps.GetParticles(particles);

                for (int i = 0; i < count; i++)
                {
                    float brightness = 0f;

                    Vector3 particlePosition =
                        particles[i].position;

                    foreach (Light light in sceneLights)
                    {
                        if (light == null ||
                            !light.isActiveAndEnabled)
                            continue;

                        if (light.type != LightType.Point &&
                            light.type != LightType.Spot)
                            continue;

                        Vector3 direction =
                            particlePosition -
                            light.transform.position;

                        float distance = direction.magnitude;

                        if (light.range <= 0f ||
                            distance > light.range ||
                            distance < 0.01f)
                            continue;

                        Vector3 directionNormalized =
                            direction / distance;

                        // Spot Light 방향 검사
                        if (light.type == LightType.Spot)
                        {
                            float angle = Vector3.Angle(
                                light.transform.forward,
                                directionNormalized
                            );

                            float halfAngle =
                                light.spotAngle * 0.5f;

                            if (angle > halfAngle)
                                continue;
                        }

                        // 빛과 포자 사이에 벽이 있는지 검사
                        if (checkWalls)
                        {
                            if (Physics.Raycast(
                                light.transform.position,
                                directionNormalized,
                                distance,
                                Physics.DefaultRaycastLayers,
                                QueryTriggerInteraction.Ignore))
                            {
                                continue;
                            }
                        }

                        float distanceFactor =
                            1f - (distance / light.range);

                        float lightBrightness =
                            distanceFactor;

                        // Spot Light의 조사 방향에 따른 밝기
                        if (light.type == LightType.Spot)
                        {
                            float halfAngle =
                                light.spotAngle * 0.5f;

                            float angle = Vector3.Angle(
                                light.transform.forward,
                                directionNormalized
                            );

                            float angleFactor =
                                1f - (angle / halfAngle);

                            lightBrightness *= angleFactor;
                        }

                        // 조명 강도 반영
                        lightBrightness *=
                            Mathf.Clamp01(light.intensity);

                        brightness = Mathf.Max(
                            brightness,
                            lightBrightness
                        );
                    }

                    brightness *= lightEffectStrength;
                    brightness = Mathf.Clamp01(brightness);

                    // 빛이 거의 닿지 않으면 완전히 투명
                    if (brightness < visibilityThreshold)
                    {
                        particles[i].startColor =
                            new Color(
                                baseSporeColor.r,
                                baseSporeColor.g,
                                baseSporeColor.b,
                                0f
                            );
                    }
                    else
                    {
                        Color sporeColor = Color.Lerp(
                            baseSporeColor,
                            litSporeColor,
                            brightness
                        );

                        sporeColor.a =
                            litSporeColor.a * brightness;

                        particles[i].startColor = sporeColor;
                    }
                }

                ps.SetParticles(particles, count);
            }
        }
    }
}
