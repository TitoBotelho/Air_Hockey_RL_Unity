using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;

public class AirHockeyEnvController : MonoBehaviour
{
    [Header("References")]
    public AgentAirHockey agentBlue;
    public AgentAirHockey agentRed;
    public Rigidbody puckRb;
    public Scoreboard scoreboard;



    [Header("Rewards")]
    public float goalReward = 1f;
    public float concedePenalty = -1f;

    [Header("Half-field clamp (XZ)")]
    public bool clampAgentsToHalf = true;


    [Header("Timed Episode Reset")]
    [Tooltip("Liga/desliga o timer de episódio.")]
    public bool autoTimeReset = true;
    [Tooltip("Duração do episódio em segundos quando o timer está ligado.")]
    public float episodeDuration = 5f;
    [Tooltip("Se true, chama EndEpisode antes de resetar. Se false, apenas reseta sem terminar episódio.")]
    public bool endEpisodeAfterDuration = true;
    float _episodeStartTime;
   
    [SerializeField] float goalTriggerSuppressSeconds = 0.25f;

    [Header("Mode")]
    [Tooltip("Se verdadeiro, treina apenas o agente azul (ignora agente vermelho).")]
    public bool singleAgentMode = true;

    // Novo: lado inicial configurável para o puck
    public enum StartSide { Blue, Red, Random, Spawn }
    [Header("Initial Puck Side on Reset")]
    public StartSide initialPuckSide = StartSide.Random;


    void Start()
    {
        ResetEnvironment();
    }

    void FixedUpdate()
    {
        if (!clampAgentsToHalf) return;
        if (agentBlue)
        {
            ClampAgentToBounds(agentBlue);
        }
        // Sempre clampa o Red, mesmo em singleAgentMode
        if (agentRed)
        {
            ClampAgentToBounds(agentRed);
        }
    }

    void Update()
    {
        // Verifica tempo de episódio se autoTimeReset estiver ativo
        if (autoTimeReset && Time.time - _episodeStartTime >= episodeDuration)
        {
            if (endEpisodeAfterDuration)
            {
                if (agentBlue) agentBlue.EndEpisode();
                if (agentRed) agentRed.EndEpisode();
            }
            Debug.Log($"Timer ({episodeDuration}s): EndEpisode + Reset.");
            ResetEnvironment();

        }
    }


    public void SetAutoTimeReset(bool enabled)
    {
        autoTimeReset = enabled;
        _episodeStartTime = Time.time; // reinicia contagem ao mudar estado
    }

    void ClampAgentToBounds(AgentAirHockey ag)
    {
        var t = ag.transform;
        var rb = ag.GetComponent<Rigidbody>();
        var p = t.position;

        // Clampe simplificado: separa pelo eixo Z em metade do campo
        // - Red: Z mínimo = 0 (não pode entrar no Z negativo)
        // - Blue: Z máximo = 0 (não pode entrar no Z positivo)
        if (ag == agentRed)
        {
            if (p.z < 0f)
            {
                // trava na linha do meio
                p.z = 0f;
                // corta empurrão para Z negativo (sinal corrigido)
                if (rb)
                {
                    var v = rb.velocity;
                    if (v.z < 0f) v.z = 0f;
                    rb.velocity = v;
                }
            }
        }
        else if (ag == agentBlue)
        {
            if (p.z > 0f)
            {
                // trava na linha do meio
                p.z = 0f;
                // corta empurrão para Z positivo
                if (rb)
                {
                    var v = rb.velocity;
                    if (v.z > 0f) v.z = 0f;
                    rb.velocity = v;
                }
            }
        }

        // Aplica posição clampada respeitando a física
        if (rb)
        {
            rb.MovePosition(new Vector3(p.x, p.y, p.z));
        }
        else
        {
            t.position = new Vector3(p.x, p.y, p.z);
        }
    }

    public void GoalScoredBlue()
    {

        // Blue marcou
        if (agentBlue) agentBlue.AddReward(goalReward);
        if (agentRed) agentRed.AddReward(concedePenalty);
        if (scoreboard) scoreboard.AddBlue();
        Debug.Log($"+1 blue, -1 red");
        // Termina episódio ao marcar gol
        if (agentBlue) agentBlue.EndEpisode();
        if (agentRed) agentRed.EndEpisode();
        ResetEnvironment();
    }

    public void GoalScoredRed()
    {
        // Red marcou
        if (agentRed) agentRed.AddReward(goalReward);
        if (agentBlue) agentBlue.AddReward(concedePenalty);
        if (scoreboard) scoreboard.AddRed();
        Debug.Log($"+1 red, -1 blue");
        // Termina episódio ao marcar gol
        if (agentRed) agentRed.EndEpisode();
        if (agentBlue) agentBlue.EndEpisode();
        ResetEnvironment();
    }



    public void ResetEnvironment()
    {
        _episodeStartTime = Time.time; // reinicia timer

        // Posiciona o puck conforme configuração inicial
        if (puckRb)
        {
            switch (initialPuckSide)
            {
                case StartSide.Blue:
                    SetPuckPosition("blue");
                    break;
                case StartSide.Red:
                    SetPuckPosition("red");
                    break;
                case StartSide.Spawn:
                    SetPuckPosition("spawn");
                    break;
                case StartSide.Random:
                default:
                    SetPuckPosition("random");
                    break;
            }
            // Zera velocidades do puck
            puckRb.velocity = Vector3.zero;
            puckRb.angularVelocity = Vector3.zero;
        }

    }

    // Define posição do puck conforme lado: "blue" -> metade azul (Z [-0.87,0]), "red" -> metade vermelha (Z [0,0.87])
    public void SetPuckPosition(string side)
    {
        if (!puckRb) return;
        // Altura: mantém a altura atual do puck (evita sumir sob/através da mesa)
        float y = puckRb.position.y;
        float x;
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
        else // "spawn" ou qualquer outro: usa posição atual do puck como base
        {
            Vector3 basePos = puckRb.position;
            x = basePos.x;
            z = basePos.z;
        }
        // Teleporta o rigidbody de forma segura
        puckRb.position = new Vector3(x, y, z);
    }

}
