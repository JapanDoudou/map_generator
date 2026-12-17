# ADR 0001 — Séparer le cœur de génération des adaptateurs

**Statut** — Accepté le 2026-12-17. Décision existante documentée après MG-001.

## Contexte

La CLI et Godot doivent produire les mêmes couches pour une configuration donnée. Les tests de génération doivent pouvoir tourner sans éditeur. Les mondes seront aussi consommés dans Unity et Unreal.

## Options étudiées

- Héberger les algorithmes dans les scènes Godot simplifierait l’accès aux ressources graphiques, mais imposerait le moteur aux tests de génération.
- Partager une bibliothèque .NET permet aux deux points d’entrée de réutiliser les mêmes algorithmes et validations.

## Décision

Conserver les calculs, les contrats et la validation dans MapGenerator.Core. MapGenerator.Cli et MapGenerator.Godot référencent Core. Les types et ressources Godot restent dans l’adaptateur Godot.

## Conséquences et vérification

Les conversions de coordonnées et de ressources graphiques incombent aux adaptateurs. Chaque nouveau format exige des tests de conversion. Le [contrôle MSBuild](../../src/Directory.Build.targets) vérifie les références de Core et de la CLI à la compilation. Exécuter `sh tests/run.sh` pour rejouer [MG-001](../../tickets/F01.md).
