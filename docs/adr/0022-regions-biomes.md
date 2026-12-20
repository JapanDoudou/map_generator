# ADR 0022 — Régions des biomes

**Statut** — Accepté le 2026-12-20 pour [MG-096](../../tickets/F09.md).

## Contexte et options

Dans MG-042, les noyaux décalaient seulement les affinités locales. Imposer un type unique par noyau empêcherait de demander cinq types pour un seul noyau et effacerait les contrastes locaux.

## Décision

Conserver le propriétaire de chaque tuile terrestre dans BiomeMap, de 1 à 64, avec zéro en mer et en lac. Les tuiles votent par région parmi les types sélectionnés. Favoriser le gagnant sur les transitions compatibles avant le lissage. Les identifiants sont propres aux biomes et distincts des continents. Le rendu commun trace les limites terrestres et le survol Atlas indique le propriétaire.

## Conséquences et vérification

Le constructeur de BiomeMap reçoit une couche supplémentaire. Le profil reste inchangé. Vérifier le vote à climat local fixe, la présence des limites et la comparaison de deux découpages à climat inchangé.
