# Archery Master — système UI minimaliste

## Direction retenue

- Palette courte : ardoise `#1F2937`, bleu primaire `#3474D6`, blanc froid `#F1F5F9`, gris secondaire `#A5B1C2`, rouge fonctionnel `#BE464C`.
- Surfaces plates, sans texture, motif, brillance ou relief artificiel.
- Boutons rectangulaires à coins légèrement arrondis, contour discret et états conservés par les composants Unity existants.
- Panneaux, cartes, rubans et HUD construits avec le même langage visuel.
- Icônes monolignes, épaisseur homogène, formes géométriques simples.
- Logo typographique sans cadre décoratif, dans la même famille sans-serif que l'interface runtime.

## Portée

La refonte couvre les ressources partagées chargées par les menus et le HUD :

- panneau et bouton 9-slice du thème runtime ;
- boutons principal, secondaire et danger ;
- panneaux HUD, cartes, rubans et fenêtres ;
- navigation centrale ;
- logo principal ;
- icônes profil, paramètres, quitter, pause, météo, cadeau et application.

Les fonds illustratifs et les assets de gameplay restent inchangés afin de ne pas altérer le contenu du jeu.

## Garanties fonctionnelles

- Aucun script, UnityEvent, `OnClick`, donnée, sauvegarde, traduction ou texte n'a été modifié.
- Les chemins, noms de fichiers, GUID et métadonnées Unity existants sont conservés.
- Les dimensions sources sont conservées pour préserver les ratios, bordures 9-slice et mises en page responsives déjà en place.
- Les formats PNG RGBA et la transparence sont conservés.

## Vérifications

- Cohérence visuelle contrôlée sur tous les assets partagés.
- Absence de texture bois, métal, fruit, légume, cadre complexe ou ombre lourde dans les ressources UI remplacées.
- Dimensions et formats vérifiés après génération.
- Diff Git vérifié : assets graphiques et présent rapport uniquement.
