# ADR 0007 — Réseau routier déterministe

**Statut** — Accepté le 2026-12-17 pour [MG-025 à MG-030](../../tickets/F06.md).

## Contexte et options

Choisir le voisin le plus proche peut isoler une ville. Modifier directement les pixels pour simuler l’usure fait perdre la connectivité.

## Décision

Core identifie les lieux par indice stable et calcule les paires non orientées en parallèle dans des emplacements distincts. Réduire les résultats dans un ordre fixe. Examiner toutes les paires du prototype, permettre des vagues de voisins pour les essais de repli. Conserver les candidats, la sélection par coût, les axes et le masque d’usure séparément. CLI et Godot consomment le même calcul.

## Conséquences et vérification

Le prototype paie le coût quadratique du calcul exhaustif. Un voisinage limité peut écarter une route moins coûteuse. Vérifier les ordres, les composantes, les jonctions, les quotas et la concordance des adaptateurs avec `sh tests/run.sh`.
