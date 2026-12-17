# ADR 0006 — Tracé entre accès

**Statut** — Accepté le 2026-12-17 pour [MG-020 à MG-024](../../tickets/F05.md).

## Contexte et options

Une distance entre centres ignore le relief et les raccordements. Une seule distance par tuile perd les arrivées qui évitent un virage.

## Décision

Core calcule des coûts de destination par tuile et des interdictions explicites. A* conserve la direction, départage les égalités par ordre d’insertion et compare les accès avec leurs coûts internes. Les ouvrages relient des rives par des arcs droits. Séparer axe, emprise et ouvrages de la couche de terrain.

## Conséquences et vérification

Le nombre d’états augmente avec les directions. Tester les coûts à la main, comparer à Dijkstra, vérifier les gabarits et préserver l’eau avec `sh tests/run.sh`.
