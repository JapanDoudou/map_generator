# ADR 0031 — Échantillonnage de Poisson par cellules mondiales

**Statut** — Accepté le 2026-12-30 pour [MG-057](../../tickets/F12.md).

## Contexte et options

Un remplissage glouton par bloc dépend de l’ordre des visites. Un parcours global séquentiel empêcherait le partage du calcul prévu par [ADR 0004](0004-ordonnancement.md).

## Décision

Dans Core, PoissonDisk.Sample produit un masque binaire en coordonnées mondiales. La distance minimale entière en tuiles est strictement positive. Chaque cellule carrée de ce côté, tronquée aux bords, propose un point avec le flux poisson-v1 dérivé de la graine et des coordonnées de cellule. Seules les huit cellules voisines peuvent contenir un conflit. Le plus grand tirage de priorité gagne, puis le plus petit indice de tuile en cas d’égalité. Chaque bloc lit une marge et écrit ses seules ancres.

## Conséquences et vérification

Un candidat battu peut en éliminer un autre. Cette distribution à distance garantie ne cherche donc pas à saturer la carte. Vérifier les distances par paires, les bords, le rejeu monobloc et les variantes de threads. Atlas montre les points sur terre dans la vue Forêt. Les exclusions métier et les arbres relèvent de MG-058.
