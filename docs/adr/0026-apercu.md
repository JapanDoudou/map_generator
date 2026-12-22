# ADR 0026 — Aperçu synchrone des phases naturelles

**Statut** — Accepté le 2026-12-22 pour [MG-099](../../tickets/F03.md).

## Contexte et options

[ADR 0004](0004-ordonnancement.md) réserve la publication au monde complet. Une file de cartes intermédiaires multiplierait les allocations et laisserait le calcul dépasser la pause. La scène doit rester interchangeable selon [ADR 0011](0011-editeur.md).

## Décision

Le pipeline .NET appelle un observateur optionnel à chaque frontière. Une vue RVB empruntée en lecture seule reste stable pendant le rappel. La copier pour la conserver. Les durées de calcul excluent le rappel. Sans observateur, aucun aperçu ni attente. Les erreurs remontent au demandeur.

Atlas traduit le contrat dans son adaptateur. Le worker attend un acquittement annulable sur une boîte à une place. Seul le thread principal pilote les commandes et la texture. Un aperçu provisoire suspend l’inspection et ne remplace jamais le dernier résultat valide.

## Conséquences et vérification

Le direct dépend du rythme d’affichage. Borner chaque axe à 1024 pixels. Comparer ordre et résultat au batch, vérifier le pas unique, la restauration après annulation, la relance et le rendu graphique.
