# Générateur de mondes ouverts — plan de conception

[Backlog ordonné, livrables et tests par ticket](BACKLOG.md)

Voir [l’architecture actuelle et les écarts du prototype](ARCHITECTURE.md). Les réglages de la carte témoin restent propres au scénario de régression.

## 1. Ordre de génération proposé

**Relief → eau → biomes → réservations → routes → quartiers → végétation → usure → validation et export.**

Le générateur décide en deux temps pour les villes. Il choisit d’abord un terrain et plusieurs accès possibles. Les routes déterminent ensuite les accès utilisés. Le générateur urbain prolonge ces routes à l’intérieur de la ville. Cette séparation permet de déplacer une porte sans reconstruire un quartier.

| Approche | Quand la choisir | Conséquence |
|---|---|---|
| Terrain en premier, villes en deux temps | Monde naturel, nombre de villes imposé | Il faut vérifier qu’il existe assez de sites accessibles avant de détailler le monde. Choix proposé. |
| Villes en premier | Capitale ou ports imposés par un scénario | Réserver leurs emprises comme contraintes du relief, puis recalculer l’eau et vérifier les sites. |
| Routes en premier | Colonne vertébrale imposée, par exemple une ancienne voie impériale | Réserver un couloir avant le relief, puis ajuster le tracé aux pentes et aux franchissements. |

Exemple de décision locale — une cellule de Voronoï couvre une baie et une plaine. Son centre tombe en mer. On conserve la région pour la diversité spatiale. On cherche sur la plaine une emprise entière avec une sortie praticable. Si elle manque, on essaie une autre région. Un biome peut contenir plusieurs villes ou aucune.

La [génération urbaine partagée](docs/adr/0028-villes.md) applique un profil unique à toutes les villes du monde. Le profil `city` v1 contient le côté en tuiles (32 à 256), le côté de la place (4 à 24 avec six tuiles de marge de chaque côté), la densité de rues secondaires, le pourcentage de parcelles bâties et l’influence de la pente (0 à 100). La simulation fournit ses propres portes, relief et graine. Le [contour urbain](docs/adr/0029-contour-urbain.md) suit les voies à six pas cardinaux au maximum dans cette réservation. Les trois bâtiments les plus proches de la place accueillent dans l’ordre un hôtel, une épicerie et une forge selon le nombre de parcelles bâties. Sans profil urbain, les mondes v1 gardent leur réservation 8 × 8 et la maison témoin.

## 2. Contrat du monde et configuration

- Un pixel logique représente une tuile de jeu ou une unité du moteur. Le profil d’import fixe le nombre d’unités moteur par tuile. Une conversion physique distincte en mètres par tuile sert aux calculs de pente. Origine en haut à gauche, x vers la droite, y vers le bas. Altitude en mètres sur un axe distinct. Dimensions entières indépendantes de la résolution d’affichage.
- Un projet contient une graine, les versions du générateur et du format, un profil de paramètres et les éventuelles contraintes manuelles. Sauvegarder les valeurs effectives, y compris les valeurs par défaut.
- Distinguer les contraintes obligatoires des préférences pondérées. Un nombre exact demandé doit être atteint ou faire l’objet d’un diagnostic. Pour une plage, tirer une cible reproductible et la consigner.
- Les limites X dépendent de la surface utilisable, des distances minimales et du budget mémoire. Contrôler les impossibilités évidentes avant le calcul, puis les contraintes réelles après chaque étape. Borner les tentatives et identifier la contrainte bloquante.

| Groupe | Réglages à exposer |
|---|---|
| Monde | largeur, hauteur, échelle, graine, taille des blocs, budget mémoire, nombre maximal de threads (automatique ou explicite), tentatives |
| Terrain | continents ≥ 1, aire minimale, séparation, îlots autorisés, paramètres par continent et connexions par paire, niveau marin, altitude, paramètres par bruit |
| Eau et climat | sources, seuils de débit, lacs, rapides, température, humidité, biomes terrestres ≥ 2, surfaces minimales et transitions |
| Habitat | nombres de villes et villages, tailles, formes, pente, distance à l’eau, espacement, densité, accès, styles |
| Réseau | hiérarchie, largeurs, coûts, pente maximale, ponts, gués, traversées maritimes, détours, boucles, usure par tronçon |
| Exploration | camps, grottes ≥ 0, donjons ≥ 1, répartition extérieur/souterrain, ouvertures, dimensions, accès |
| Végétation | espèces, densités, taille des bosquets, distance entre arbres, hautes herbes, dégagement des voies |
| Sorties | couches, encodages, découpage, palettes, correspondances de tuiles et ressources 3D |

