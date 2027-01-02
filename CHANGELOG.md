# Historique des versions

## À publier

### Corrections

- MG-045 — Atlas affiche directement la vue Réseau avec les villes, villages, routes et un pont. Les symboles restent lisibles en fenêtre réduite.

- MG-097 — Atlas retrouve les biomes secs compatibles lors du passage à sept types et signale quand une contrainte oblige à conserver la carte précédente.

- MG-096 — Le biome dominant de chaque région de Voronoï influence les transitions. Atlas montre les limites et le numéro des régions.

- MG-090 — Atlas permet de réduire les longs alignements des fleuves sur la grille en réglant leur sinuosité.

- MG-088 — Les continents suivent un bruit mondial et forment des détroits irréguliers avec des surfaces variées.

- MG-085 — Placement et Vue d’ensemble affichent le même réseau relié aux localités calculées.
- MG-084 — Routes lissées et portes raccordées aux rues des quatre lieux témoins.

### Ajouts

- MG-120 — Réserver les ruines et monuments avant les routes, imposer des origines et inspecter les entrées dans Atlas.

- MG-053 — Les camps imposés rejoignent une ville par un sentier. Les camps isolés respectent une distance minimale aux voies. Une grille QA accompagne les essais dans Atlas et la CLI.

- MG-052 — Les routes contournent les emprises des donjons. Atlas affiche leurs entrées et la CLI indique leur répartition en surface et en sous-sol.

- MG-129 — Les territoires, localités et services urbains reçoivent des noms reproductibles. Le profil accepte un lexique personnalisé.

- MG-124 — Les frontières réservent les passages avant les localités et les obstacles. Réseau distingue les portes géographiques et événementielles.

- MG-117 — Le profil Monde décrit les frontières, les passages et les conditions de donjon ou de ville. Atlas affiche les règles au survol.

- MG-116 — Atlas indique les territoires, leurs voisins et leur difficulté. Le constructeur et la décomposition de NaturalTerrain gagnent un dernier argument Territories.

- MG-115 — La vue Réseau indique marais et zones inondables. Le constructeur et la décomposition de NaturalTerrain gagnent un dernier argument Wetlands.

- MG-114 — La vue Réseau distingue les plages accessibles, les plages sans sortie et les falaises. Le constructeur et la décomposition de NaturalTerrain gagnent un dernier argument Coast.

- MG-119 — Atlas affiche les baies et les filons de fer. Le profil JSON permet de fixer un quota par ressource.

- MG-118 — Le relief détermine les rochers et formations visibles dans Entités. Atlas indique leurs collisions en 2D et au sol en 3D.

- MG-131 — Dans Monde et Ville, écarter ou rapprocher deux doigts sur le trackpad ajuste le zoom autour du pointeur.

- MG-061 — Dans Atlas, le clic droit coupe ou restaure un arbre. Maj + clic droit recharge les coupes enregistrées pour la même configuration sans modifier le monde généré.

- MG-060 — Les arbres contigus forment une barrière en 2D et laissent un passage entre les troncs en 3D. Atlas indique les deux collisions au survol.

- MG-059 — Atlas et la CLI affichent les hautes herbes par plages. Le profil règle la couverture des tuiles libres en préservant les sentiers.

- MG-058 — Atlas et la CLI affichent les bosquets selon le climat et le biome. Survoler un arbre dans Entités indique son espèce et son identifiant.

- MG-057 — La vue Potentiel forestier montre les points de placement en rose. Leur espacement minimal est maintenu aux frontières des blocs.

- MG-103 — Les villes suivent leurs rues. Atlas liste la place, l’hôtel, l’épicerie et la forge et permet de les repérer dans le monde.

- MG-102 — Atlas permet de choisir le profil des villes du monde et d’inspecter les raccordements et les maisons.

- MG-101 — Le monde et la CLI génèrent les villes selon leur profil, leur terrain et leurs portes. Les anciens profils conservent leurs maisons témoins.

- MG-100 — L’atelier Ville propose une simulation autonome et des profils urbains JSON réutilisables.

- MG-049 — Les villes découpent les façades en parcelles et orientent chaque maison vers une rue.

- MG-048 — Les rues suivent le relief et relient les portes à une place centrale. Les espaces libres délimitent les îlots.

- MG-046 — Dans Atlas, la huitième phase et la vue Entités affichent les localités et leurs maisons témoins. Le bouton Voir une maison centre la carte sur chaque ancre. La CLI exporte la couche dans `.entities.ppm`. Recompiler les clients de GenerationPipeline.Run pour son nouveau résultat GenerationResult.

- MG-099 — Atlas affiche sept phases de génération en direct avec historique, pause, pas unique, reprise, annulation et mode batch.

- MG-045 — Atlas place les villes et villages sur les continents générés, relie leurs portes aux routes et raccorde les accès des ponts. La CLI exporte la vue Réseau.

- MG-044 — La vue Réseau et la CLI montrent les ponts entre continents. Atlas règle leur portée et le dénivelé des accès.

- MG-043 — Atlas et les profils proposent trois modes de connexion et des exceptions par paire de continents. Atlas affiche les règles après génération.

- MG-098 — Atlas démarre en QHD (2560 × 1440) avec la même grille de départ.

