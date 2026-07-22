using System;
using UnityEngine;

public enum CosmeticRewardType
{
    Bow = 0,
    Arrow = 1,
    Character = 2,
    Effect = 3
}

public struct PendingCosmeticReward
{
    public CosmeticRewardType Type;
    public int Index;

    public PendingCosmeticReward(
        CosmeticRewardType type,
        int index)
    {
        Type = type;
        Index = index;
    }
}

public static class CosmeticRewardSystem
{
    private static readonly int[] ProgressionLevels =
    {
        10,
        20,
        30,
        40,
        50,
        75,
        100
    };

    private static readonly CosmeticRewardType[] ProgressionTypes =
    {
        CosmeticRewardType.Effect,
        CosmeticRewardType.Arrow,
        CosmeticRewardType.Bow,
        CosmeticRewardType.Effect,
        CosmeticRewardType.Character,
        CosmeticRewardType.Arrow,
        CosmeticRewardType.Bow
    };

    private static readonly int[] ProgressionIndices =
    {
        1,
        1,
        1,
        2,
        1,
        2,
        3
    };

    public static void ApplyProgressionRewards(
        SaveData data)
    {
        if (data == null)
            return;

        for (int i = 0;
             i < ProgressionLevels.Length;
             i++)
        {
            int bit = 1 << i;

            if ((data.cosmeticProgressionRewardsMask &
                 bit) != 0)
            {
                continue;
            }

            if (data.highestLevel <
                ProgressionLevels[i])
            {
                continue;
            }

            data.cosmeticProgressionRewardsMask |=
                bit;

            Grant(
                data,
                ProgressionTypes[i],
                ProgressionIndices[i]
            );
        }
    }

    public static bool TryGetMissionReward(
        int missionIndex,
        bool weekly,
        out PendingCosmeticReward reward)
    {
        reward =
            new PendingCosmeticReward(
                CosmeticRewardType.Effect,
                0
            );

        if (missionIndex < 0 ||
            missionIndex >= 4)
        {
            return false;
        }

        CosmeticRewardType type;
        int index;

        if (weekly)
        {
            switch (missionIndex)
            {
                case 0:
                    type = CosmeticRewardType.Effect;
                    index = 5;
                    break;

                case 1:
                    type = CosmeticRewardType.Arrow;
                    index = 2;
                    break;

                case 2:
                    type = CosmeticRewardType.Bow;
                    index = 2;
                    break;

                default:
                    type = CosmeticRewardType.Character;
                    index = 1;
                    break;
            }
        }
        else
        {
            switch (missionIndex)
            {
                case 0:
                    type = CosmeticRewardType.Effect;
                    index = 3;
                    break;

                case 1:
                    type = CosmeticRewardType.Arrow;
                    index = 1;
                    break;

                case 2:
                    type = CosmeticRewardType.Effect;
                    index = 4;
                    break;

                default:
                    type = CosmeticRewardType.Bow;
                    index = 1;
                    break;
            }
        }

        reward =
            new PendingCosmeticReward(
                type,
                index
            );

        return true;
    }

    public static void ApplyMissionReward(
        SaveData data,
        int missionIndex,
        bool weekly)
    {
        if (data == null ||
            !TryGetMissionReward(
                missionIndex,
                weekly,
                out PendingCosmeticReward reward))
        {
            return;
        }

        int rewardBit =
            weekly
            ? missionIndex + 4
            : missionIndex;

        int bit =
            1 << rewardBit;

        if ((data.cosmeticMissionRewardsMask &
             bit) != 0)
        {
            return;
        }

        data.cosmeticMissionRewardsMask |=
            bit;

        Grant(
            data,
            reward.Type,
            reward.Index
        );
    }

    public static void ApplyAchievementReward(
        SaveData data,
        int achievementIndex)
    {
        if (data == null ||
            achievementIndex < 0 ||
            achievementIndex >= 64)
        {
            return;
        }

        ulong mask =
            ParseMask(
                data.cosmeticAchievementRewardsMask
            );

        ulong bit =
            1UL << achievementIndex;

        if ((mask & bit) != 0UL)
            return;

        if (!TryGetAchievementReward(
                achievementIndex,
                out CosmeticRewardType type,
                out int index))
        {
            return;
        }

        mask |= bit;

        data.cosmeticAchievementRewardsMask =
            mask.ToString();

        Grant(
            data,
            type,
            index
        );
    }

    public static bool HasPendingReward(
        SaveData data)
    {
        return data != null &&
               !string.IsNullOrEmpty(
                   data.pendingCosmeticRewards
               );
    }

