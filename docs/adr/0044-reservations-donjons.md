# ADR 0044 — Réservations des donjons

**Statut** — Accepté le 2026-12-31 pour [MG-052](../../tickets/F11.md).

## Contexte et options

Placer les donjons après le réseau pourrait condamner une route. Les placer avant les localités déplacerait les villes de référence. Le [mode terrain seul](0025-reseau-naturel.md) doit aussi permettre l’étude des crues sur une carte sans sol sec.

## Décision

Après les localités et avant le routage, réserver dans NaturalNetwork les donjons extérieurs de 11 × 11 tuiles et les entrées de donjons souterrains de 3 × 3. Conserver une couronne sèche de contournement. Éviter les accès côtiers, les localités et les [frontières](0042-frontieres.md). Bloquer les emprises pour le tracé et les obstacles. Préserver une tuile d’approche au sud. L’entrée souterraine référence une grotte par numéro. Plusieurs donjons peuvent partager une grotte.

Conserver les plages v1 caves et dungeons. Le champ facultatif undergroundDungeons fixe un nombre exact. Restreindre les tirages aux valeurs compatibles puis tirer dans des flux indépendants. Sans grotte, tous les donjons sont extérieurs. Sans ville, sans grotte et sans demande explicite de donjons, conserver le terrain seul. Préserver l’absence de la demande à la réécriture du JSON. Avec des villes, un donjon par défaut.

Les profils déjà enregistrés avec `dungeons` explicite demandent ce quota même sans ville. Cela inclut les anciens profils effectifs où la plage 1 à 1 a été matérialisée. Pour retrouver un aperçu naturel sans localités ni grottes, retirer le champ `dungeons` et toute obligation souterraine. Les profils v1 restent lisibles. Un ancien lecteur strict peut refuser le nouveau champ.

Parcourir les candidats dans une permutation déterministe, avec un départ et un pas impair sur la puissance de deux supérieure ou égale à la taille de grille. Écarter les indices hors carte. Réserver les grandes emprises avant les petites. Un échec de cette recherche gloutonne décrit le quota atteint et ne prouve pas une impossibilité globale. Nommer les donjons après les localités et services pour préserver les noms existants.

## Conséquences et vérification

Vérifier la répartition sur deux donjons, les quotas, les refus localisés, les exclusions du routage et des obstacles, le rejeu par blocs et la lecture dans Atlas. Les intérieurs relèvent de MG-056.
