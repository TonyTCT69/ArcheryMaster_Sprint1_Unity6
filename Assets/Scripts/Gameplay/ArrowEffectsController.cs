using UnityEngine;

// Compatibilité après retour au gameplay V4.
// Les effets d'impact sont désormais gérés directement par GameController V4.
// Cette classe reste uniquement pour éviter de casser d'anciennes références.
public sealed class ArrowEffectsController : MonoBehaviour
{
    public void SetEffectsRoot(
        Transform root)
    {
        // Aucun traitement nécessaire.
    }

    public void PlayImpact()
    {
        // Les effets sont gérés par GameController V4.
    }
}
