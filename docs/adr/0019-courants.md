# ADR 0019 — Pente des cours d’eau

**Statut** — Accepté le 2026-12-20 pour [MG-040](../../tickets/F08.md).

## Contexte et options

Une différence brute de hauteur surestime les diagonales. Une distance à vol d’oiseau raccourcit les méandres et la profondeur marine fausse la pente en fin de parcours.

## Décision

Mesurer le long des axes du [lit creusé](0017-lits.md) sur 1 à 64 longueurs de tuile, avec interpolation du dernier pas et conversion en mètres par la grille. Arrêter la mesure à la surface de l’exutoire. La pente en pourcentage est la chute divisée par la distance parcourue, multipliée par 100. Un seuil strict sépare chaque catégorie. Utiliser les indices aval existants pour la direction.

## Conséquences et vérification

Étendre le groupe hydrology du profil v1 avec des valeurs par défaut et la scène avec une couche facultative. Transmettre le réglage de distance physique existant grid.metersPerTile depuis Atlas sans modifier sa valeur par défaut. Vérifier les seuils, les diagonales, les embouchures, le rendu et le survol dans Atlas. La classification laisse le réseau intact.
