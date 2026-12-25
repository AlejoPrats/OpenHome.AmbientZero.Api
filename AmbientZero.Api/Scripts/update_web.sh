#!/bin/bash
set -e

ZIP_URL="$1"
SKIP_DOWNLOAD="${2:-false}"
MODULE_ID="$3"
TMP_ZIP="/tmp/web.zip"

if [ -z "$ZIP_URL" ] || [ -z "$MODULE_ID" ]; then
    echo "Usage: update_web.sh <zip_url> <module_id> [skip_download]"
    exit 1
fi

if [ "$SKIP_DOWNLOAD" != "True" ]; then
    wget -O "$TMP_ZIP" "$ZIP_URL"
fi

unzip -o "$TMP_ZIP" -d /opt/web
rm "$TMP_ZIP"

VERSION=$(jq -r '.version' /opt/web/version.json)

sqlite3 /opt/api/ambientZero.db "UPDATE version SET LocalVersion = '$VERSION' WHERE ModuleId = '$MODULE_ID'"