- MG-042 — Atlas affiche de deux à sept biomes selon le climat, avec surfaces minimales et lissage réglables. La CLI exporte une vue biomes.

- MG-095 — Atlas compare deux climats au même zoom. La CLI exporte les trois vues climatiques.

- MG-094 — Le modèle atmosphérique par défaut transporte l’humidité selon le vent et assèche le versant abrité.

- MG-093 — Le modèle régional de Voronoï mélange des climats locaux sur des frontières déformées par deux bruits.

- MG-041 — Atlas calcule le climat latitudinal et affiche les mesures au survol.

- MG-092 — Atlas propose trois préréglages par ligne pour le nombre, la longueur moyenne et la sinuosité des cours d’eau.

- MG-091 — Atlas démarre en fenêtre Full HD (1920 × 1080) et conserve la grille initiale de 1024 × 1024 tuiles.

- MG-040 — Atlas et la CLI distinguent eau calme, rapides et cascades. Atlas affiche la pente et permet de régler les distances et les deux seuils.

- MG-039 — Les ruisseaux rejoignent les rivières et les exutoires. Atlas règle leur seuil de débit, leur largeur et le creusement des lits.

- MG-089 — Atlas et les profils permettent de régler la pluie, le bassin minimal et l’altitude des sources.

- MG-038 — La carte de relief indique les sources en altitude et le survol affiche le débit relatif cumulé.

- MG-037 — Le survol indique la tuile aval, le lac ou l’océan. Les plateaux se drainent sans cycle.

- MG-036 — Atlas et la CLI distinguent les lacs de l’océan et calculent la surface de drainage sans modifier le relief.

- MG-087 — Atlas ouvre le relief généré dans Godot avec trois vues, des réglages avancés par catégorie et un générateur interchangeable.

- MG-035 — recompter et réparer les terres après seuillage.

- MG-034 — produire le relief et son aperçu de 1024 × 1024 tuiles.

- MG-033 — faire croître les continents séparés par la mer.

- MG-032 — départager les régions de Voronoï.

- MG-031 — composer les octaves de Perlin.

- MG-086 — Contrôle automatique de la lisibilité C# en local et en CI, sources et tests organisés par domaine, prototype isolé et documenté.

- MG-030 — Réseau inspectable avec variantes, coûts, usure et export JSON du prototype.
- MG-029 — Usure déterministe par axe ou surface avec attribution unique des carrefours.
- MG-028 — Recherche bornée de réservations alternatives et diagnostic des groupes isolés.
- MG-027 — Seuil de détour et raccordement des routes secondaires, chemins et sentiers aux axes existants.
- MG-026 — Sélection déterministe et diagnostic des composantes isolées.
- MG-025 — Recherche de voisins plus éloignés lorsque le réseau reste séparé.
- MG-024 — Ponts et gués selon la portée et la profondeur, route inspectable dans Godot.
- MG-023 — Validation des diagonales et rasterisation de toute la largeur de voie.
- MG-022 — Choix des portes selon le trajet et les deux raccordements internes.
- MG-021 — Recherche de route optimale avec virages et diagonales protégées.
- MG-020 — Grille de coûts et obstacles routiers configurables.
- MG-019 — Vue de placement automatique avec portes, score, motifs de rejet et recherche bornée.
- MG-018 — Portes orientées avec vérification de la largeur du centre de la localité à la sortie.
- MG-017 — Réservations sans chevauchement avec espacement minimal et ordre stable à score égal.
- MG-016 — Contrôle des rectangles et masques irréguliers avec motif de refus.
- MG-015 — Distance aux obstacles et comptage des tuiles interdites par rectangle.
- MG-014 — Progression et annulation depuis Godot avec conservation de la dernière carte terminée.
- MG-013 — Aperçu interactif avec zoom, déplacement et inspection des quatre vues dans Godot.
- MG-012 — Calcul multithread par blocs avec marges de lecture et écritures disjointes.
- MG-011 — Ordonnancement des étapes avec validation du graphe et plafond commun de tâches.
- MG-010 — Carte fixe de 512 × 512 tuiles et aperçu de la CLI avec trois villes, un village, une rivière, une crête et une baie.
- MG-009 — Calcul des octets nécessaires et refus avant allocation en cas de dépassement.
- MG-008 — Commande profile pour valider un profil v1 et enregistrer ses valeurs effectives.
- MG-007 — Séquences pseudo-aléatoires reproductibles par étape et entité.
- MG-006 — Profils avec plages inclusives et nombre de villages configurable par continent.
- MG-005 — Grille typée avec échelles moteur et physique indépendantes.
- MG-004 — Test sans fenêtre de la scène principale Godot et de son initialisation C#, en local et dans GitHub Actions.
- MG-003 — Comparateur de couches pour les tests, avec localisation de la première cellule différente et affichage des deux valeurs.
- MG-002 — Commande de tests commune au poste de développement et à GitHub Actions, avec rapport conservé en cas d’échec.
- MG-001 — Socle C# comprenant Core, la CLI et le projet Godot .NET, avec contrôle des dépendances.
- Contrôle des messages Conventional Commits et procédure de publication par ticket.
