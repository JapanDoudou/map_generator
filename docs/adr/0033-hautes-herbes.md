# ADR 0033 — Couche de hautes herbes

**Statut** — Accepté le 2026-12-30 pour [MG-059](../../tickets/F12.md).

## Contexte et options

Une entité par brin alourdirait l’index des objets. Un simple seuil de bruit ne garantit aucune proportion sur une petite île.

## Décision

Ajouter au profil v1 le champ facultatif tallGrassPercent, entier de 0 à 100, avec 12 par défaut. Retenir la proportion demandée, arrondie vers le bas, des tuiles végétalisables libres du monde après plantation des arbres. Écarter toundra et désert. Classer par bruit spatial grass.v1 et humidité, départager les scores égaux en ordre de lecture. Réutiliser le masque d’exclusion comme couche binaire consultable dans EntityStore sans modifier le nombre d’objets.

## Conséquences et vérification

Les anciens profils conservent leur validité. Les aperçus Entités changent dans Atlas et la CLI. Vérifier la saturation, les accès, la contiguïté, le rejeu par blocs et le survol dans Atlas.