Chaque classe expose ses paramètres typés, unités, bornes et valeurs par défaut. L’interface et la ligne de commande partagent le même schéma. Les règles de cohérence restent vérifiées pour tous les profils.

### Objets couvrant plusieurs tuiles

Une entité possède un identifiant unique, une ancre en coordonnées mondiales, une orientation et une référence à un modèle partagé. Le modèle décrit séparément l’espace réservé au placement, le dessin, le masque de collision 2D et les volumes de collision 3D. L’index spatial permet de retrouver les entités depuis chaque tuile couverte, y compris si plusieurs feuillages se superposent.

[MG-046](tickets/F10.md) ajoute l’index après le réseau. L’ancre locale se mesure depuis le coin supérieur gauche du modèle orienté nord. Les rotations cardinales conservent sa position mondiale. Le profil historique montre une maison témoin par ville. Les profils urbains utilisent les parcelles de MG-049. Voir [ADR 0027](docs/adr/0027-entites.md).

| Objet témoin | Placement | Collision 2D | Collision 3D |
|---|---|---|---|
| Maison de 5 × 4 tuiles | Réserver 20 cases et dégager le seuil extérieur | Murs bloquants, porte accessible | Volumes des murs et ouverture à l’échelle du moteur |
| Arbre de 3 × 3 tuiles, exemple | Ancre au pied du tronc, couronne étendue | Masque configurable, éventuellement plein sur les 9 cases | Cylindre autour du tronc, passage possible sous les branches |

Deux arbres contigus restent deux entités. Leur masque 2D peut former une barrière continue alors que l’espace entre les troncs laisse passer un personnage 3D. Vérifier les accès obligatoires pour chaque profil ciblé, avec son gabarit de personnage. À la destruction, retirer uniquement les contributions de l’arbre concerné et recalculer la collision locale à partir des objets restants.

## 3. Construction physique

Le [relief](docs/adr/0010-terrain.md) conserve la bordure océanique et le groupe optionnel `terrain` du profil v1. La [croissance v2](docs/adr/0012-continents.md) place chaque noyau dans l’espace disponible, évalue les côtes dans un champ mondial et réserve les bras de mer autour des terres acquises. Un échec après quatre dispositions ne prouve pas une impossibilité générale.

1. **Continents.** Placer N noyaux espacés, faire grandir des masses connexes jusqu’aux surfaces cibles, réserver des bras de mer entre elles. Déformer les côtes par bruit. Combiner distance au rivage, chaînes de montagnes et plusieurs fréquences de Perlin pour produire la carte d’altitude. Appliquer le niveau marin puis recompter les terres connexes par voisinage à quatre directions. Distinguer les îlots par aire. Corriger ou relancer si deux continents fusionnent ou si une masse se fragmente. Vérifier de nouveau après toute modification du relief.
2. **Hydrologie.** Identifier l’océan par quatre voisins depuis les bords et conserver en lacs les eaux basses enclavées ([ADR 0013](docs/adr/0013-drainage.md)). Conserver les dépressions choisies comme lacs et résoudre les autres cuvettes sur une surface de drainage par Priority-Flood. La [sinuosité](docs/adr/0018-sinuosite.md) pondère les descentes et les coûts de traversée des plateaux. À zéro, retrouver le [D8 classique](docs/adr/0014-directions-aval.md). Calculer une direction aval par cellule parmi huit voisins, puis cumuler les apports de pluie de l’amont vers l’aval. Sélectionner la première source alimentée de chaque branche qui respecte les seuils de bassin et d’altitude ([ADR 0015](docs/adr/0015-apports.md)). Le [profil et Atlas](docs/adr/0016-reglages-eau.md) règlent le bassin minimal, l’altitude des sources et la pluie uniforme. Les affluents rejoignent le même réseau. Les [lits](docs/adr/0017-lits.md) ont une largeur nominale impaire et une emprise limitée à leur continent. Le profil règle le seuil de rivière, la largeur maximale et le creusement cible. Terminer en mer ou dans un lac déclaré. Vérifier le profil du lit sur le relief final, creuser si nécessaire et recalculer le drainage affecté.
3. **[Eau rapide](docs/adr/0019-courants.md).** Stocker direction, débit estimé, largeur, pente du lit et catégorie. Mesurer la chute d’altitude sur une distance horizontale configurable le long du cours, diagonales comprises. Une eau courante dépassant le seuil de pente devient un rapide, une rupture forte peut devenir une cascade. C’est une règle de jeu configurable. Une tuile 2D peut lire directement la catégorie et la direction.
4. **[Climat](docs/adr/0020-climat.md) et [biomes](docs/adr/0021-biomes.md).** Choisir un modèle latitudinal, régional ou atmosphérique avant la distribution des biomes. Estimer température et humidité selon latitude, altitude, pluie et proximité de l’eau. Sélectionner les types demandés parmi les climats compatibles. Faire voter les tuiles dans chaque [région de Voronoï](docs/adr/0022-regions-biomes.md) pour départager les biomes compatibles dans les zones de transition. Vérifier les surfaces minimales après lissage. Conserver séparément le biome de fond et l’occupation humaine. Estimer dès ici la densité forestière qui influencera le coût des routes.

