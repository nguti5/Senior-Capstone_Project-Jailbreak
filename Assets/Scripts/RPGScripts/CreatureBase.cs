using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Creature", menuName ="Creature/New Creature")]
public class CreatureBase : ScriptableObject
{
    [SerializeField] private int ID;
    [SerializeField] private string creatureName; public string CreatureName => creatureName;
    [TextArea][SerializeField] private string description; public string Description => description; 
    [SerializeField] private Sprite frontSprite; public Sprite FrontSprite => frontSprite;
    [SerializeField] private Sprite hurtSprite; public Sprite HurtSprite => hurtSprite;
    [SerializeField] private CreatureType type; public CreatureType Type => type;

    //Stats
    [Min(1)] [SerializeField] private int maxHP; public int MaxHP => maxHP;
    [Min(1)] [SerializeField] private int attack; public int Attack => attack;
    [Min(1)] [SerializeField] private int defense; public int Defense => defense;
    [Min(1)] [SerializeField] private int spAttack; public int SpAttack => spAttack;
    [Min(1)] [SerializeField] private int spDefense; public int SpDefense => spDefense;
    [Min(1)] [SerializeField] private int speed; public int Speed => speed;

    [SerializeField] private List<KnownAttack> knownAttacks;

    public List<KnownAttack> KnownAttacks => knownAttacks; 

}

    public enum CreatureType
    {
        normal,
        shock,
        burn,
        freeze,
        radient,
        toxic,
        blast

    }

    public class TypeMatrix //likely will just be a flat weakness to damage type over pokemon style elemental affinity
{
    private static float[][] matrix =
    {
        //                          null  shock  burn   frze   rad    tox    blst 
        /*null  row */ new float[]{1.0f,  1.0f,  1.0f,  1.0f,  1.0f,  1.0f,  1.0f},
        /*shock row */ new float[]{1.0f,  1.5f,  1.0f,  1.0f,  1.0f,  1.0f,  1.0f},
        /*burn  row */ new float[]{1.0f,  1.0f,  1.5f,  1.0f,  1.0f,  1.0f,  1.0f},
        /*freze row */ new float[]{1.0f,  1.0f,  1.0f,  1.5f,  1.0f,  1.0f,  1.0f},
        /*rad   row */ new float[]{1.0f,  1.0f,  1.0f,  1.0f,  1.5f,  1.0f,  1.0f},
        /*toxic row */ new float[]{1.0f,  1.0f,  1.0f,  1.0f,  1.0f,  1.5f,  1.0f},
        /*blast row */ new float[]{1.0f,  1.0f,  1.0f,  1.0f,  1.0f,  1.0f,  1.5f},
    };

    public static float GetMultEffectiveness(CreatureType attackType, CreatureType defenderType)
    {
        int row = (int)attackType;
        int col = (int)defenderType;

        return matrix[row][col];
    }
}


    [Serializable]
    public class KnownAttack
    {
        [SerializeField] private AttackBase attack;
        [SerializeField] private int level;
        public AttackBase Attack => attack;
        public int Level => level;
    }
