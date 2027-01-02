# Naviguer dans le générateur

État après [MG-046](tickets/F10.md). Le [plan](PLAN.md) décrit le monde cible. Les [ADR](docs/adr/) expliquent les décisions et les [tickets](BACKLOG.md) indiquent les livrables vérifiés.

## Points d’entrée actuels

- [CLI](src/MapGenerator.Cli/Program.cs) — `profile` valide et réécrit un profil. `sample` produit le PPM de la carte fixe. `network` construit le réseau des localités calculées et écrit son diagnostic JSON. La commande `terrain` utilise le [profil naturel](profiles/terrain-1024.json) et écrit les aperçus PPM et PGM depuis le relief validé. Les vues de température, d’humidité et de potentiel forestier utilisent la même palette que dans Atlas.
- [Godot](godot/MapGenerator.Editor/Main.tscn) — [Bootstrap](godot/MapGenerator.Editor/Bootstrap.cs) injecte [TerrainGenerator](godot/MapGenerator.Editor/Adapters/Core/TerrainGenerator.cs) dans la [scène réutilisable](godot/MapGenerator.Editor/Generation/Generation.tscn). Pour changer de générateur, implémenter [IMapGenerator](godot/MapGenerator.Editor/Generation/MapGenerator.cs) et remplacer ce branchement. Le contrat transporte les pixels RVB, les mètres signés, les régions et les couches facultatives par ligne (indices aval, débits, sources, largeurs des lits, pentes et catégories de courant). [NaturalTerrain](src/MapGenerator.Core/Terrain/NaturalTerrain.cs) assemble le relief et l’hydrologie pour Atlas et la CLI. Le travail de fond reste en .NET. Le thread principal actualise les ressources déclarées dans la scène.
- [MapControls](godot/MapGenerator.Editor/Generation/MapControls.cs) traduit le pincement, la molette, le glissement, le survol et le clic droit en actions. [MapView](godot/MapGenerator.Editor/Generation/MapView.cs) applique le cadrage et convertit les coordonnées en tuiles. Monde et Ville partagent ces contrôles et conservent chacun leur cadrage. Voir le [test des gestes](tests/zoom.gd).
- [Réglages](godot/MapGenerator.Editor/Generation/Settings.tscn) et [thème](godot/MapGenerator.Editor/Theme/Atlas.tres) sont éditables dans Godot. Le [témoin routier](godot/MapGenerator.Editor/Regression/Main.tscn) est isolé des vues naturelles. Voir [ADR 0011](docs/adr/0011-editeur.md).
- [Core](src/MapGenerator.Core/) — la CLI et Godot utilisent les mêmes algorithmes .NET. Le groupe facultatif [HydrologySettings](src/MapGenerator.Core/Configuration/HydrologySettings.cs) est partagé par la CLI et l’adaptateur Atlas. Le groupe [ClimateSettings](src/MapGenerator.Core/Configuration/ClimateSettings.cs) sélectionne un des trois modèles de [climat](docs/adr/0020-climat.md). Les dossiers regroupent les responsabilités dans le même espace de noms. Les [contrôles MSBuild](src/Directory.Build.targets) protègent l’indépendance vis-à-vis du moteur.

## Brancher le suivi de génération

[GenerationPipeline.Run](src/MapGenerator.Core/Execution/GenerationPipeline.cs) orchestre les phases de NaturalTerrain, NaturalNetwork puis [SettlementEntities](src/MapGenerator.Core/Placement/SettlementEntities.cs), [ForestGenerator](src/MapGenerator.Core/Vegetation/ForestGenerator.cs), RockGenerator et GrassGenerator. Le résultat GenerationResult expose Terrain, Network et Entities. La déconstruction en deux variables reste possible. Recompiler les clients et remplacer les déclarations explicites de tuple par GenerationResult. Sans observateur, la CLI et Atlas exécutent le même mode batch. En direct, [StagePreview](src/MapGenerator.Core/Execution/StagePreview.cs) compose une image RVB cumulative. Les durées excluent dessin, attente et préparation des couches finales. Un observateur .NET reçoit les métadonnées et un ReadOnlySpan valable pendant le rappel. Utiliser ToArray uniquement pour archiver une image.