    public static bool TryPeekPending(
        SaveData data,
        out PendingCosmeticReward reward)
    {
        reward =
            new PendingCosmeticReward(
                CosmeticRewardType.Bow,
                0
            );

        if (!HasPendingReward(data))
            return false;

        string queue =
            data.pendingCosmeticRewards;

        int separator =
            queue.IndexOf('|');

        string entry =
            separator >= 0
            ? queue.Substring(0,separator)
            : queue;

        string[] parts =
            entry.Split(',');

        if (parts.Length != 2 ||
            !int.TryParse(
                parts[0],
                out int typeValue) ||
            !int.TryParse(
                parts[1],
                out int index))
        {
            PopPending(data);
            return false;
        }

        reward =
            new PendingCosmeticReward(
                (CosmeticRewardType)
                Mathf.Clamp(typeValue,0,3),
                Mathf.Max(0,index)
            );

        return true;
    }

    public static void PopPending(
        SaveData data)
    {
        if (data == null ||
            string.IsNullOrEmpty(
                data.pendingCosmeticRewards))
        {
            return;
        }

        int separator =
            data.pendingCosmeticRewards.IndexOf('|');

        data.pendingCosmeticRewards =
            separator >= 0
            ? data.pendingCosmeticRewards.Substring(
                separator + 1)
            : "";
    }

    public static void Equip(
        SaveData data,
        PendingCosmeticReward reward)
    {
        if (data == null)
            return;

        switch (reward.Type)
        {
            case CosmeticRewardType.Bow:
                data.selectedBow =
                    Mathf.Clamp(
                        reward.Index,
                        0,
                        3
                    );
                break;

            case CosmeticRewardType.Arrow:
                data.selectedArrow =
                    Mathf.Clamp(
                        reward.Index,
                        0,
                        5
                    );
                break;

            case CosmeticRewardType.Character:
                data.selectedArcherSkin =
                    Mathf.Clamp(
                        reward.Index,
                        0,
                        1
                    );
                break;

            case CosmeticRewardType.Effect:
                data.selectedEffect =
                    Mathf.Clamp(
                        reward.Index,
                        0,
                        5
                    );
                break;
        }
    }

    public static string GetName(
        PendingCosmeticReward reward)
    {
        string[][] names =
        {
            new[]
            {
                "ARBALÈTE DU CHASSEUR",
                "ARBALÈTE ROYALE",
                "ARBALÈTE DU PHÉNIX",
                "ARBALÈTE DU DRAGON"
            },
            new[]
            {
                "CARREAU DE BASE",
                "CARREAU DU PHÉNIX",
                "CARREAU ROYAL",
                "CARREAU DE CHASSE",
                "CARREAU ÉCAILLE DE DRAGON",
                "CARREAU DIVIN"
            },
            new[]
            {
                "RÔDEUR",
                "GLACE",
                "ÉCARLATE",
                "ROYAL"
            },
            new[]
            {
                "STANDARD",
                "FLAMME RENAISSANTE",
                "PRÉCISION ROYALE",
                "INSTINCT DU CHASSEUR",
                "IMPACT DRACONIQUE",
                "BÉNÉDICTION DIVINE"
            }
        };

        int type =
            Mathf.Clamp(
                (int)reward.Type,
                0,
                names.Length - 1
            );

        int index =
            Mathf.Clamp(
                reward.Index,
                0,
                names[type].Length - 1
            );

        return names[type][index];
    }

    public static string GetRarity(
        PendingCosmeticReward reward)
    {
        return CollectionManager.GetRarityLabel(
            GetCollectionRarity(reward));
    }

    private static CollectionRarity GetCollectionRarity(
        PendingCosmeticReward reward)
    {
        CollectionCategory category = GetCollectionCategory(reward.Type);
        if (CollectionManager.Instance != null)
        {
            CollectionItemData item = CollectionManager.Instance.GetItem(category, reward.Index);
            if (item != null)
                return item.Rarity;
        }

        if (reward.Index <= 0)
            return CollectionRarity.Common;

        if (reward.Index == 1)
            return CollectionRarity.Rare;

        if (reward.Type == CosmeticRewardType.Bow && reward.Index == 2)
            return CollectionRarity.Mythic;

        if (reward.Index == 2 ||
            (
                reward.Type ==
                CosmeticRewardType.Effect &&
                reward.Index == 4
            ))
        {
            return CollectionRarity.Epic;
        }

        return CollectionRarity.Legendary;
    }

    public static Color GetRarityColor(
        PendingCosmeticReward reward)
    {
        return CollectionManager.GetRarityColor(
            GetCollectionRarity(reward));
    }

