using UnityEngine;

public enum SpartanTypes
{
    Archer,
    Swordman,
    Squire,
    Merchant,
    Lancer,
    General
}

[CreateAssetMenu(fileName = "SpartanData", menuName = "Sparta Defense/Unit Data")]
public class SpartanData : ScriptableObject
{
    [Header("Params")] 
    public string ID;
    public string Nombre;
    [TextArea] public string Descripcion;
    public Sprite Icono;
    public int Cost;


    [Header("Informacion")] 
    public SpartanTypes Tipo;
    public float RechargeTime;
    public int NivelRequerido;
    public float MaxHealth;
    public float AttackDamage;
    public float AttackSpeed;
    public float AttackRange;
    public int AcumulacionMax;
    public int Cantidad;

    public SpartanData CopiarItem()
    {
        SpartanData nuevaInstancia = Instantiate(this);
        return nuevaInstancia;
    }
}
