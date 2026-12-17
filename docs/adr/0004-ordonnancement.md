# ADR 0004 — Calcul par niveaux et publication dans Godot

**Statut** — Accepté le 2026-12-17 pour [MG-011 à MG-014](../../tickets/F03.md).

## Contexte et options

La carte doit rester reproductible et consultable pendant le travail. Des boucles parallèles imbriquées pourraient dépasser le budget. Une file dynamique libérerait chaque successeur au plus tôt mais compliquerait la gestion des échecs.

## Décision

Core valide le graphe complet puis exécute les étapes indépendantes d’un niveau dans une boucle parallèle commune. Une étape fournit un nombre de travaux indexés. Zéro thread configuré sélectionne le nombre de processeurs logiques. Chaque bloc écrit uniquement son intérieur et lit les marges dans des données stabilisées. Le jeton d’annulation est partagé.

Godot garde le dernier résultat terminé. Un seul calcul à la fois produit des données .NET en arrière-plan. Le thread principal lit la progression et remplace les textures uniquement après succès.

## Conséquences et vérification

Le travail le plus lent retarde tout le niveau suivant. Tester le plafond et les cycles avant exécution, comparer les cellules avec plusieurs tailles de bloc et vérifier la navigation pendant une annulation contrôlée avec `sh tests/run.sh`.
