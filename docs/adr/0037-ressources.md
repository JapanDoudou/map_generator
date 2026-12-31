# ADR 0037 — Sites de ressources et filons

**Statut** — Accepté le 2026-12-31 pour [MG-119](../../tickets/F12.md).

## Contexte et options

Des quotas fixes par défaut rendraient impossibles d’anciens profils sans milieu compatible. Compter chaque tuile de minerai séparément fragmenterait les filons aux frontières de blocs.

## Décision

Ajouter au profil v1 deux nombres entiers facultatifs, `berryBushes` et `ironVeins`. L’absence du champ ou la valeur JSON `null` sélectionne tous les sites compatibles. Zéro désactive la ressource. Un nombre positif impose un quota mondial exact d’entités.

Repérer avant les localités des sites [Poisson](0031-poisson.md) espacés de 14 tuiles dans le flux resources.v1. Les baies poussent sur une tuile terrestre hors désert et toundra, avec une humidité d’au moins 35 % et une altitude relative inférieure à 15 % du dénivelé configuré au-dessus de la mer. Chaque filon de fer occupe sept tuiles terrestres consécutives à partir de ce seuil d’altitude. L’ancre au centre porte l’identifiant unique.

Après les rochers, écarter les emprises touchant une exclusion et tirer sans remise par ressource dans l’ordre mondial des candidats. L’espacement des ancres garantit que les emprises de rayon trois ne se chevauchent jamais. Signaler le quota demandé et le nombre de sites disponibles en cas d’impossibilité.

## Conséquences et vérification

Ces entités traversables réservent leur surface avant les hautes herbes. Les profils existants restent lisibles. Vérifier les quotas, le rejeu, les exclusions, l’inspection sur toute l’emprise dans Atlas et le diagnostic CLI.
