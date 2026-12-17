# ADR 0003 — Carte fixe du prototype routier

**Statut** — Accepté le 2026-12-17 pour [MG-010](../../tickets/F03.md).

## Contexte et options

Le prototype doit reproduire les mêmes obstacles pendant l’évolution des algorithmes. Lire les couleurs d’une image rendrait les tests dépendants de la palette. Construire les couches dans Core permet à la CLI et à Godot de réutiliser les mêmes données.

## Décision

Utiliser une grille fixe de 512 × 512 avec altitude entière en mètres, terrain et occupation distincts. Réserver les identifiants 1 à 3 aux villes et 4 au village de cette fixture. La CLI traduit ces couches en image PPM pour inspection. Ce format temporaire reste indépendant de l’export du monde.

## Conséquences et vérification

Le relief est un cas de test. L’hydrologie physique et l’urbanisme détaillé viendront dans leurs lots. Comparer les emprises à des rectangles de référence indépendants et vérifier les obstacles dans `sh tests/run.sh`.
