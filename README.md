# Map Generator

[Conception](PLAN.md) · [Backlog](BACKLOG.md) · [Suivi du socle](tickets/F01.md)

## Exécuter les tests

Depuis la racine, lancer `sh tests/run.sh` avec Python 3, Git, le SDK .NET 10 et Godot 4.8.0 édition .NET. Les prérequis NuGet sont détaillés ci-dessous. Le lanceur découvre les fichiers `tests/test_*.py` avec `unittest`. Il compile les trois projets, vérifie la CLI, les dépendances et le hook Git, puis contrôle son propre comportement face à un échec dans une suite temporaire.

La commande affiche le rapport et le conserve dans `TestResults/tests.log`. Un échec produit un code de sortie non nul. Les messages de rejet de commits dans le test du hook sont attendus. Le [workflow GitHub Actions](.github/workflows/tests.yml) exécute la même commande sur les push et les pull requests, puis conserve le rapport dans l’artefact `regression-report`, y compris en cas d’échec.

## Vérifier MG-001

Depuis la racine, avec le SDK .NET 10 (version minimale dans `global.json`) et les paquets NuGet de Godot 4.8.0 disponibles en cache ou en ligne, lancer la commande suivante.

```sh
sh tests/MG-001.sh
```

Le script compile la CLI et Core, contrôle leurs références résolues, vérifie la sortie de la CLI puis compile le projet Godot. Le contrôle MSBuild refuse les assemblages dont le nom contient « Godot » dans Core et la CLI. Un échec entraîne un code de sortie non nul.

Sur macOS, pour une restauration hors ligne avec Godot installé dans Applications, utiliser le dossier `/Applications/Godot_mono.app/Contents/Resources/GodotSharp/Tools/nupkgs` comme source NuGet locale.

Pour tester uniquement la partie indépendante du moteur, exécuter `dotnet build src/MapGenerator.Cli` puis `dotnet run --no-build --project src/MapGenerator.Cli`. La CLI affiche actuellement le nom de l’application.

Pour ouvrir la scène, importer `src/MapGenerator.Godot/project.godot` dans Godot 4.8.0 édition .NET. La solution de l’éditeur référence le projet Godot, qui compile Core comme dépendance.

## Vérifier MG-004

Le test utilise `GODOT_BIN`, puis la commande `godot` du PATH, puis l’installation macOS dans `/Applications/Godot_mono.app`. Si nécessaire, définir `GODOT_BIN` avec le chemin de l’exécutable de l’édition .NET.

```sh
python3 -m unittest discover -s tests -p test_godot.py -v
```

Le test compile le projet puis lance Godot sans fenêtre. Le [script de test](tests/main_scene.gd) charge la scène configurée dans `project.godot`, vérifie la racine `Main` de type `Label` et le texte « Map Generator » après `_Ready()`. Une erreur Godot, une sortie anormale, une confirmation absente ou un délai dépassant 30 secondes font échouer le test. Le rendu graphique reste à vérifier séparément.

## Commits et versions

Activer le contrôle local avec `git config --local core.hooksPath .githooks` après clonage si aucun autre gestionnaire de hooks n’est installé. Python 3 est requis. Lancer `sh tests/commit-msg.sh` pour tester le hook dans un dépôt temporaire.

Suivre la [procédure de clôture](skills/finish-ticket/SKILL.md). Exemple de titre valide : `feat(core): initialiser la grille (MG-005)`. Pour les tickets, le hook vérifie aussi la nouvelle entrée indexée dans [CHANGELOG.md](CHANGELOG.md). Les changements restent sous « À publier » jusqu’à une livraison versionnée.