## 4. Réserver les lieux avant de tracer

- Construire des masques par usage à partir de la terre ferme, des pentes, des crues, des falaises et des exclusions. Une distance aux obstacles élimine rapidement les centres trop proches du rivage. Pour une emprise rectangulaire, une table de sommes cumulées compte les cellules interdites en temps constant. Pour une forme irrégulière, vérifier le masque exact avant validation.
- Classer les emprises admissibles selon l’accès à l’eau douce, la surface plane, les ressources, la diversité régionale et l’accessibilité. Appliquer les distances minimales et réserver les meilleurs sites compatibles. Pour un port, séparer explicitement quais et bâtiments terrestres.
- Chaque ville ou village fournit un polygone, des zones constructibles et plusieurs portes candidates avec orientation, largeur et possibilité de rejoindre un centre interne. Vérifier aussi le dégagement extérieur. Conserver des sites de repli.
- Réserver les grands donjons extérieurs, les entrées de grottes et les camps imposés avant les routes. Définir quels lieux exigent une liaison, un sentier discret ou un isolement. Les petits camps opportunistes peuvent ensuite être choisis selon la distance au réseau.

Dans le [réseau du terrain naturel](docs/adr/0025-reseau-naturel.md), `citiesPerContinent` vaut zéro par défaut pour préserver les profils naturels. De 1 à 12, les localités et leurs routes sont générées après réservation des ponts. Les contingents de villages proviennent de `villages` et de `villageOverrides`. Les routes restent sur la plus grande zone sèche de chaque continent et relient les accès des ponts. Les emprises de villes et villages réservent les futurs quartiers.

Les [camps](docs/adr/0045-camps.md) demandés par le profil occupent 5 × 5 tuiles réservées après les donjons et avant les routes. Relier leur approche sud par un sentier. Les petits camps isolés de 3 × 3 ne sont posés qu’après les rues, selon la distance de toute leur emprise aux voies et ponts.

Les [ruines et monuments](docs/adr/0046-exploration.md) sont facultatifs dans le profil. Après les camps desservis, réserver les ruines imposées, puis compléter les quotas avant les routes. Garder la distance demandée entre emprises et localités et protéger l’entrée sud et son dégagement. Aucun sentier automatique à cette étape.

### Grottes et donjons

Une grotte est un volume souterrain. Un donjon est une zone de jeu qui peut occuper une grotte ou une emprise de surface. Compter séparément les deux. Avec zéro grotte, tous les donjons doivent être extérieurs. Refuser une configuration qui impose simultanément une grotte absente et un donjon en grotte.

Les [réservations de donjons](docs/adr/0044-reservations-donjons.md) suivent les localités et précèdent les routes. Réserver 11 × 11 tuiles en extérieur ou 3 × 3 à l’entrée d’un donjon souterrain, avec couronne sèche de contournement. Le champ facultatif `undergroundDungeons` impose le nombre souterrain. Les profils sans ville, sans grotte et sans demande explicite de donjons conservent le mode terrain seul.

