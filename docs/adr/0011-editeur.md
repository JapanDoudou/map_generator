# ADR 0011 — Scène de génération interchangeable

**Statut** — Accepté le 2026-12-19 pour [MG-087](../../tickets/F14.md).

## Contexte et options

La scène de régression routière affiche la même carte à chaque lancement. Brancher directement le relief sur ses contrôles conserverait les dépendances au prototype et rendrait difficile le remplacement du moteur de génération.

## Décision

Séparer le projet Godot de src, composer la scène avec des ressources natives et injecter une interface .NET dédiée à la génération. Seul l’adaptateur connaît le profil Core. Partager la conversion du relief en pixels avec la CLI. Les contrôles présentent des choix préremplis, puis des options par domaine. La découpe des côtes et la force du relief deviennent des paramètres optionnels du profil v1 avec les valeurs historiques par défaut. Conserver le scénario routier pour les tests.

## Conséquences et vérification

Conserver la dernière carte valide durant le calcul. Vérifier les valeurs par défaut, le changement de graine, les variantes du terrain, l’annulation et une seconde implémentation du contrat. Comparer les pixels au rendu CLI, vérifier la scène en contexte graphique et rejouer les contrôles historiques.
