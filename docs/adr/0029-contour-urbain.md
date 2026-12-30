# ADR 0029 — Contour urbain et lieux d’intérêt

**Statut** — Accepté le 2026-12-30 pour [MG-103](../../tickets/F10.md), complément à [0028](0028-villes.md).

## Contexte et options

Découper le terrain avant les routes figerait les accès. Une simple découpe visuelle laisserait des coins vides identifiés comme ville.

## Décision

Conserver la réservation sèche carrée pour le réseau. Après raccordement, délimiter le tissu urbain par distance aux rues et à la place. Utiliser cette surface pour les îlots, les parcelles, le rendu et l’index. Affecter par distance à la place les bâtiments déjà tirés, dans l’ordre hôtel, épicerie et forge. Un faible quota conserve les premiers services seulement. Les lieux désignent des bâtiments accessibles, sans simulation économique.

## Conséquences et vérification

Le format v1 reste lisible. Les villes détaillées changent de tracé à graine égale par rapport à 0028. Les profils historiques restent inchangés. Tester les seuils, les coins, les quotas, le rejeu multithread et la liste dans Atlas.