Conserver les coordonnées mondiales des ouvertures et une profondeur ou un étage. Le plan souterrain utilise la même échelle avec un décalage d’origine si on le recadre. Entre (40, 70) et (140, 70), la distance projetée vaut exactement 100 pixels. Un tunnel rectiligne horizontal mesure 100 pixels entre les centres, même si sa grille contient 101 cellules avec les extrémités. Un trajet sinueux ou avec dénivelé est plus long. Mesurer séparément la distance projetée et la longueur parcourue.

Choisir des ouvertures plausibles sur les versants, vérifier la couverture rocheuse hors ouvertures, les intersections et les volumes d’eau. Relier les ouvertures et salles par des galeries garanties accessibles, puis élargir et décorer. Pour une entrée unique, générer un réseau en impasse. Valider chaque liaison après décoration.

### Connexions entre continents

Les [règles de MG-043](docs/adr/0023-connexions.md) sont résolues sur les identifiants du relief. Le profil v1 accepte par exemple `"connections": {"preset":"Partial","pairs":[{"first":1,"second":2,"rule":"Required"}]}` pour imposer 1–2 parmi trois continents et isoler le troisième. Les modes sont `Isolated`, `Partial` et `Connected`, les règles `Forbidden`, `Allowed` et `Required`.

Chaque continent reçoit un identifiant stable dès le placement de son noyau. Son profil peut hériter des réglages globaux ou les remplacer localement. Pour les connexions, définir les voisins autorisés, la distance maximale et le nombre maximal de liaisons. Une paire peut être interdite, facultative ou obligatoire. Signaler les règles contradictoires avant le tracé.

Les [territoires](docs/adr/0040-territoires.md) regroupent les tuiles d’un même biome reliées par un côté après lissage. Chaque territoire conserve un identifiant stable, ses voisins directs et un niveau de difficulté de 1 à 3 selon son altitude moyenne. Les voisins décrivent les contacts géographiques. La difficulté ne crée aucune condition d’accès.

Les [noms de lieux](docs/adr/0043-noms.md) sont dérivés après le placement, indépendamment des tirages géographiques. Les homonymes reçoivent un suffixe dans le monde pour les territoires et dans le territoire de leur ancre pour les localités et services. Conserver les identifiants pour les références de progression.

Le [profil de progression](docs/adr/0041-profil-progression.md) facultatif distingue un franchissement précis d’un territoire protégé à toutes ses entrées. Contrôler le départ, les territoires et les ponts avant les routes. La difficulté ne verrouille aucun passage. Le profil décrit les prérequis, leur liaison aux objectifs et la simulation restent à réaliser.

Les [franchissements](docs/adr/0042-frontieres.md) sont réservés après les ponts et avant les localités. Protéger les accès des constructions et des obstacles. Les routes respectent les coupures physiques avant toute simulation des objectifs.

Les [marais et zones inondables](docs/adr/0039-zones-humides.md) combinent cuvettes, berges basses et humidité après le calcul du climat. Vérifier le risque hydrologique sur toute la surface agricole avant placement. Conserver la surface de drainage et les directions aval.

Le [littoral](docs/adr/0038-littoral.md) distingue les falaises, les plages sans sortie et les plages ouvertes vers l’intérieur. Déterminer le débarquement naturel après incision des rivières et avant les réservations. Les autorisations entre continents et les obstacles restent à vérifier séparément.

Les [ponts du profil v1](docs/adr/0024-ponts.md) utilisent `bridges.maximumSpanTiles` et `bridges.maximumRiseMeters`. La vue Réseau superpose les ouvrages au relief.

Après stabilisation des côtes, rechercher les paires de points d’accès praticables les plus proches entre rivages. Vérifier l’accord des deux profils, la pente des accès, le couloir de traversée et le raccordement aux réseaux terrestres. Réserver les deux extrémités avant de calculer les routes. Un pont éventuel occupe une couche d’ouvrage séparée, ce qui préserve les deux masses terrestres et l’eau en dessous. Le type de liaison reste configurable. Autoriser des continents isolés.

## 5. Relier les villes — premier problème à prototyper

Séparer le choix des villes à relier du calcul des pixels empruntés.

