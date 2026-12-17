# ADR 0002 — Contrats de la grille et du profil

**Statut** — Accepté le 2026-12-17 pour [MG-005 à MG-009](../../tickets/F02.md).

## Contexte

Les adaptateurs doivent partager les coordonnées, les limites mémoire et les paramètres de reproduction.

## Options

Des tableaux par ligne simplifient les lignes irrégulières mais multiplient les allocations. Une grille rectangulaire contiguë facilite le calcul du budget. Un générateur aléatoire global fait dépendre les résultats de l’ordre des appels.

## Décision

Core porte les couches numériques contiguës, origine en haut à gauche, indice y × largeur + x, et distingue unités moteur et mètres. Les profils JSON v1 utilisent des bornes inclusives et des surcharges par continent. Sauvegarder les valeurs par défaut et refuser les versions inconnues. Dériver un flux par graine, domaine UTF-8 et identifiant, avec SHA-256 puis SplitMix64 v1. Le coût de hachage intervient à la création du flux. Un changement de séquence exigera une nouvelle version.

## Conséquences et vérification

Vérifier les dimensions et le budget des données avant allocation. Les frais du runtime restent distincts. Rejouer les tests des coins, plages, séquences de référence, aller-retour CLI et budgets avec `sh tests/run.sh`.
