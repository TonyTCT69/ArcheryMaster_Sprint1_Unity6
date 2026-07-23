# Archery Master — rapport de refonte UI fantasy lumineuse

## Audit

- Scènes examinées : `Menu`, `Game`, `StartupLoading`, `test` et scènes de récupération.
- Aucun prefab UI n’existait avant cette passe.
- Les écrans sont construits principalement à l’exécution par les contrôleurs de `Assets/Scripts/UI`.
- Les boutons et écrans partagent déjà `FruitGardenUITheme`, `RetroGUI`,
  `MainMenuButtonVisualStyle` et `MainMenuPressFeedback`.
- Les références sérialisées, UnityEvents, identifiants, clés de sauvegarde et données de
  progression n’ont pas été renommés ou supprimés.

## Direction visuelle

- Surfaces parchemin crème, bois chaud et pierre claire.
- Bordures bronze/or vieilli fournies par les sprites 9-slice existants.
- Titres dorés, texte crème ou encre brune suivant le contraste.
- États fonctionnels : vert sélectionné/équipé, bleu disponible, rouge danger,
  gris verrouillé et or action principale/récompense.
- Ombres et contours allégés pour la lisibilité mobile.
- Pression conservée à 3 % maximum et transitions couleur de 80 ms.

## Scripts

### Modifiés

- `FruitGardenUITheme.cs` : palette, textes, panneaux, cartes et états partagés.
- `RetroGUI.cs` : cohérence des contrôles IMGUI et uGUI.

### Créés

- `FantasyUIElement.cs` : rôle sémantique configurable dans l’Inspector, avec états
  sélectionné et verrouillé.
- `UISafeArea.cs` : adaptation dynamique à `Screen.safeArea`.
- `FantasyUIPrefabBuilder.cs` : génération déterministe de la bibliothèque de prefabs.

## Prefabs réutilisables

Le générateur crée sous `Assets/Prefabs/UI` :

- `UIButtonPrimary`
- `UIButtonSecondary`
- `UIButtonDanger`
- `UITabButton`
- `UIItemCard`
- `UIPopup`
- `UITitleBar`
- `UICurrencyDisplay`
- `UIProgressBar`

Chaque composant conserve des enfants nommés explicitement (`Label`, `Title`, `Content`,
`ActionArea`, `Fill`, `Value`) et peut être configuré via `FantasyUIElement`.

## Compatibilité

- Catégories, personnages, armes, projectiles et cibles conservent leurs noms et IDs internes.
- Les libellés existants et les callbacks de tous les contrôleurs restent intacts.
- Aucun changement de gameplay, score, combo, EXP, monnaie, déblocage ou sauvegarde.
- Aucun package externe ajouté.
- Les sprites et icônes existants restent chargés aux mêmes chemins.

## Validation

- Une compilation Android antérieure à cette passe est enregistrée comme réussie dans
  `Logs/Editor.log`.
- La validation finale de cette passe doit être relancée après import des nouveaux scripts.
- L’éditeur ouvert verrouille actuellement le projet et empêche une seconde instance batch
  de générer les prefabs automatiquement.

## Vérification manuelle restante

1. Attendre la fin de l’import/compilation dans l’éditeur ouvert.
2. Exécuter `Archery Master > UI > Rebuild Fantasy Prefab Library`.
3. Vérifier la Console sans erreur.
4. Parcourir Menu, Armurerie, Personnages, Armes, Projectiles, Cibles, Statistiques,
   Classement, Paramètres, pause, fin de partie et popups.
5. Vérifier sur téléphone Android les encoches, les textes français longs, les ScrollRect,
   l’audio des boutons, l’achat/équipement et la persistance après redémarrage.