1. **Accessibilité.** Construire une grille de déplacement par classe de voie. Interdire mer, falaise, pente excessive et réservations étrangères. Tenir compte de la largeur complète de la chaussée et empêcher les diagonales de couper les coins interdits. Représenter les franchissements possibles par des liaisons explicites entre deux rives valides avec longueur, orientation et coût.
2. **Voisins.** Pour quelques villes, examiner toutes les paires. Pour une grande carte, commencer par les voisins proches avec un index spatial. Étendre la recherche entre composantes tant que le réseau reste séparé. La proximité géométrique seule ne garantit aucune liaison.
3. **Tracé.** Pour chaque paire, lancer A* depuis les portes admissibles vers les portes de destination. Ajouter le coût de raccordement interne à chaque extrémité. Garder les portes, la polyligne, les ouvrages et le coût réel. Utiliser une distance à vol d’oiseau multipliée par le coût minimal par unité comme estimation optimiste, ou zéro si nécessaire.
4. **Sélection.** Sur le graphe des trajets réalisables, appliquer Kruskal pour obtenir un arbre couvrant par composante. Ajouter des boucles si le détour par le réseau est trop long. Raccorder les villages et les lieux secondaires au réseau existant, y compris au milieu d’une route. Favoriser les tronçons partagés et découper aux carrefours. Revalider après lissage et élargissement.
5. **Échec.** Essayer d’autres portes, élargir les voisins, puis remplacer un site inaccessible avant de regénérer le terrain. Respecter les connexions prévues par paire et signaler les liaisons obligatoires impossibles. Une traversée payante ou maritime doit être identifiable à l’export.

Exemple de coût à régler sur des cartes de test →

    coût du pas = distance × (base du sol + poids de pente × pente²
                              + pénalité de défrichage + risque de crue)
                  + coût de franchissement + pénalité de virage

Si les virages sont pénalisés, l’état de recherche inclut la direction d’arrivée. Tous les coûts restent positifs ou nuls. Une route existante réduit le coût du sol. Recalculer les liaisons secondaires après construction des grands axes.

**Aperçu du prototype.** Les vues Localités, Placement et Vue d’ensemble utilisent les mêmes emprises calculées et les mêmes identifiants. Le graphe affiché est celui de la commande network. La commande sample conserve les positions fixes de référence.

**Raccordement des voies.** Distinguer le seuil dans le mur et le point extérieur où la largeur complète est libre. Privilégier les portes orientées vers la destination si cette option est activée. Après lissage, revalider la largeur et recalculer le coût. Prolonger la chaussée à travers le seuil jusqu’aux rues. Vérifier la continuité des quatre centres par voisinage cardinal sur le prototype (MG-084).

**Cas témoin.** A et B sont proches à vol d’oiseau mais séparées par une rivière. C est plus loin sur la rive de A. Afficher les coûts A–B, A–C et B–C, les ponts possibles et le réseau retenu. Interdire les ponts doit faire apparaître un détour, un autre franchissement autorisé ou une impossibilité explicite. Cet affichage permet de distinguer un mauvais choix de voisin d’un mauvais calcul de chemin.

## 6. Remplir les zones réservées

