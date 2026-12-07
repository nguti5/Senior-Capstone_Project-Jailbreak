using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Creature
{
    private CreatureBase _base;
    public CreatureBase Base => _base;

    private int _level;
    public int Level
    {
        get => _level;
        set => _level = value;
    }

    private int _hp;
    public int HP
    {
        get => _hp;
        set => _hp = value;
    }

    private List<Attack> _attacks;
    public List<Attack> Attacks
    {
        get => _attacks;
        set => _attacks = value;
    }

    public Creature(CreatureBase creatureBase, int creatureLevel)
    {
        _base = creatureBase;
        _level = creatureLevel;
        _hp = MaxHP;

        _attacks = new List<Attack>();
        foreach (var kAttack in _base.KnownAttacks)
        {
            if (kAttack.Level <= _level)
                _attacks.Add(new Attack(kAttack.Attack));
        }
    }

    private int CalcStat(int baseStat) => 
        Mathf.Max(1,Mathf.FloorToInt((baseStat * _level)/100.0f) + 1); //clamps stat values to avoid negative numbers

    //creature stats.

    public int MaxHP     => Mathf.Max(1, Mathf.FloorToInt((_base.MaxHP * _level) / 20.0f) + 10);
    public int Attack    => CalcStat(_base.Attack);
    public int Defense   => CalcStat(_base.Defense);
    public int SpAttack  => CalcStat(_base.SpAttack);
    public int SpDefense => CalcStat(_base.SpDefense);
    public int Speed     => CalcStat(_base.Speed);

    public bool IsDefending{set; get;}

    public DamageDescription RecieveDamage(Creature attacker, Attack attack)
    {
        float critical = 1f;
        if(Random.Range(0, 100f) < 5f)
        {
            critical = 2f; 
        }

        float defend = IsDefending ? 0.5f : 1.0f;

        float type = TypeMatrix.GetMultEffectiveness(attack.Base.Type, this.Base.Type);
        var damageDesc = new DamageDescription()
        {
            Critical = critical, 
            Type = type,
            Defended = IsDefending,
            Dead = false
        };

        

        float modifiers = Random.Range(0.84f, 1.0f) * type * critical * defend;
        float baseDamage = ((2* attacker.Level/5f+2)*attack.Base.Power*(attacker.Attack/(float)Defense)/50f+2);
        int totalDamage = Mathf.FloorToInt(baseDamage * modifiers);

        HP -= totalDamage;
        if(HP <= 0)
        {
            HP = 0;
            damageDesc.Dead = true;
        }

        return damageDesc;
    }

    public Attack RandomAttack()
    {
        int randID = Random.Range(0,Attacks.Count);
        return Attacks[randID];
    }

    public List<Attack> RestoreRandomAttackMP(int howMany, int amount)
    {
        var candidates = new List<Attack>();
        foreach (var a in Attacks)
        {
            if (a.Mp < a.Base.MP)
            {
                candidates.Add(a);
            }
        }

        var restored = new List<Attack>();
        for (int i = 0; i < howMany && candidates.Count > 0; i++)
        {
            int index = Random.Range(0, candidates.Count);
            Attack chosen = candidates[index];
            candidates.RemoveAt(index);

            chosen.Mp = Mathf.Min(chosen.Mp + amount, chosen.Base.MP);
            restored.Add(chosen);
        }
        return restored;
    }

    public int Heal(int amount)
    {
        int before = HP;
        HP = Mathf.Min(HP + amount, MaxHP);
        return HP - before;
    }

}

public class DamageDescription
{
    public float Critical {get;set;}
    public float Type{get;set;}
    public bool Dead{get;set;}

    public bool Defended{get;set;}
}


