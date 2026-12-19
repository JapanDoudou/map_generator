# Consignes de développement du générateur de mondes

Ces consignes s’appliquent à l’ensemble du dépôt. L’application génère et exporte des mondes complets avant le début d’une partie. Les scènes jouables servent à vérifier les cartes. Les systèmes de gameplay restent hors périmètre.

## Avant de modifier le code

1. Lire [PLAN.md](PLAN.md) pour les invariants et l’ordre de génération. Trouver le ticket dans [BACKLOG.md](BACKLOG.md), puis lire sa fiche dans `tickets/`. L’ordre des tickets décrit la réalisation. Les dépendances de données déterminent l’ordre d’exécution.
2. Identifier le comportement attendu, les consommateurs affectés et le moyen de vérifier le résultat. Si une demande introduit un comportement sans ticket, ajouter une entrée avec un identifiant inédit et un test attendu dans le lot pertinent. Préserver les identifiants existants.
3. Examiner les changements locaux et les conventions du projet. Préserver le travail en cours. Limiter le changement au besoin traité et aux adaptations nécessaires. Éviter les reformatages globaux.
4. Utiliser les versions de Godot .NET et du SDK .NET fixées par le dépôt dès qu’elles existent. Documenter les versions et commandes reproductibles lors de la création du socle. Ne jamais supposer qu’un outil est installé.

## Frontières d’architecture

- **MapGenerator.Core** contient les données, algorithmes, générateurs, validations et formats du monde en C#/.NET. Il fonctionne sans moteur ni interface. Aucun type Godot, état de scène ou chemin de ressource Godot dans ses contrats.
- **MapGenerator.Godot** adapte Core à Godot .NET en C#. Les scènes gèrent l’affichage, la saisie et le cycle de vie. Les nœuds délèguent les calculs au cœur. Ne pas dupliquer une règle métier dans un contrôleur ou un shader.
- **MapGenerator.Cli** appelle le même pipeline avec les mêmes profils, validations et valeurs par défaut. Prévoir des codes de sortie exploitables et des diagnostics précis.
- La CLI et l’adaptateur du générateur actuel dépendent de Core. La scène de génération dépend uniquement d’une interface indépendante du générateur. Les adaptateurs Unity et Unreal consomment le format documenté. Aucun adaptateur ne dicte la structure interne d’un algorithme.
- Un algorithme par classe, un type de bruit par classe. Un générateur assemble les algorithmes et déclare ses entrées, sorties et paramètres. Le coordinateur gère dépendances, reprise et annulation. Exemple concret, le relief et la forêt réutilisent `PerlinNoise` avec des paramètres distincts.

## Éditeur de cartes Godot

- **Séparation physique.** Conserver le cœur C# dans `src/MapGenerator.Core/`. Le dossier du projet Godot est `godot/MapGenerator.Editor/`, distinct de `src/`. Y regrouper `project.godot`, les scènes, thèmes, ressources, scripts et adaptateurs.
- **Scène réutilisable.** Concevoir la scène de génération comme une extension interchangeable. Isoler son code dans `MapGenerator.Editor.Generation` et le branchement à Core dans `MapGenerator.Editor.Adapters.Core`. Injecter le générateur au point d’entrée via un contrat indépendant, sans exposer de types propres à Core à la scène. Vérifier qu’un autre générateur peut être branché sans modifier la scène.
- **Éditeur Godot obligatoire.** Créer et modifier les scènes `.tscn` dans l’IDE Godot. Composer les menus avec des sous-scènes éditables. Ne jamais créer ni instancier d’objet Godot par code, ni construire de menu par script. Si l’éditeur est inaccessible, le signaler et suspendre cette étape.
- **Présentation déclarative.** Créer un thème Godot partagé `.tres` dans l’éditeur. Définir dans l’inspecteur, les scènes et les ressources les styles, la disposition, les paramètres des contrôles et les valeurs initiales. Aucun réglage visuel ni défaut codé en dur dans les scripts. Les scripts relient les actions aux calculs et actualisent les données affichées.
- **Conception de l’interface.** Donner la priorité à la carte. Regrouper les choix par intention de création, avec des valeurs préremplies cohérentes et un volet « Paramètres avancés » replié par catégorie. Par exemple, afficher le nombre de continents directement et réserver l’érosion des côtes aux réglages avancés des continents. Exposer uniquement les réglages opérationnels.
- **Condition de clôture.** Pour chaque ticket de génération, rendre la nouveauté directement testable depuis la scène principale Godot. Au lancement, afficher la génération courante. Garder la carte fixe de `Samples/` comme référence de régression. Avant clôture, lancer la scène en contexte graphique, vérifier le résultat et consigner dans la fiche le parcours de test et les observations. La CLI et les tests sans fenêtre ne suffisent pas.

## Décisions de conception