- **Villes et villages.** Générateur indépendant appelé avec emprise, relief, portes retenues et profil. Raccorder les portes à une place, tracer les rues secondaires, découper les îlots en parcelles, placer bâtiments, entrées et mobilier. Écrire directement dans les coordonnées mondiales. Vérifier à pied chaque porte et chaque entrée obligatoire depuis le réseau. Aucun changement de scène requis pour entrer en ville.
- **Wave Function Collapse.** L’utiliser localement pour les variantes de tuiles, façades et agencements compatibles avec les accès fixés. Figer les bords et les passages, borner les retours arrière, prévoir un agencement simple de secours. Contrôler la connectivité ensuite.
- **Répartition spatiale.** [MG-057](tickets/F12.md) fournit un masque de points espacés par une distance minimale en tuiles, indépendant des blocs. La vue Potentiel forestier d’Atlas superpose en rose les ancres terrestres à huit tuiles minimum. Après les routes, [MG-058](docs/adr/0032-bosquets.md) sélectionne les pins, chênes et palmiers et les ajoute à la vue Entités. Chaque emprise de 3 × 3 reste hors de l’eau, des voies, des portes et des réservations. Voir [ADR 0031](docs/adr/0031-poisson.md).
- **Arbres contigus.** [MG-060](docs/adr/0034-collisions-arbres.md) ajoute des voisins à trois tuiles des points de départ. Le masque 2D occupe les neuf tuiles. Au sol en 3D, seul le tronc de rayon 0,5 tuile bloque le gabarit témoin de rayon 0,4 tuile.
- **Jeu témoin.** [MG-061](docs/adr/0035-arbres-temoin.md) conserve les identifiants des arbres retirés dans une sauvegarde JSON v1 distincte par configuration. La relecture reconstruit les collisions depuis les entités restantes et préserve le monde généré.
- **Rochers.** [MG-118](docs/adr/0036-rochers.md) place après les arbres les rochers isolés et les formations orientées selon le relief. Leur emprise entière bloque la marche en 2D et au sol en 3D. Les voies et les réservations restent libres.
- **Ressources.** [MG-119](docs/adr/0037-ressources.md) repère avant les localités les baies en plaine humide et les filons de fer en altitude. Après les rochers, retenir uniquement les emprises libres selon les quotas mondiaux facultatifs `berryBushes` et `ironVeins`.
- **Hautes herbes.** [MG-059](docs/adr/0033-hautes-herbes.md) couvre après les ressources une fraction des tuiles libres hors eau, toundra et désert. Le profil v1 accepte `tallGrassPercent` de 0 à 100, avec 12 par défaut. La couche binaire partage la vue Entités.
- **Végétation.** Combiner densité par biome, humidité et bruit à plusieurs échelles. Générer les bosquets par groupes, les arbres par échantillonnage à distance minimale et les hautes herbes par plages. Exclure les voies et emprises occupées. Chaque arbre possède un identifiant stable, une espèce, une position et une taille. Le jeu peut enregistrer les identifiants détruits sans modifier la graine.
- **Usure.** Garder le tracé logique intact. Sur chaque tronçon, ordonner les pixels uniques de l’axe après rasterisation. Attribuer une seule fois les carrefours. Tirer sans remise exactement arrondi(N × taux / 100) positions avec une graine dédiée, éventuellement par groupes. À 20 % sur 100 pixels, 20 deviennent du sentier ou laissent apparaître le sol. Pour une chaussée large, proposer aussi un comptage par surface. Les ouvrages protégés sont exclus du tirage. Si le quota calculé sur le total est impossible, le signaler. Préserver la praticabilité des liaisons obligatoires.

## 7. Architecture et performances

Application autonome avec interface de prévisualisation et commande de génération sans interface. Le même cœur peut ensuite être intégré comme bibliothèque ou appelé par un autre jeu. Le monde entier, sous-sol et entités compris, doit être généré, validé et sauvegardé avant le début de la partie. Les blocs servent au calcul et au stockage. Le jeu peut charger les blocs existants à la demande. Aucune génération supplémentaire ne dépend des déplacements du joueur.

### Godot et C#/.NET

La [scène principale Atlas](docs/adr/0011-editeur.md) expose le générateur courant via une interface indépendante. Le prototype routier reste une scène de régression séparée. Godot en édition .NET héberge l’application autonome et les trois prévisualisations. Le multithreading CPU fait partie du premier prototype.

| Projet | Responsabilité | Dépendances |
|---|---|---|
| MapGenerator.Core | Calcul multithread, configuration, validation, lecture et export du monde | .NET, aucune référence à Godot |
| MapGenerator.Godot | Interface en C#, inspection des couches, vues 2D et 3D | Godot .NET et Core |
| MapGenerator.Cli | Génération sans interface, reproduction d’une graine et mesures de performances | Core |

L’interface envoie une copie de la configuration au cœur. Les threads de calcul produisent des données et publient leur progression dans une file. Le thread principal de Godot lit cette file, traite les demandes d’annulation et met à jour les scènes et les ressources graphiques. Une génération annulée conserve le dernier monde validé à l’écran. Dans Atlas, [l’aperçu en direct](docs/adr/0026-apercu.md) utilise une texture provisoire. Le calcul attend entre les phases, avec une seule image en transit. La CLI et le mode batch sautent cet aperçu.

