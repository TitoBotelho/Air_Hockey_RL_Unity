using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;

public class AirHockeyEnvController2 : MonoBehaviour
{
    [Header("References")]
    public AgentAirHockey agentBlue;
    public AgentAirHockey agentRed;
    public Rigidbody puckRb;
    public Scoreboard scoreboard;

    [Header("Spawn Points (optional)")]
    public Transform blueSpawn;
    public Transform redSpawn;
    public Transform puckSpawn;

    [Header("Rewards")]
    public float goalReward = 1f;
    public float concedePenalty = -1f;

    [Header("Half-field clamp (XZ)")]
    public bool clampAgentsToHalf = true;
    public Vector2 blueMinXZ = new Vector2(-5f, -10f); // (minX, minZ)
    public Vector2 blueMaxXZ = new Vector2(5f, 0f);    // (maxX, maxZ)
    public Vector2 redMinXZ = new Vector2(-5f, 0f);
    public Vector2 redMaxXZ = new Vector2(5f, 10f);

    [Header("Timed Episode Reset")]
    public bool autoTimeReset = true; // ativado por padrão
    public float episodeDuration = 5f; // Duração em segundos
    [Tooltip("Se true, chama EndEpisode antes de resetar. Se false, apenas reseta sem terminar episódio.")]
    public bool endEpisodeAfterDuration = true;
    float _episodeStartTime;
    // Bloqueio temporário de triggers de gol durante reset
    bool _episodeResetInProgress = false; // evita duplo EndEpisode no mesmo frame
    bool _suppressGoalTriggers = false;   // desativa gols por curto período após reset
    [SerializeField] float goalTriggerSuppressSeconds = 0.25f;

    [Header("Mode")]
    [Tooltip("Se verdadeiro, treina apenas o agente azul (ignora agente vermelho).")]
    public bool singleAgentMode = true;

    Vector3 _blueStart;
    Vector3 _redStart;
    Vector3 _puckStart;

    void Start()
    {
        // Determina posições iniciais caso os spawns não estejam definidos
        _blueStart = blueSpawn ? blueSpawn.position : (agentBlue ? agentBlue.transform.position : Vector3.zero);
        _redStart = redSpawn ? redSpawn.position : (agentRed ? agentRed.transform.position : Vector3.zero);
        _puckStart = puckSpawn ? puckSpawn.position : (puckRb ? puckRb.transform.position : Vector3.zero);

        ResetEnvironment();
    }

    void FixedUpdate()
    {
        if (!clampAgentsToHalf) return;
        if (agentBlue)
        {
            ClampAgentToBounds(agentBlue, blueMinXZ, blueMaxXZ);
        }
        if (!singleAgentMode && agentRed)
        {
            ClampAgentToBounds(agentRed, redMinXZ, redMaxXZ);
        }
    }

    void Update()
    {
        // Verifica tempo de episódio se autoTimeReset estiver ativo
        if (autoTimeReset && Time.time - _episodeStartTime >= episodeDuration)
        {
            if (endEpisodeAfterDuration)
            {
                Debug.Log($"Timer ({episodeDuration}s): EndEpisode + Reset.");
                EndEpisodesAndReset();
            }
            else
            {
                Debug.Log($"Timer ({episodeDuration}s): Reset sem EndEpisode.");
                ResetEnvironment(); // somente reset, sem EndEpisode
            }
        }
    }

    // Exposto para GoalTrigger consultar e evitar reentrada
    public bool IsResettingOrSuppressed()
    {
        return _episodeResetInProgress || _suppressGoalTriggers;
    }

    public void SetAutoTimeReset(bool enabled)
    {
        autoTimeReset = enabled;
        _episodeStartTime = Time.time; // reinicia contagem ao mudar estado
    }

    void ClampAgentToBounds(AgentAirHockey ag, Vector2 minXZ, Vector2 maxXZ)
    {
        var t = ag.transform;
        var rb = ag.GetComponent<Rigidbody>();
        var p = t.position;
        float clampedX = Mathf.Clamp(p.x, minXZ.x, maxXZ.x);
        float clampedZ = Mathf.Clamp(p.z, minXZ.y, maxXZ.y);

        // Se bateu no limite, anula a componente da velocidade que empurra para fora
        if (rb)
        {
            var v = rb.velocity;
            if (p.x <= minXZ.x && v.x < 0f) v.x = 0f;
            if (p.x >= maxXZ.x && v.x > 0f) v.x = 0f;
            if (p.z <= minXZ.y && v.z < 0f) v.z = 0f;
            if (p.z >= maxXZ.y && v.z > 0f) v.z = 0f;
            rb.velocity = v;
        }
        t.position = new Vector3(clampedX, p.y, clampedZ);
    }

