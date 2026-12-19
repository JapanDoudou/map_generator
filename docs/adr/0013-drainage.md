# ADR 0013 — Surface de drainage indépendante

**Statut** — Accepté le 2026-12-19 pour [MG-036](../../tickets/F08.md).

## Contexte et options

Remplir les cuvettes dans l’altitude physique effacerait les dépressions et changerait les pentes utilisées par le placement. Classer toute eau basse comme océan confondrait les lacs intérieurs et la mer.

## Décision

Conserver le relief physique. Dans Core, calculer une surface en mètres et distinguer océan, lac et terrain. L’eau au niveau marin ou en dessous rejoint l’océan par quatre voisins depuis les bords. Les autres eaux basses sont des lacs. Ces eaux sont des exutoires au niveau marin. Priority-Flood parcourt huit voisins par altitude croissante puis indice linéaire. Un point déclaré dans une cuvette retient toute sa partie inondée au niveau du col. Sans déclaration, seules les eaux basses enclavées restent en lac.

## Conséquences et vérification

Le relief et le PGM restent inchangés. La CLI et Atlas partagent le rendu des lacs. Vérifier deux cuvettes, les contacts diagonaux, l’absence d’exutoire, l’annulation et les couleurs. Les directions aval relèvent de MG-037.