Le premier aperçu affiche une texture par couche, avec zoom, déplacement et inspection des coordonnées. Dans Monde et Ville, le pincement au trackpad et la molette gardent le point visé sous le pointeur dans les limites du cadrage ([MG-131](tickets/F14.md)). Éviter de créer un nœud par tuile. Les vues jouables 2D, 3D low poly et 3D détaillée lisent ensuite le même monde validé. Changer de vue conserve la position sur la carte et les identifiants des entités sans relancer la génération.

| Module | Classes proposées | Responsabilité |
|---|---|---|
| Bruits | PerlinNoise, VoronoiNoise, FractalNoise | Échantillonner un champ, composer plusieurs octaves d’une source injectée |
| Algorithmes communs | DistanceTransform, PriorityFlood, AStar, Kruskal, PoissonDisk, WaveFunctionCollapse | Une classe par algorithme, testable isolément |
| Génération | ContinentGenerator, HeightmapGenerator, RiverGenerator, BiomeGenerator, SettlementPlanner, RoadPlanner, CityGenerator, CaveGenerator, DungeonGenerator, CampGenerator, VegetationGenerator, RoadWear | Une responsabilité par classe, entrées et sorties déclarées |
| Données | WorldConfig, WorldLayers, EntityStore, RoadGraph, GenerationReport | Paramètres, tableaux, entités, liaisons et diagnostics |
| Coordination | WorldGenerator, WorldValidator | Ordre, dépendances, reprise, contrôles et statistiques |
| Sorties | WorldExporter, PreviewRenderer, adaptateurs de moteur | Sérialisation et affichage indépendants de la génération |

Le relief et les forêts reçoivent chacun une instance de PerlinNoise avec leur fréquence et leur graine. Ils partagent l’implémentation. Une graine dérivée de la graine du monde, du nom stable de l’étape et de l’identifiant local évite qu’un arbre supplémentaire décale les tirages des villes. Fixer l’ordre des égalités et tester la reproductibilité sur les plateformes visées.

- Tableaux numériques contigus par couche, objets réservés aux entités et graphes. À 4096 × 4096, une couche de 8 bits occupe 16 Mio et une de 32 bits 64 Mio. Estimer aussi les tampons temporaires avant lancement.
- Calculer globalement les bassins et la connectivité. Pour les grandes cartes, rechercher les grands couloirs à résolution réduite puis affiner à pleine résolution avec possibilité d’élargir le couloir. Traiter les détails par blocs avec marge et règle unique de propriété aux frontières.
- Mesurer temps et pic mémoire par étape. Mettre en cache par paramètres et entrées. Modifier l’usure ne relance que l’usure, l’affichage et les exports concernés. Modifier le relief invalide le drainage et ses dépendances.
- Conserver les motifs de rejet des sites, les cartes de coût, les portes candidates et les tronçons écartés dans un mode diagnostic.

### Exécution multithread

Un ordonnanceur suit les dépendances entre étapes et limite le nombre de tâches simultanées selon les cœurs disponibles, le réglage utilisateur et la mémoire temporaire par tâche. Garder l’interface disponible pour la progression et l’annulation.

| Étape | Travail parallèle | Point de synchronisation |
|---|---|---|
| Relief, climat, biomes | Blocs indépendants en coordonnées globales avec bordure de lecture | Terminer les écritures avant une lecture des voisins |
| Hydrologie | Calcul local des pentes puis traitement des bassins indépendants une fois identifiés | Résoudre les exutoires et respecter l’ordre amont-aval |
| Routes | Recherches A* par paire sur une même grille en lecture seule, tampons privés réutilisables | Trier par coût puis identifiants, choisir le réseau, publier les routes avant le lot suivant |
| Villes et grottes | Une tâche par zone indépendante, accès déjà fixés | Vérifier les limites et fusionner les résultats dans un ordre stable |
| Végétation | Produire les candidats par bloc avec marge | Départager les voisins par priorité stable, seul le bloc de l’ancre écrit l’entité |

Éviter un générateur aléatoire commun aux threads et les écritures concurrentes sur une même cellule. Les identifiants et les choix aléatoires dépendent des coordonnées mondiales ou des identifiants logiques. La taille des blocs et l’ordre de fin des tâches ne doivent pas changer le monde.

