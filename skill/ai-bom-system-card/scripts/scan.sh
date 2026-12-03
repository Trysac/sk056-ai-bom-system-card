#!/bin/sh
# Lite scan: unversioned models (R01), datasets (R03) and empty card fields (R04, R05, R07).
# Reads files only. Usage: scan.sh <dir>. Exit 0 no findings, 1 findings, 2 usage error.
if [ "$#" -ne 1 ] || [ ! -d "$1" ]; then
  echo "usage: scan.sh <dir>" >&2
  exit 2
fi
dir=$1
found=0
models=$(grep -rnoiE --exclude-dir=.git --exclude-dir=node_modules --exclude='.env*' --exclude=aibom.yaml \
  --include='*.py' --include='*.js' --include='*.ts' --include='*.json' --include='*.md' --include='*.yaml' --include='*.yml' --include='*.txt' \
  'gpt-[0-9][a-z0-9.-]*|claude-[a-z0-9.-]+|gemini-[a-z0-9.-]+|mistral-[a-z0-9.-]+' "$dir" |
  awk -F: '{ m = tolower($3); if (m !~ /[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]/ && m !~ /[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]/ && m !~ /v[0-9]+$/) print $1 ":" $2 ": SK056-R01 model " m " has no version" }' | sort -u)
if [ -n "$models" ]; then
  printf '%s\n' "$models"
  found=1
fi
datasets=$(grep -rnE --exclude-dir=.git --exclude-dir=node_modules --include='*.py' 'load_dataset\(' "$dir" |
  awk -F: '{ print $1 ":" $2 ": SK056-R03 dataset has no recorded license" }' | sort -u)
if [ -n "$datasets" ]; then
  printf '%s\n' "$datasets"
  found=1
fi
card="$dir/aibom.yaml"
if [ -f "$card" ]; then
  for pair in intended_use:SK056-R04 limits:SK056-R04 bias_evaluation:SK056-R05 review_date:SK056-R07; do
    key=${pair%%:*}
    rule=${pair##*:}
    if ! grep -qE "^$key:[[:space:]]*[^[:space:]#]" "$card"; then
      echo "$card:1: $rule missing $key"
      found=1
    fi
  done
fi
exit "$found"