Dans Main.tscn, Bootstrap fournit déjà un ILiveMapGenerator. Pour réutiliser Generation.tscn, renseigner Generator avant _Ready. Un générateur limité à IMapGenerator fonctionne en batch avec le panneau masqué. [LiveSession](godot/MapGenerator.Editor/Generation/LiveSession.cs) copie les pixels dans un tampon réutilisé et attend sur un sémaphore annulable. GenerationPanel lit une seule image dans _Process. MapView actualise la texture Preview sur le thread principal. L’image complète est transférée à chaque phase, même si seuls les ponts ou les routes sont ajoutés au tampon. Les deux tampons .NET occupent ensemble au plus 6 Mio, hors ressources Godot, copies de transfert et couches du monde. Voir [ADR 0026](docs/adr/0026-apercu.md).

## Où intervenir dans Core

| Domaine | Sources | Vérification |
|---|---|---|
| Paramètres et JSON | [Configuration](src/MapGenerator.Core/Configuration/) | [Profils](tests/CoreChecks/Configuration/), [CLI](tests/test_cli.py) |
| Grille, couches, terrain et mémoire | [World](src/MapGenerator.Core/World/) | [Grille](tests/CoreChecks/World/) |
| Graines et bruit | [Randomness](src/MapGenerator.Core/Randomness/), [Noise](src/MapGenerator.Core/Noise/) | [Flux](tests/CoreChecks/Randomness/), [bruits](tests/CoreChecks/Noise/), [carte témoin](tests/CoreChecks/Samples/) |
| Noyaux, distance aux côtes, relief et composantes | [Terrain](src/MapGenerator.Core/Terrain/) | [Terrain](tests/CoreChecks/Terrain/), [CLI](tests/test_cli.py) |
| Océan, lacs, cuvettes, directions, débits, sources, lits et courants | [Hydrologie](src/MapGenerator.Core/Hydrology/) | [Drainage](tests/CoreChecks/Hydrology/) |
| Climat, humidité, potentiel forestier et [biomes](docs/adr/0021-biomes.md) | [Climat](src/MapGenerator.Core/Climate/) | [Climat](tests/CoreChecks/Climate/) |
| Blocs, dépendances et progression | [Execution](src/MapGenerator.Core/Execution/) | [Exécution](tests/CoreChecks/Execution/) |
| Profil de progression | [Règles et validation](src/MapGenerator.Core/Configuration/ProgressionSettings.cs), [ADR 0041](docs/adr/0041-profil-progression.md) | [Core](tests/CoreChecks/Configuration/ProgressionChecks.cs), [CLI](tests/test_cli.py), [Atlas](tests/progression.gd) |
| Franchissements conditionnels | [Réservations](src/MapGenerator.Core/Terrain/FrontierMap.cs), [ADR 0042](docs/adr/0042-frontieres.md) | [Core](tests/CoreChecks/Terrain/FrontierChecks.cs), [Atlas](tests/frontiers.gd) |
| Noms des territoires et lieux | [Attribution et homonymes](src/MapGenerator.Core/World/WorldNames.cs), [ADR 0043](docs/adr/0043-noms.md) | [Core](tests/CoreChecks/World/NameChecks.cs), [Atlas](tests/names.gd) |
| Territoires et difficulté | [Composantes et voisinage](src/MapGenerator.Core/Terrain/TerritoryMap.cs), [ADR 0040](docs/adr/0040-territoires.md) | [Core](tests/CoreChecks/Terrain/TerritoryChecks.cs), [Atlas](tests/territories.gd) |
| Marais et zones inondables | [Classement et emprise agricole](src/MapGenerator.Core/Hydrology/WetlandMap.cs), [ADR 0039](docs/adr/0039-zones-humides.md) | [Core](tests/CoreChecks/Hydrology/WetlandChecks.cs), [Atlas](tests/wetlands.gd) |
| Littoral et débarquement naturel | [Classification](src/MapGenerator.Core/Terrain/CoastMap.cs), [ADR 0038](docs/adr/0038-littoral.md) | [Core](tests/CoreChecks/Terrain/CoastChecks.cs), [Atlas](tests/coast.gd) |
| Accès côtiers, ponts et vue Réseau | [Ponts](src/MapGenerator.Core/Roads/BridgePlanner.cs), [Palette](src/MapGenerator.Core/Terrain/NetworkPalette.cs) | [Traversées](tests/CoreChecks/Roads/BridgeChecks.cs), [Atlas](tests/bridges.gd) |
| Camps et sentiers | [Placement](src/MapGenerator.Core/Placement/CampPlanner.cs), [Réseau](src/MapGenerator.Core/Roads/Network/NaturalNetwork.cs), [ADR 0045](docs/adr/0045-camps.md) | [Core](tests/CoreChecks/Placement/CampChecks.cs), [CLI](tests/test_cli.py), [Atlas](tests/camps.gd) |
| Ruines et monuments | [Profil](src/MapGenerator.Core/Configuration/ExplorationSettings.cs), [Placement](src/MapGenerator.Core/Placement/LandmarkPlanner.cs), [ADR 0046](docs/adr/0046-exploration.md) | [Core](tests/CoreChecks/Placement/LandmarkChecks.cs), [CLI](tests/test_cli.py), [Atlas](tests/landmarks.gd) |
| Réservations de donjons | [Quotas](src/MapGenerator.Core/Placement/DungeonPlanner.cs), [Sites](src/MapGenerator.Core/Placement/ExplorationSites.cs), [ADR 0044](docs/adr/0044-reservations-donjons.md) | [Core](tests/CoreChecks/Placement/DungeonChecks.cs), [CLI](tests/test_cli.py), [Atlas](tests/dungeons.gd) |
| Localités et réseau du terrain naturel | [Placement](src/MapGenerator.Core/Placement/NaturalSites.cs), [Réseau](src/MapGenerator.Core/Roads/Network/NaturalNetwork.cs) | [Rejeu et accès](tests/CoreChecks/Placement/NaturalNetworkChecks.cs), [Atlas](tests/settlements.gd) |
| Rochers et formations | [Placement](src/MapGenerator.Core/Vegetation/RockGenerator.cs), [ADR 0036](docs/adr/0036-rochers.md) | [Core](tests/CoreChecks/Vegetation/RockChecks.cs), [Atlas](tests/rocks.gd) |
| Baies et filons de fer | [Repérage et quotas](src/MapGenerator.Core/Vegetation/ResourceSites.cs), [ADR 0037](docs/adr/0037-ressources.md) | [Core](tests/CoreChecks/Vegetation/ResourceChecks.cs), [CLI](tests/test_cli.py), [Atlas](tests/resources.gd) |
| Hautes herbes | [Couche de végétation](src/MapGenerator.Core/Vegetation/GrassGenerator.cs), [ADR 0033](docs/adr/0033-hautes-herbes.md) | [Core](tests/CoreChecks/Vegetation/GrassChecks.cs), [Atlas](tests/grass.gd) |
| Arbres et bosquets | [Filtre spatial](src/MapGenerator.Core/Vegetation/VegetationMask.cs), [ADR 0032](docs/adr/0032-bosquets.md) | [Core](tests/CoreChecks/Vegetation/ForestChecks.cs), [Atlas](tests/forest.gd) |
| Arbres du jeu témoin | [Sauvegarde](src/MapGenerator.Core/World/TreeSave.cs), [session Atlas](godot/MapGenerator.Editor/Adapters/Core/TreeSession.cs), [ADR 0035](docs/adr/0035-arbres-temoin.md) | [Core](tests/CoreChecks/World/TreeSaveChecks.cs), [Atlas](tests/tree_save.gd) |
| Échantillonnage de Poisson | [Végétation](src/MapGenerator.Core/Vegetation/PoissonDisk.cs), [ADR 0031](docs/adr/0031-poisson.md) | [Core](tests/CoreChecks/Vegetation/PoissonChecks.cs), [Atlas](tests/poisson.gd) |
| Entités, ancres et emprises mondiales | [Index](src/MapGenerator.Core/World/EntityStore.cs), [Palette](src/MapGenerator.Core/Terrain/EntityPalette.cs), [ADR 0027](docs/adr/0027-entites.md) | [Core](tests/CoreChecks/World/EntityChecks.cs), [Godot](tests/entities.gd) |
| Villes et profils | [Urbanism](src/MapGenerator.Core/Urbanism/), [scène Ville](godot/MapGenerator.Editor/Generation/City.tscn), [ADR 0028](docs/adr/0028-villes.md) | [Core](tests/CoreChecks/Urbanism/), [Godot](tests/city.gd) |
| Emprises, sites et portes | [Placement](src/MapGenerator.Core/Placement/) | [Placement](tests/CoreChecks/Placement/) |
| Coûts, accès, franchissements et largeur | [Routing](src/MapGenerator.Core/Roads/Routing/), [Geometry](src/MapGenerator.Core/Roads/Geometry/) | [Tracés](tests/CoreChecks/Roads/RouteChecks.cs) |
| Paires, sélection, repli et usure | [Network](src/MapGenerator.Core/Roads/Network/), [RoadWear](src/MapGenerator.Core/Roads/RoadWear.cs) | [Réseau](tests/CoreChecks/Roads/NetworkChecks.cs) |
| Assemblage du prototype | [Samples](src/MapGenerator.Core/Samples/) | [Carte](tests/CoreChecks/Samples/), [Godot](tests/test_godot.py) |