**Protocole de mesure dès le premier prototype.** Comparer 1, 2, 4 threads et le mode automatique sur la même machine avec les mêmes graines. Inclure un cas dense avec suffisamment de paires de villes. Après échauffement, relever la médiane de cinq exécutions, le pic mémoire, le temps par étape et le temps total avec export. Comparer les empreintes des couches et entités ordonnées, hors chronométrage et métadonnées d’exécution. Mesurer séparément une génération complète et une variation utilisant le cache. Tester aussi un arbre et une maison à cheval sur deux blocs.

## 8. Livrables par monde

| Fichier ou groupe | Contenu |
|---|---|
| manifest.json | Version, configuration, graine, dimensions, axes, unités, origine, dictionnaires d’identifiants, fichiers et encodages |
| preview.png | Carte 2D composite lisible avec palette et légende séparée |
| Couches numériques | Altitude 16 bits avec échelle et décalage ou flottants 32 bits, pente, continent, biome, eau, direction, débit, rapides, occupation, voies, usure, végétation, collisions 2D par profil |
| entities.json et network.json | Modèles avec emprises, masques et volumes 3D, arbres individuels, bâtiments, portes, camps, ponts, ouvertures, identifiants, emprises, graphe et géométrie des voies |
| underground/ | Plans par profondeur avec origine mondiale, sols, parois, connexions et références des donjons |
| report.json | Mesures, décomptes, contrôles, avertissements, durée et mémoire |

Utiliser des PNG sans perte pour les indices compatibles, des tableaux binaires typés pour les autres valeurs avec ordre des octets documenté. Lire les données sans correction colorimétrique ni interpolation. Conserver séparément l’eau et le pont sur une même case. Fournir un petit monde de référence et un test de relecture pour chaque adaptateur Godot, Unity et Unreal.

Trois interprétations du même monde sont prévues. La vue 2D associe voisinage et catégories à un jeu de tuiles original en vue de dessus. La vue 3D low poly simplifie le maillage en conservant berges et routes. La vue 3D détaillée exploite le relief, les matériaux, les volumes souterrains et les modèles instanciés. Prévoir des maillages ou volumes distincts pour les grottes et surplombs. Les ressources graphiques et la destruction en jeu relèvent des adaptateurs. Le générateur fournit les données et l’aperçu.

## 9. Jalons vérifiables

| Étape | Démonstration attendue |
|---|---|
| 1. Routes sur terrains contrôlés | Grille 512 × 512, trois villes, un village, une baie, une crête et une rivière. Visualiser emprises, accès, coûts, ponts et tracés. Comparer les tracés en mode séquentiel et multithread. Tester obstacle infranchissable, détour, carrefour et usure exacte à 0, 20 et 100 %. |
| 2. Monde naturel | Remplacer la grille de test par relief, eau et biomes générés. Vérifier comptes, absence de cycles, exutoires, rapides, sites terrestres et routes sur une série de graines fixes. Tester trois continents dont deux voisins reliés et un isolé. |
| 3. Monde habitable | Parcourir une route jusque dans les rues et aux bâtiments. Vérifier l’absence de chevauchements, les sentiers, camps, bosquets et identifiants d’arbres. Tester deux arbres contigus, le passage 3D et la destruction d’un seul arbre. |
| 4. Sous-sol et donjons | Tester zéro grotte avec donjon extérieur, grotte à une entrée et traversée de 100 pixels. Contrôler la superposition avec la surface. |
| 5. Application et export | Éditer un profil, inspecter les couches, reproduire par ligne de commande, exporter et relire le monde sans perte. Comparer les résultats avec et sans découpage. |
| 6. Intégration et échelle | Importer le monde témoin dans les trois moteurs, vérifier les coordonnées et les trois rendus, mesurer temps et mémoire sur les tailles cibles. |

Dès le premier jalon, prévoir une commande reproductible, un aperçu des couches dans Godot et des tests automatiques. Vérifier que Godot et la commande produisent les mêmes tracés à configuration identique et que l’interface reste utilisable pendant le calcul.

## 10. Choix encore ouverts

- Préciser le type du lien entre continents proches. Le modèle prévoit deux points d’accès et permet un pont physique si souhaité.
- Pour une route large, compter les sections le long de l’axe ou tous les pixels de surface ? La proposition initiale privilégie l’axe.
- Définir les tailles de référence et le budget de calcul sur la machine cible.
