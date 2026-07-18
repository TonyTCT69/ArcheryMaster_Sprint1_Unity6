using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public sealed class V5IntegrationValidator : MonoBehaviour
{
    private readonly List<string> errors =
        new List<string>();

    private readonly List<string> warnings =
        new List<string>();

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RunValidation()
    {
        GameObject validatorObject =
            new GameObject(
                "V5IntegrationValidator"
            );

        V5IntegrationValidator validator =
            validatorObject.AddComponent<
                V5IntegrationValidator
            >();

        validator.Validate();

        Object.Destroy(
            validatorObject,
            0.20f
        );
    }

    public void Validate()
    {
        errors.Clear();
        warnings.Clear();

        Require(
            GameManager.Instance,
            "GameManager"
        );

        Require(
            UIManager.Instance,
            "UIManager"
        );

        Require(
            CollectionManager.Instance,
            "CollectionManager"
        );

        Require(
            RewardManager.Instance,
            "RewardManager"
        );

        Require(
            ProgressionManager.Instance,
            "ProgressionManager"
        );

        Require(
            SettingsManager.Instance,
            "SettingsManager"
        );

        Require(
            DifficultyManager.Instance,
            "DifficultyManager"
        );

        Require(
            WindManager.Instance,
            "WindManager"
        );

        Require(
            AudioController.Instance,
            "AudioController"
        );

        Require(
            AnimationManager.Instance,
            "AnimationManager"
        );

        CheckSave();
        CheckResources();
        PrintReport();
    }

    private void CheckSave()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.Save == null)
        {
            errors.Add(
                "La sauvegarde V5 n'est pas chargée."
            );

            return;
        }

        SaveData save =
            GameManager.Instance.Save;

        if (save.highestLevel < 1)
        {
            warnings.Add(
                "highestLevel était inférieur à 1."
            );
        }

        if ((save.unlockedBowsMask & 1) == 0)
        {
            warnings.Add(
                "L'arbalète de base n'est pas marquée comme débloquée."
            );
        }

        if ((save.unlockedArrowsMask & 1) == 0)
        {
            warnings.Add(
                "Le carreau de base n'est pas marqué comme débloqué."
            );
        }

        if ((save.unlockedArcherSkinsMask & 1) == 0)
        {
            warnings.Add(
                "Le personnage de base n'est pas marqué comme débloqué."
            );
        }

        if ((save.unlockedEffectsMask & 1) == 0)
        {
            warnings.Add(
                "Le fruit de base n'est pas marqué comme débloqué."
            );
        }
    }

    private void CheckResources()
    {
        RequireTexture(
            "Textures/Environment/forest_background"
        );

        RequireTexture(
            "Textures/UI/panel"
        );

        RequireTexture(
            "Textures/UI/button"
        );

        RequireTexture(
            "Textures/UI/retro_card"
        );

        RequireTexture(
            "Textures/UI/retro_title_ribbon"
        );

        RequireTexture(
            "Textures/Gameplay/bow_hunter"
        );

        RequireTexture(
            "Textures/Gameplay/Arrows/arrow_0"
        );

        RequireTexture(
            "Textures/Gameplay/fruit_apple"
        );

        RequireTexture(
            "Textures/Characters/Skins/archer_skin_0_0"
        );
    }

    private void Require(
        Object value,
        string label)
    {
        if (value == null)
        {
            errors.Add(
                label +
                " est absent."
            );
        }
    }

    private void RequireTexture(
        string path)
    {
        Texture2D texture =
            Resources.Load<Texture2D>(
                path
            );

        if (texture == null)
        {
            errors.Add(
                "Texture Resources absente : " +
                path
            );
        }
    }

    private void PrintReport()
    {
        if (errors.Count == 0 &&
            warnings.Count == 0)
        {
            Debug.Log(
                "[ARCHERY MASTER V5] Validation réussie. " +
                "La base peut être testée."
            );

            return;
        }

        for (int i = 0;
             i < warnings.Count;
             i++)
        {
            Debug.LogWarning(
                "[ARCHERY MASTER V5] " +
                warnings[i]
            );
        }

        for (int i = 0;
             i < errors.Count;
             i++)
        {
            Debug.LogError(
                "[ARCHERY MASTER V5] " +
                errors[i]
            );
        }

        Debug.Log(
            "[ARCHERY MASTER V5] Rapport : " +
            errors.Count +
            " erreur(s), " +
            warnings.Count +
            " avertissement(s)."
        );
    }
}
