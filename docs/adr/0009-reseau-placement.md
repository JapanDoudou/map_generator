# ADR 0009 — Partager le réseau des localités calculées

**Statut** — Accepté le 2026-12-19 pour [MG-085](../../tickets/F06.md).

## Contexte et options

Superposer les routes de référence aux sites automatiques dessinerait des voies déconnectées. Le témoin fixe de l’ADR 0005 reste utile aux contrôles de régression.

## Décision

Construire une occupation distincte depuis les emprises de PlacementStudy et déduire les accès extérieurs des portes disponibles. Conserver le terrain et les réservations de référence intacts. Partager le résultat du calcul entre les vues, le diagnostic et la commande network.

## Conséquences et vérification

Vérifier les seuils et les centres calculés, les cellules inspectées en changeant de vue et la parité avec la CLI. Conserver les tests de l’ancien tracé dans Core.
