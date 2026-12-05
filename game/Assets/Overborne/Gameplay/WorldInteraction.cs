using UnityEngine;

public abstract class WorldInteraction : MonoBehaviour
{
    public abstract string Prompt(CrewSession crew);
    public abstract void Use(CrewSession crew);
}