- **KISS** — choisir la solution la plus simple qui satisfait les tests et les contraintes mesurées. Préférer une fonction pure et des données explicites à une hiérarchie. Introduire une abstraction quand son usage est identifiable.
- **DRY** — centraliser chaque règle, unité, valeur par défaut et conversion. Partager les calculs identiques. Garder séparés deux comportements qui se ressemblent mais évoluent pour des raisons différentes. Un test doit pouvoir détecter une erreur de production sans réutiliser le calcul qu’il vérifie.
- **S, responsabilité unique** — séparer le calcul d’un tracé, la sélection du réseau et sa représentation visuelle.
- **O, ouverture à l’extension** — rendre les variantes réellement prévues substituables, par exemple une source de bruit. Éviter les registres génériques et les interfaces sans consommateur.
- **L, substitution** — préciser unités, bornes, effets de bord et erreurs d’un contrat. Exécuter les mêmes tests de contrat sur ses implémentations.
- **I, interfaces ciblées** — donner à un algorithme uniquement les couches et opérations nécessaires. Préférer des vues en lecture seule aux accès en écriture sur le monde entier.
- **D, dépendances explicites** — fournir les services et stratégies à la construction ou à l’appel. Garder l’assemblage dans les points d’entrée. Éviter les singletons mutables, les dépendances cachées et les états globaux.

## Lisibilité et contrôles automatisés