    public void GoalScoredBlue()
    {
        if (IsResettingOrSuppressed()) return; // ignora gols durante reset/supressão
        // Blue marcou
        if (agentBlue) agentBlue.AddReward(goalReward);
        if (agentRed) agentRed.AddReward(concedePenalty);
        if (scoreboard) scoreboard.AddBlue();
        Debug.Log($"+1 blue, -1 red");
        EndEpisodesAndReset();
    }

    public void GoalScoredRed()
    {
        if (IsResettingOrSuppressed()) return; // ignora gols durante reset/supressão
        // Red marcou
        if (agentRed) agentRed.AddReward(goalReward);
        if (agentBlue) agentBlue.AddReward(concedePenalty);
        if (scoreboard) scoreboard.AddRed();
        Debug.Log($"+1 red, -1 blue");
        EndEpisodesAndReset();
    }

    void EndEpisodesAndReset()
    {
        if (_episodeResetInProgress) return; // já em reset
        _episodeResetInProgress = true;
        SafeEndEpisode(agentBlue);
        if (!singleAgentMode)
            SafeEndEpisode(agentRed);
        ResetEnvironment();
        _episodeResetInProgress = false;
    }

    void SafeEndEpisode(AgentAirHockey a)
    {
        if (a == null) return;
        if (!a.gameObject.activeInHierarchy || !a.enabled)
        {
            Debug.LogWarning($"Skip EndEpisode em agente inativo: {a.name}");
            return;
        }
        a.EndEpisode();
    }

    public void ResetEnvironment()
    {
        _episodeStartTime = Time.time; // registra início do novo episódio
        // Suprime triggers de gol por um curto tempo e garante que eles não disparem
        if (!_suppressGoalTriggers)
            StartCoroutine(SuppressGoalTriggersFor(goalTriggerSuppressSeconds));

        if (puckRb)
        {
            // Posiciona o puck conforme configuração inicial (não chama em outros caminhos)
            SetPuckPosition();
            // Zera velocidades
            puckRb.velocity = Vector3.zero;
            puckRb.angularVelocity = Vector3.zero;
        }
        if (agentBlue)
        {
            var rbB = agentBlue.GetComponent<Rigidbody>();
            if (rbB) { rbB.velocity = Vector3.zero; rbB.angularVelocity = Vector3.zero; }
            agentBlue.transform.position = _blueStart;
        }
        if (!singleAgentMode && agentRed)
        {
            var rbP = agentRed.GetComponent<Rigidbody>();
            if (rbP) { rbP.velocity = Vector3.zero; rbP.angularVelocity = Vector3.zero; }
            agentRed.transform.position = _redStart;
        }
    }

    IEnumerator SuppressGoalTriggersFor(float seconds)
    {
        _suppressGoalTriggers = true;
        yield return new WaitForSeconds(seconds);
        _suppressGoalTriggers = false;
    }

    // Define posição do puck conforme lado: "blue" -> metade azul (Z [-0.87,0]), "red" -> metade vermelha (Z [0,0.87])
    public void SetPuckPosition(string side)
    {
        if (!puckRb) return;
        float y = _puckStart.y;
        float x = 0f;
        float z;
        if (side == "blue")
        {
            z = Random.Range(-0.87f, 0f);
            x = Random.Range(-0.4f, 0.4f);
        }
        else if (side == "red")
        {
            z = Random.Range(0f, 0.87f);
            x = Random.Range(-0.4f, 0.4f);
        }
        else if (side == "random")
        {
            z = Random.Range(-0.87f, 0.87f);
            x = Random.Range(-0.4f, 0.4f);
        }
        else if (side == "initialRed")
        {
            z = 0.5f;
            x = 0f;
        }
        else
        {
            // fallback: posição inicial
            x = _puckStart.x;
            z = _puckStart.z;
        }
        puckRb.transform.position = new Vector3(x, y, z);
    }

    // Versão sem parâmetro: única fonte de posicionamento no reset
    public void SetPuckPosition()
    {
        // Escolha sua posição inicial padrão aqui (red/blue/random/fallback)
        SetPuckPosition("random");
    }
}
