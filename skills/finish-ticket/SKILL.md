---
name: finish-ticket
description: Clôturer chaque ticket MG du projet map_generators après validation, tenir le changelog, créer un commit Conventional Commits et le pousser. Utiliser aussi pour reprendre une publication interrompue.
---

# Clôture et publication

1. Lire AGENTS.md et la fiche. Vérifier la branche, le suivi distant, les modifications et les commits non publiés. Si le ticket possède déjà son commit, reprendre au push. Préserver les changements étrangers et leur indexation.
2. Exécuter les contrôles du ticket et les suites affectées. Consigner les preuves, puis cocher le ticket uniquement si elles sont concluantes. Ajouter dans CHANGELOG.md sous « À publier » une ligne `- MG-123 — effet observable` dans la rubrique appropriée. Pour une livraison explicitement demandée, regrouper les entrées sous la version SemVer et sa date, puis rouvrir « À publier ». Ne pas créer de version ou de tag par ticket.
3. Vérifier le diff, les nouveaux fichiers et l’absence de secrets. Indexer uniquement les chemins du ticket, sa fiche et le changelog. Examiner `git diff --cached` et `git diff --cached --check`. Si l’index contient un autre travail, l’isoler sans le modifier.
4. Exécuter `git -c core.hooksPath=.githooks commit -m "feat(core): décrire le changement (MG-123)"` avec le type, la portée et l’identifiant réels. Utiliser `!` pour une rupture de compatibilité. Un commit par ticket. Vérifier le résultat avec `git show --stat HEAD`.
5. Utiliser la branche suivie ou, à défaut, la branche courante sur origin si la cible est certaine. Récupérer le distant et vérifier que son sommet est ancêtre de HEAD ou que la branche est nouvelle. Effectuer un push normal, avec suivi au premier envoi. En cas de divergence, conserver les commits et signaler le conflit. Ne jamais forcer.
6. Comparer le SHA distant via `git ls-remote` à celui de HEAD et vérifier le statut. Rapporter séparément validation, commit et push. En cas de blocage, préciser l’étape à reprendre sans dupliquer le commit.
