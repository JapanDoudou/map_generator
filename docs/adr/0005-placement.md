# ADR 0005 — Séparer les sites proposés des réservations de référence

**Statut** — Accepté le 2026-12-17 pour [MG-015 à MG-019](../../tickets/F04.md).

## Contexte et options

Modifier les quatre emprises de MG-010 invaliderait le témoin des tests routiers. Pour pouvoir comparer, conserver ses coordonnées et calculer un plan de placement distinct dans Core.

## Décision

Utiliser des rectangles en tuiles à bornes finales exclues et des masques locaux pour les découpes. Une table de sommes et une transformée de distance de Manhattan en deux passes occupent huit octets par tuile hors masque. Le bord est une limite, sans obstacle fictif. Mesurer l’espacement par le nombre de tuiles libres sur au moins un axe. Ordonner les candidats par score décroissant puis coordonnées et dimensions. Borner les essais et distinguer un budget épuisé d’une recherche terminée. Ne publier que des plans complets.

## Conséquences et vérification

Les coordonnées de portes sont mondiales. La vue de placement peut expliquer un refus sans modifier les références de la CLI. Les conclusions de faisabilité portent sur les candidats examinés. Vérifier par comparaison exhaustive sur petits masques, permutations, portes bloquées, budget de recherche et inspection dans Godot avec `sh tests/run.sh`.
