# Map Generator

[Conception](PLAN.md) · [Backlog](BACKLOG.md) · [Suivi du socle](tickets/F01.md)

## Vérifier MG-001

Depuis la racine, avec le SDK .NET 10 (version minimale dans `global.json`) et les paquets NuGet de Godot 4.8.0 disponibles en cache ou en ligne, lancer la commande suivante.

```sh
sh tests/MG-001.sh
```

Le script compile la CLI et Core, contrôle leurs références résolues, vérifie la sortie de la CLI puis compile le projet Godot. Le contrôle MSBuild refuse les assemblages dont le nom contient « Godot » dans Core et la CLI. Un échec entraîne un code de sortie non nul.

Sur macOS, pour une restauration hors ligne avec Godot installé dans Applications, utiliser le dossier `/Applications/Godot_mono.app/Contents/Resources/GodotSharp/Tools/nupkgs` comme source NuGet locale.

Pour tester uniquement la partie indépendante du moteur, exécuter `dotnet build src/MapGenerator.Cli` puis `dotnet run --no-build --project src/MapGenerator.Cli`. La CLI affiche actuellement le nom de l’application.

Pour ouvrir la scène, importer `src/MapGenerator.Godot/project.godot` dans Godot 4.8.0 édition .NET. La solution de l’éditeur référence le projet Godot, qui compile Core comme dépendance. Le test de démarrage de scène relève de MG-004.

## Commits et versions

Activer le contrôle local avec `git config --local core.hooksPath .githooks` après clonage si aucun autre gestionnaire de hooks n’est installé. Python 3 est requis. Lancer `sh tests/commit-msg.sh` pour tester le hook dans un dépôt temporaire.

Suivre la [procédure de clôture](skills/finish-ticket/SKILL.md). Exemple de titre valide : `feat(core): initialiser la grille (MG-005)`. Pour les tickets, le hook vérifie aussi la nouvelle entrée indexée dans [CHANGELOG.md](CHANGELOG.md). Les changements restent sous « À publier » jusqu’à une livraison versionnée.
