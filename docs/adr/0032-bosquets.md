# ADR 0032 — Arbres individuels après les routes

**Statut** — Accepté le 2026-12-30 pour [MG-058](../../tickets/F12.md).

## Contexte et options

Un masque de forêt seul perd les identifiants. Tirer les arbres avant les localités introduirait une dépendance circulaire avec le coût des voies.

## Décision

Dans la phase Entités, filtrer les ancres de [MG-057](0031-poisson.md) espacées de huit tuiles par le potentiel climatique existant (humidité, température et densité), le biome et deux échelles de Perlin du flux groves.v1. Le seuil spatial commun aux voisins dessine les bosquets. Indexer chaque arbre de 3 × 3 par son pied au centre du bord sud et son identifiant tree-x-y. Réserver toute la surface des sites, y compris les coins hors du contour urbain, les voies, portes et axes de ponts. Exclure mer, lacs et lits sur toute la couronne.

## Conséquences et vérification

Le profil v1 reste lisible. Le contenu de la phase Entités et son aperçu changent même sans localité. Les collisions relèvent de MG-060. Comparer les densités extrêmes et le rejeu par blocs, vérifier chaque emprise et inspecter les arbres dans Atlas.