- Consulter [ARCHITECTURE.md](ARCHITECTURE.md) et ranger les sources et tests par domaine métier. Documenter les écarts du prototype dans cette carte. Garder les hypothèses fixes dans `Samples/` et ne jamais les généraliser au monde cible.
- Les scripts assurent le lint de tout code C#, y compris celui produit par une IA. L’IA exécute `sh scripts/lint.sh` avant livraison et laisse le formatage à `sh scripts/lint.sh --fix`. Elle traite les diagnostics de conception, relance les contrôles et rapporte leur résultat. Une relecture par l’IA ne valide jamais le lint.
- Privilégier les retours anticipés et les gardes. Interdire les ternaires imbriqués et décomposer les expressions complexes en prédicats nommés. Respecter les [règles vérifiées par script](README.md#qualité-c). Conserver le sens et l’ordre d’évaluation des conditions.

## C# et Godot

- Utiliser des noms métier précis en anglais dans le code, la documentation de projet en français et les conventions C# du dépôt. Activer les références nullables. Traiter les avertissements introduits. Nommer les unités ambiguës, par exemple `widthInTiles` et `heightInMeters`.
- Limiter la visibilité des types et membres. Préférer des paramètres typés et immuables pendant un calcul. Valider les données aux frontières, y compris les débordements de dimensions avant allocation.
- Écrire des méthodes dont les entrées, sorties et effets sont lisibles. Commenter les invariants, compromis et raisons d’un choix algorithmique. Documenter la complexité des traitements coûteux.
- Distinguer une contrainte impossible, une annulation et une erreur interne. Fournir l’étape, la contrainte et les coordonnées ou identifiants utiles. Ne pas absorber une exception ni exposer un monde partiel comme valide.
- Réserver le thread principal Godot aux scènes, nœuds, ressources graphiques et contrôles. Les tâches de fond manipulent des données .NET. Transmettre des résultats stabilisés et une progression bornée. Écarter les réponses périmées après relance ou fermeture de scène.
- Éviter les attentes bloquantes dans l’interface. Libérer les abonnements et annuler les tâches à la sortie de scène. Pour les grandes cartes, regrouper les dessins et les instances. Éviter un nœud par cellule.

## Déterminisme et performances

- À graine, configuration effective et version identiques, conserver les couches, entités et graphes quel que soit le nombre de threads ou le découpage. Séparer les durées, horodatages et autres métadonnées variables du résultat comparé.
- Utiliser un générateur pseudo-aléatoire et une dérivation de graines stables et versionnés. Dériver les flux par domaine et identifiant logique. Exclure l’horloge, l’identifiant du thread, `GetHashCode()` et l’ordre de parcours d’une table de hachage des choix reproductibles.
- Fixer les règles d’égalité, l’ordre de fusion et les réductions flottantes sensibles à l’ordre. Utiliser les coordonnées mondiales aux frontières des blocs. Désigner un seul propriétaire par écriture ou produire des résultats locaux à fusionner.
- Borner le parallélisme par le budget CPU et mémoire. Propager `CancellationToken` jusque dans les boucles longues. Borner les tentatives de génération. Éviter les boucles parallèles imbriquées sans budget commun.
- Privilégier les tableaux typés contigus pour les couches et les entités pour les objets individuels. Mesurer temps, allocations et pic mémoire avant et après une optimisation. Ne pas modifier le résultat pour gagner du temps sans expliciter et tester le changement.
- Inclure les paramètres pertinents, les versions et les entrées dans les clés de cache. Comparer chaque régénération partielle à un calcul intégral équivalent. Publier uniquement des résultats complets et validés.

## Invariants à protéger

- Un pixel logique représente une tuile. Distinguer coordonnées, altitude, unités physiques et résolution d’affichage. Conserver les emprises, les collisions 2D et les volumes 3D séparément.
- Un objet couvrant plusieurs tuiles conserve un identifiant stable. Sa suppression préserve les autres objets, y compris sur les cellules partagées.
- Valider les emprises entières, les accès, la largeur des voies et les connexions autorisées par continent. L’usure conserve le graphe logique et respecte le quota convenu.
- Préserver la continuité hydrologique et les coordonnées des ouvertures souterraines. Distinguer distance projetée et longueur parcourue.
- Versionner les formats persistés. Pour tout changement incompatible, documenter la migration ou le refus explicite de l’ancienne version. Tester la lecture des données de référence.

## TDD obligatoire — Red → Green → Refactor

Pour chaque évolution de comportement, y compris les corrections, avancer par petits cycles. Avant de coder, annoncer un plan court avec le résultat attendu et les tests à écrire.

1. **Red** — écrire d’abord un test minimal du prochain comportement observable. L’exécuter avant l’implémentation et vérifier que l’échec correspond au comportement manquant. Corriger les erreurs d’environnement ou de préparation indépendantes. Si le test passe déjà, vérifier la couverture existante et clarifier le cas manquant avant de modifier le code.
2. **Green** — écrire le minimum de code pour satisfaire le test. Relancer le même test et les tests voisins. Garder les attentes intactes sauf erreur démontrée dans la spécification du test.
3. **Refactor** — une fois les tests verts, simplifier selon DRY, KISS et SOLID. Relancer les tests après chaque modification, puis la suite complète avant clôture. Conserver les tests de régression.

Consigner dans le suivi du ticket le test, la commande, la cause observée en Red et le résultat en Green après refactorisation. Ne jamais reconstituer une preuve Red a posteriori. Pour une refactorisation sans changement de comportement, commencer par des tests de caractérisation verts. Pour la documentation seule, contrôler les liens et la cohérence.

## ADR — Décisions d’architecture

- Avant une décision structurante, consulter les ADR de `docs/adr/`. Rédiger une proposition avant d’implémenter tout changement durable de frontière de module, dépendance majeure, contrat public, format persistant, stratégie de concurrence ou garantie de déterminisme. Les détails locaux et réversibles restent dans le ticket.
- Créer un fichier par décision, numéroté dans l’ordre `NNNN-titre-court.md`. Suivre [ADR 0001](docs/adr/0001-separer-core-et-adaptateurs.md). Indiquer statut, date, ticket, contexte, options et compromis, décision motivée, conséquences et méthode de vérification. Relier la fiche et l’ADR dans les deux sens.
- Distinguer les statuts Proposé, Accepté, Rejeté et Remplacé. En cas de changement, conserver le raisonnement historique, créer un nouvel ADR et relier les deux décisions. Mettre à jour le plan et les tests des invariants concernés.

## Tests et clôture

- Tout changement de comportement livré inclut ses tests automatisés dans le même changement. Le test du ticket est un minimum. Couvrir chaque nouvelle classe et branche métier pertinente, les limites, les entrées invalides et les erreurs. Pour la documentation seule, vérifier les liens et la cohérence des références.
- Pour un bug, reproduire d’abord la régression, constater l’échec pour la raison attendue, corriger puis conserver le test. Réduire les cas procéduraux à une graine, un profil et si possible une petite grille.
- Tester les algorithmes dans Core, les contrats entre modules en intégration, les commandes par leurs sorties et les scènes Godot en mode sans fenêtre lorsque possible. Vérifier les rendus avec un contexte graphique adapté. Un test sans fenêtre ne valide pas à lui seul un rendu.
- Pour tout calcul parallèle affecté, comparer 1, 2, 4 threads et le mode automatique, avec des dimensions non divisibles par les blocs. Synchroniser les tests par événements contrôlés. Éviter les attentes temporelles arbitraires.
- Utiliser des oracles indépendants, des invariants et des références versionnées. Examiner et expliquer chaque différence avant de mettre à jour une référence. Ne pas désactiver un test en échec pour clôturer un ticket.
- Lancer les tests ciblés puis les suites concernées. Avant livraison, exécuter la suite complète disponible. Consigner dans la fiche le nom des tests, les commandes réelles, les résultats et les limites de vérification. Garder ouvert tout ticket dont un contrôle requis reste à faire.
- Mettre à jour le plan et le backlog si un contrat ou un livrable change. Dans le compte rendu, distinguer ce qui est réalisé, vérifié et encore incertain. Ne jamais déclarer une commande réussie sans l’avoir exécutée.

## Publication après chaque ticket

Après chaque ticket validé, appliquer systématiquement la skill [finish-ticket](skills/finish-ticket/SKILL.md) pour mettre à jour le changelog, créer un commit Conventional Commits et pousser la branche. Cette demande permanente couvre les publications normales du projet. Respecter toute consigne ponctuelle contraire de l’utilisateur. Vérifier le résultat distant avant d’annoncer la publication.
