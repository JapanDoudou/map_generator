# ADR 0041 — Règles de progression du profil Monde

**Statut** — Accepté le 2026-12-31 pour [MG-117](../../tickets/F09.md).

## Contexte et options

Verrouiller un type de biome confond plusieurs [territoires](0040-territoires.md). Une paire de territoires seule ne distingue pas deux passages. Une condition de jeu ne doit pas créer un pont interdit par les [connexions](0023-connexions.md).

## Décision

Le profil v1 accepte un groupe facultatif `progression` lui-même versionné v1. Absent, il laisse le monde libre sans nouveau tirage. Désigner le départ et les territoires par leurs identifiants. Une règle de portée Territory couvre toutes les entrées de la cible. Une règle Passage désigne les deux extrémités d’un seul franchissement, tuiles cardinales ou accès d’un pont existant. Les conditions s’appliquent dans les deux sens.

Distinguer le support Geographic ou Event des prérequis Dungeon et CityEvent. All exige chaque objectif, Any au moins un. Un identifiant de ville peut préciser l’événement. Les objectifs sont des références logiques à lier ultérieurement.

## Conséquences et vérification

Vérifier la structure à la lecture puis la correspondance avec les territoires, les connexions et les ponts avant les routes. Les règles ne réservent encore aucun ouvrage et ne simulent aucun acquis. Les lecteurs stricts anciens peuvent refuser le nouveau champ. Vérifier la relecture, les portes d’entrée, le rejet des traversées interdites et le survol dans Atlas.
