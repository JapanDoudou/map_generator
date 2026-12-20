# ADR 0021 — Biomes terrestres après le climat

**Statut** — Accepté le 2026-12-20 pour [MG-042](../../tickets/F09.md).

## Contexte et options

Réutiliser les noyaux du climat régional lierait la distribution à un seul modèle. Exclure les lits du fond ferait disparaître tous les biomes pendant une crue totale.

## Décision

Conserver la plage biomes du profil v1 et ajouter un groupe facultatif biomeSettings. Dériver séparément la cible et les régions de Voronoï. Sélectionner les affinités climatiques dominantes, puis lisser par majorité synchrone et compter la surface totale par type. Une contrainte non satisfaite interrompt la génération. Zéro désigne mer ou lac. Les lits recouvrent le fond dans les vues. Une région ne confère aucun droit de placement.

## Conséquences et vérification

Les anciens profils gardent deux types. Un ancien lecteur strict peut refuser le nouveau groupe. Vérifier les surfaces après lissage, le masque aquatique, la stabilité par bloc, le survol et la sortie CLI.
