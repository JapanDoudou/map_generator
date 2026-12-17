# ADR 0008 — Relier les axes aux rues du prototype

**Statut** — Accepté le 2026-12-17 pour [MG-084](../../tickets/F06.md).

## Contexte et options

Les réservations interdisent la traversée des bâtiments. Colorier des ouvertures uniquement dans Godot laisserait le graphe exporté interrompu.

## Décision

Conserver la réservation pendant la recherche extérieure. Déduire les accès des limites du site et de la largeur. Prolonger chaque accès retenu dans sa propre réservation. Conserver les rues et les seuils dans Core et les partager entre adaptateurs. Recalculer les coûts après lissage sur terrain libre, en gardant les ponts fixes.

## Conséquences et vérification

Les rues radiales restent propres aux emprises carrées témoins. Vérifier par parcours des pixels depuis les centres, tests de portes dans Godot et comparaison du JSON.