    public static string GetResourcePath(
        PendingCosmeticReward reward)
    {
        switch (reward.Type)
        {
            case CosmeticRewardType.Bow:
                string[] bows =
                {
                    "Textures/Gameplay/bow_hunter",
                    "Textures/Gameplay/bow_royal",
                    "Textures/Gameplay/bow_frost",
                    "Textures/Gameplay/bow_dragon"
                };

                return bows[
                    Mathf.Clamp(
                        reward.Index,
                        0,
                        bows.Length - 1
                    )
                ];

            case CosmeticRewardType.Arrow:
                return
                    "Textures/Gameplay/Arrows/arrow_" +
                    Mathf.Clamp(
                        reward.Index,
                        0,
                        5
                    );

            case CosmeticRewardType.Character:
                return
                    "Textures/Characters/Skins/archer_skin_" +
                    Mathf.Clamp(
                        reward.Index,
                        0,
                        1
                    ) +
                    "_0";

            default:
                string[] fruits =
                {
                    "fruit_apple",
                    "fruit_orange",
                    "fruit_pear",
                    "fruit_plum",
                    "fruit_kiwi",
                    "fruit_watermelon"
                };

                return
                    "Textures/Gameplay/" +
                    fruits[
                        Mathf.Clamp(
                            reward.Index,
                            0,
                            fruits.Length - 1
                        )
                    ];
        }
    }

    public static bool TryGetAchievementReward(
        int achievementIndex,
        out CosmeticRewardType type,
        out int index)
    {
        type =
            CosmeticRewardType.Effect;

        index = 0;

        switch (achievementIndex)
        {
            case 1:
                type = CosmeticRewardType.Arrow;
                index = 1;
                return true;

            case 6:
                type = CosmeticRewardType.Arrow;
                index = 3;
                return true;

            case 9:
                type = CosmeticRewardType.Effect;
                index = 2;
                return true;

            case 10:
                type = CosmeticRewardType.Effect;
                index = 4;
                return true;


            case 26:
                type = CosmeticRewardType.Bow;
                index = 2;
                return true;


            default:
                return false;
        }
    }

    private static void Grant(
        SaveData data,
        CosmeticRewardType type,
        int index)
    {
        if (IsUnlocked(
                data,
                type,
                index))
        {
            int compensation =
                GetDuplicateCompensation(
                    type,
                    index
                );

            data.coins +=
                compensation;

            data.cosmeticDuplicateCompensationTotal +=
                compensation;

            return;
        }

        if (!Unlock(data, type, index))
            return;

        Enqueue(
            data,
            type,
            index
        );
    }

    private static bool IsUnlocked(
        SaveData data,
        CosmeticRewardType type,
        int index)
    {
        int mask;

        switch (type)
        {
            case CosmeticRewardType.Bow:
                mask = data.unlockedBowsMask;
                break;

            case CosmeticRewardType.Arrow:
                mask = data.unlockedArrowsMask;
                break;

            case CosmeticRewardType.Character:
                mask = data.unlockedArcherSkinsMask;
                break;

            default:
                mask = data.unlockedEffectsMask;
                break;
        }

        return (mask & (1 << index)) != 0;
    }

    private static bool Unlock(
        SaveData data,
        CosmeticRewardType type,
        int index)
    {
        CollectionCategory category = GetCollectionCategory(type);
        if (CollectionManager.Instance == null ||
            Mathf.Clamp(data.playerRank, 1, CollectionRarityRankRequirement.MaximumRank) <
            CollectionManager.Instance.GetRequiredRank(category, index))
        {
            return false;
        }

        switch (type)
        {
            case CosmeticRewardType.Bow:
                data.unlockedBowsMask |=
                    1 << Mathf.Clamp(index,0,3);
                break;

            case CosmeticRewardType.Arrow:
                data.unlockedArrowsMask |=
                    1 << Mathf.Clamp(index,0,5);
                break;

            case CosmeticRewardType.Character:
                data.unlockedArcherSkinsMask |=
                    1 << Mathf.Clamp(index,0,1);
                break;

            case CosmeticRewardType.Effect:
                data.unlockedEffectsMask |=
                    1 << Mathf.Clamp(index,0,5);
                break;
        }

        return true;
    }

    private static CollectionCategory GetCollectionCategory(CosmeticRewardType type)
    {
        switch (type)
        {
            case CosmeticRewardType.Bow: return CollectionCategory.Bow;
            case CosmeticRewardType.Arrow: return CollectionCategory.Arrow;
            case CosmeticRewardType.Character: return CollectionCategory.Character;
            default: return CollectionCategory.Effect;
        }
    }

    private static void Enqueue(
        SaveData data,
        CosmeticRewardType type,
        int index)
    {
        string entry =
            ((int)type).ToString() +
            "," +
            index.ToString();

        if (string.IsNullOrEmpty(
                data.pendingCosmeticRewards))
        {
            data.pendingCosmeticRewards =
                entry;
        }
        else
        {
            data.pendingCosmeticRewards +=
                "|" +
                entry;
        }
    }

    private static int GetDuplicateCompensation(
        CosmeticRewardType type,
        int index)
    {
        int baseValue =
            index <= 1
            ? 15
            : index == 2
                ? 30
                : 50;

        if (type ==
            CosmeticRewardType.Character)
        {
            baseValue += 20;
        }

        return baseValue;
    }

    private static ulong ParseMask(
        string value)
    {
        return ulong.TryParse(
            value,
            out ulong parsed)
            ? parsed
            : 0UL;
    }
}
