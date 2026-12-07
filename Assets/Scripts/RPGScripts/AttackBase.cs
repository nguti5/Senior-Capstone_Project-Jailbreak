using UnityEngine;

[CreateAssetMenu(fileName = "Attack", menuName ="Creature/New Attack")]

//getter and setter functions for scriptible attack objects.

public class AttackBase : ScriptableObject
{
    [SerializeField] private string name;
    public string Name => name;
    [TextArea] [SerializeField] private string description;
    public string Description => description;

    [SerializeField] private CreatureType type;
    [Min(0)] [SerializeField] private int power;
    public int Power => power;
    [SerializeField] private int accuracy;
    public int Accuracy => accuracy;
    [Min(0)] [SerializeField] private int mp;
    public int MP => mp;
    
    public CreatureType Type => type;
    
}
