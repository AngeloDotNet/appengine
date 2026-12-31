#!/usr/bin/env bash
# Confronta l'API pubblica dei pacchetti con quella del branch di destinazione (Package Validation dell'SDK).
# Una rottura è ammessa solo se la major in version.json è superiore a quella rilasciata,
# oppure se il pacchetto non è ancora nella versione rilasciata: nessuno può usarlo.
# Uso: check-public-api.sh <ref-base> <ref-rilasciato>, dalla radice del repository e dopo la build Release.
set -euo pipefail

base_ref="${1:?ref del branch di destinazione mancante}"
released_ref="${2:?ref della versione rilasciata mancante}"

work="$(mktemp -d)"
# Su Windows un file può restare bloccato: la pulizia non deve decidere l'esito
trap 'rm -rf "$work" 2> /dev/null || true' EXIT

# MSBuild su Windows non capisce i percorsi di Git Bash
if command -v cygpath > /dev/null; then
  work="$(cygpath -m "$work")"
fi

major_of() {
  sed -nE 's/.*"version"[[:space:]]*:[[:space:]]*"([0-9]+)\..*/\1/p' | head -n 1
}

git clone --quiet --shared --no-checkout . "$work/base"
git -C "$work/base" checkout --quiet --detach "$(git rev-parse "$base_ref")"

# L'audit è un passo a parte: qui una vulnerabilità del branch base bloccherebbe anche la PR che la corregge
(cd "$work/base" && dotnet pack AppEngine.slnx --configuration Release --output "$work/baseline" -p:NuGetAudit=false)

failed=()

for project in src/*/*.csproj; do
  dir="$(dirname "$project")"
  id="$(sed -nE 's:.*<PackageId>(.*)</PackageId>.*:\1:p' "$project")"
  if [[ -z "$id" ]]; then
    echo "::error::$project has no PackageId."
    exit 1
  fi

  baseline="$(find "$work/baseline" -name "$id.[0-9]*.nupkg")"
  if [[ -z "$baseline" ]]; then
    echo "$id: new package, nothing to compare."
    continue
  fi

  current_major="$(major_of < "$dir/version.json")"
  released_major="$({ git show "$released_ref:$dir/version.json" 2> /dev/null || true; } | major_of)"
  if [[ -z "$released_major" ]]; then
    echo "$id: not released yet, nothing to compare."
    continue
  fi

  if [[ "$current_major" -gt "$released_major" ]]; then
    echo "$id: major raised from $released_major to $current_major, breaking changes allowed."
    continue
  fi

  echo "$id: comparing with $(basename "$baseline")."
  if ! dotnet pack "$project" --configuration Release --no-build --output "$work/current" \
    -p:EnablePackageValidation=true -p:PackageValidationBaselinePath="$baseline"; then
    failed+=("$id")
  fi
done

if ((${#failed[@]} > 0)); then
  echo "::error::Breaking changes without a new major version: ${failed[*]}"
  exit 1
fi