Pour un nouveau contrôle Core, ajouter sa classe au domaine et appeler son point d’entrée depuis [Program.cs](tests/CoreChecks/Program.cs).

## Écarts du prototype par rapport au monde cible

Le [réseau naturel](docs/adr/0025-reseau-naturel.md) réserve par défaut des villes de 8 × 8 et des villages de 4 × 4 tuiles. Il réutilise les portes, la recherche de chemins et la sélection du réseau. Les routes ont une tuile de large et ne traversent pas les cours d’eau. Les appels à la recherche de paires utilisent un seul thread pour borner les recherches simultanées. La commande `terrain` et Atlas calculent les mêmes données, avec une couche graphique distincte de l’occupation réelle.

Avec un profil de ville, NaturalSites réserve la taille demandée. NaturalNetwork arrête les voies aux portes et appelle CityGenerator sur le relief réel. CityPreview appelle le même calcul sur du bruit de Perlin ou un sol plat. Les rues cardinales relient les portes et une place centrale. Les îlots sont les composantes restantes. Le premier modèle de parcelle épouse un bâtiment de 5 × 4 avec seuil sur rue. La réservation reste carrée et sèche. [CityFootprint](docs/adr/0029-contour-urbain.md) étend les rues de six pas cardinaux pour délimiter le quartier. EntityStore indexe cette surface irrégulière. CityLayout.Houses regroupe les maisons et les lieux de service identifiés par modèle et par ville. Les villages conservent leur réservation historique.

