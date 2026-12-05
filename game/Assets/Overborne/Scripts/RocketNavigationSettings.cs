using UnityEngine;

[CreateAssetMenu(menuName = "Overborne/Perfil de navegación")]
public sealed class RocketNavigationSettings : ScriptableObject
{
    [Header("Estabilización lineal")]
    [Min(.01f)] public float amortiguacionLineal = 4f;
    [Min(1)] public float multiplicadorFreno = 2.8f;
    [Min(.001f)] public float toleranciaVelocidad = .04f;

    [Header("Estabilización angular · grados")]
    [Min(1)] public float velocidadAngular = 280f;
    [Min(1)] public float aceleracionAngular = 1080f;
    [Min(.01f)] public float respuestaAngular = .14f;
    [Min(.01f)] public float toleranciaAngular = .25f;
    [Min(.01f)] public float toleranciaVelocidadAngular = 2f;

    [Header("Maniobras de superficie")]
    [Min(.1f)] public float alturaDespegue = .8f;
    [Min(.1f)] public float alcanceAterrizaje = 1.7f;

    [Header("Boost")]
    [Min(1)] public float aceleracionBoost = 1.65f;
    [Min(1)] public float velocidadBoost = 1.55f;
    [Min(1)] public float consumoBoost = 1.8f;
    [Min(.01f)] public float transicionBoost = .35f;
}
