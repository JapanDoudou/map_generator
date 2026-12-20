# ADR 0016 — Réglages d’hydrologie

**Statut** — Accepté le 2026-12-20 pour [MG-089](../../tickets/F08.md).

## Contexte et options

Les seuils des [sources](0015-apports.md) sont fixes dans les aperçus. Un réglage propre à Atlas rendrait la CLI incapable de rejouer le monde.

## Décision

Ajouter le groupe optionnel `hydrology` au profil v1. Les anciens profils gardent le bassin minimal de 128 tuiles, l’altitude minimale de 800 mètres au-dessus de la mer et une unité de pluie par tuile terrestre. Le contrat de génération accepte un groupe facultatif indépendant de Core. Les valeurs initiales et la disposition du volet repliable sont déclarées dans la scène.

## Conséquences et vérification

Vérifier la relecture des profils et les limites, la parité CLI et Atlas ainsi que l’effet des réglages dans la scène. Les anciennes versions qui rejettent les champs inconnus nécessitent de retirer le groupe pour revenir aux réglages historiques.
