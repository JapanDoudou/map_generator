#!/bin/sh
set -eu
workspace=$(mktemp -d)
trap 'rm -rf "$workspace"' EXIT
mkdir "$workspace/scripts" "$workspace/.githooks"
cp scripts/check-commit.py "$workspace/scripts/"
cp .githooks/commit-msg "$workspace/.githooks/"
cd "$workspace"
git init -q -b main
git config user.name Test
git config user.email test@example.invalid
git config commit.gpgsign false
git config core.hooksPath .githooks
reject() {
    if git commit --allow-empty -qm "$1"; then
        echo "Message accepté à tort : $1" >&2
        exit 1
    fi
}
reject "ajout de la grille"
reject "feat(): grille"
reject "fix:   "
git commit --allow-empty -qm "docs: décrire la grille"
echo '- MG-005 — Grille typée.' > CHANGELOG.md
reject "feat(core): créer la grille (MG-005)"
git add -- CHANGELOG.md
reject "feat(core): créer la grille (MG-006)"
git commit -qm "feat(core)!: créer la grille (MG-005)" -m "BREAKING CHANGE: nouveau contrat."
reject "fix: réutiliser une entrée existante (MG-005)"
test "$(git rev-list --count HEAD)" = 2
echo 'Contrôles commit-msg réussis.'
