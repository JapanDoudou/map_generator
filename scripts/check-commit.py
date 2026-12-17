"""Contrôle du message Git et de l'entrée du ticket dans le changelog indexé."""
import re
import subprocess
import sys
from pathlib import Path


def check(message):
    lines = message.splitlines()
    title = lines[0] if lines else ""
    pattern = r"(feat|fix|docs|style|refactor|perf|test|build|ci|chore|revert)(\([^()\s]+\))?!?: \S.*"
    if not re.fullmatch(pattern, title, re.IGNORECASE):
        return "Titre attendu : feat(core): initialiser la grille (MG-005)"
    if len(lines) > 1 and lines[1].strip() and not lines[1].startswith("#"):
        return "Laisser une ligne vide entre le titre et le corps du message."
    for ticket in sorted(set(re.findall(r"\bMG-\d{3,}\b", title))):
        diff = subprocess.check_output(
            ["git", "diff", "--cached", "--no-color", "--unified=0", "--", "CHANGELOG.md"],
            text=True,
        )
        if not re.search(r"^\+- " + ticket + r" — \S", diff, re.MULTILINE):
            return f"Ajouter et indexer une ligne « - {ticket} — description » dans CHANGELOG.md."
    return None


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("Usage : python3 scripts/check-commit.py FICHIER_MESSAGE")
    sys.exit(check(Path(sys.argv[1]).read_text(encoding="utf-8")))
