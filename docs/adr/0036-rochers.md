# ADR 0036 — Rochers et formations

**Statut** — Accepté le 2026-12-31 pour [MG-118](../../tickets/F12.md).

## Contexte et options

Des pixels décoratifs ne permettent ni le retrait par identifiant ni le contrôle des collisions aux limites de blocs. Réutiliser l’index de [MG-046](0027-entites.md) conserve ces propriétés sans couche dense supplémentaire.

## Décision

Après les arbres et avant les herbes, échantillonner les ancres par [Poisson](0031-poisson.md) à distance 12 avec un flux rocks.v1. À partir de 15 % du dénivelé configuré au-dessus de la mer, poser un rocher de 1 × 1. À partir de 30 %, poser une formation de 5 × 3 orientée selon les courbes de niveau locales. Refuser toute emprise qui déborde ou rencontre le masque des exclusions.

L’entité rock-x-y bloque chaque tuile en 2D et forme un prisme plein en 3D. Au sol, tester le disque de [MG-060](0034-collisions-arbres.md) contre le rectangle, tangence libre.

## Conséquences et vérification

Le profil reste compatible. Les entités et la répartition des herbes changent. Vérifier les frontières de blocs, les passages, le rejeu, la tangence et le rendu dans Atlas.
