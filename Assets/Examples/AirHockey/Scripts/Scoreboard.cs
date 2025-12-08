using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Scoreboard : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] TMP_Text blueText;
    [SerializeField] TMP_Text redText;

    [Header("Scores")]
    [SerializeField] int blue;
    [SerializeField] int red;

    void Awake()
    {
        
    }

    void Start()
    {
        UpdateUI();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void ResetScores()
    {
        blue = 0;
        red = 0;
        UpdateUI();
    }

    public void SetScores(int blueScore, int redScore)
    {
        blue = blueScore;
        red = redScore;
        UpdateUI();
    }

    public void AddBlue(int amount = 1)
    {
        blue += amount;
        UpdateUI();
    }

    public void AddRed(int amount = 1)
    {
        red += amount;
        UpdateUI();
    }

    void UpdateUI()
    {
        if (blueText) blueText.text = blue.ToString();
        if (redText)  redText.text  = red.ToString();
    }
}