MG-046 indexe les réservations et une maison témoin par ville dans le profil historique. Les modèles partagés utilisent des rectangles. [MG-060](docs/adr/0034-collisions-arbres.md) interroge les collisions des arbres au sol dans EntityStore via TreeBlocks2D et TreeBlocks3D. Les autres modèles restent à définir. Le worker transfère à Atlas une couche RVB8 supplémentaire de 3 Mio en 1024² ou 12 Mio en 2048² lorsque des localités existent. Le rappel de survol consulte l’index en lecture seule après publication.

La carte fixe sert à reproduire les régressions routières. Ces choix restent locaux à [Samples](src/MapGenerator.Core/Samples/).

| Choix du témoin | Règle pour la suite |
|---|---|
| 512 × 512, relief et rivière construits à la main | Utiliser la grille du profil et les couches générées en F07 et F08. |
| Trois villes et un village par défaut, portes de référence, seuils propres au relief témoin | Déduire les contraintes du profil, du terrain et des réservations par continent. |
| Réseau de démonstration avec un seul village, usure de surface de 20 % et graine 42 | Transmettre les paramètres effectifs et dériver les flux par domaine. |
| PPM et JSON de diagnostic | Réserver le contrat d’export versionné au lot F13. |

Conserver le scénario fixe de [l’ADR 0003](docs/adr/0003-carte-temoin.md) et le placement calculé de [l’ADR 0009](docs/adr/0009-reseau-placement.md). Les algorithmes réutilisables reçoivent leurs données à l’appel. Garder les références aux classes du témoin dans son assemblage et ses consommateurs.
