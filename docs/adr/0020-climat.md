# ADR 0020 — Climat après le drainage

**Statut** — Accepté le 2026-12-20 pour [MG-041 et MG-093 à MG-095](../../tickets/F09.md).

## Contexte et options

Comparer plusieurs climats sur le même relief exige de conserver les écoulements. Recalculer les pluies du ruissellement à partir du climat créerait une dépendance circulaire. Calculer le climat dans Atlas exclurait la CLI.

## Décision

Étendre le profil v1 par un groupe facultatif climate. Un modèle fournit température de base et humidité par tuile. Le calcul commun applique altitude, pluie et distance à l’eau puis estime le potentiel forestier. Les couches expriment des degrés Celsius et deux pourcentages. Les modèles régionaux utilisent des flux dédiés. Le modèle atmosphérique parcourt chaque ligne dans le sens du vent avant les corrections locales. Il deviendra le défaut une fois validé.

## Conséquences et vérification

Conserver le rendu naturel et les anciens profils en entrée. Les anciens lecteurs stricts peuvent refuser un profil réécrit avec le nouveau groupe. Dans Atlas les lectures sont facultatives pour un générateur tiers. Comparer les couches à graine constante, vérifier les gradients, le relief inchangé et les transitions sur des terrains contrôlés.
