# Archery Master — audit et direction UI

## Maquette retenue

`C:/Users/TonyT/Downloads/ChatGPT Image 19 juil. 2026, 20_11_05.png`, plus récente que la référence historique `Reference/Visuel_Cible.png`.

## Langage visuel extrait

- Palette principale : noir bleuté, acier anthracite, violet nocturne très désaturé.
- Palette secondaire : or vieilli, bronze sombre, bleu saphir.
- Accents : jaune-or lumineux pour la sélection et bleu électrique pour les gemmes.
- Formes : rectangles massifs, angles chanfreinés, arches gothiques et losanges.
- Bordures : doubles/triples liserés pixellisés, 6 à 12 px à la résolution source, coins renforcés.
- Volume : ombres courtes et dures, hautes lumières ponctuelles, métal martelé et pierre sombre.
- Typographie : capitales médiévales très lisibles, crème/or, contour noir et ombre courte.
- Hiérarchie : grand bandeau de titre, contenu centré, commandes secondaires en périphérie.
- États : or lumineux/bleu pour actif et sélectionné, acier sombre pour inactif, gris désaturé pour désactivé.
- Espacement : marges périphériques généreuses, groupes symétriques, alignement central strict.

## Inventaire avant modification

- Scènes : `Assets/Scenes/Menu.unity`, `Assets/Scenes/Game.unity`; `_Recovery/0.unity` exclue car récupération générée.
- Système : uGUI et IMGUI construits à l'exécution; aucun prefab, UXML ou USS.
- Menus : principal, personnage, collection, paramètres, statistiques, succès, coffres, pause, fin de partie, récompenses et popups cosmétiques.
- HUD : score, progression, vent, pause, checkpoints.
- Ressources partagées : textures Menu/UI sous `Assets/Resources/Textures`, police Unity `LegacyRuntime.ttf`, sprites de personnages, fruits et légumes.
- Références fonctionnelles à préserver : tous les `Button.onClick`, callbacks, noms d'objets, données et chemins `Resources.Load`.
- Implantations Personnage et Collection : une instance runtime persistante de chaque contrôleur; aucun prefab ou panneau de scène concurrent.

## Bibliothèque créée

Le sprite source original `panel_iron_gold` fournit le cadre, le panneau, la carte, le bouton et l'onglet par réemploi 9-slice et teintes d'état. Ce choix évite les doublons graphiques et garantit une famille parfaitement cohérente. La texture utilise Point, RGBA, alpha, sans mipmaps ni compression. Les textes emploient le même or/crème, contour noir et ombre courte; survol, pression, sélection et désactivation sont gérés par des teintes distinctes.

## Politique de suppression

Aucune ancienne ressource n'est supprimée sans preuve exhaustive. Les images historiques restent conservées par précaution car plusieurs chargements dynamiques par chemin `Resources` existent.
