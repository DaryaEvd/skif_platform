#!/bin/bash
echo "🔍Looking for C++ files..."

CHANGED_FILES=0

shopt -s globstar nullglob

for file in src/**/*.cpp src/**/*.h src/**/*.hpp tests/**/*.cpp tests/**/*.h tests/**/*.hpp; do
  if [ -f "$file" ]; then
    OLD_CONTENT=$(cat "$file")
    
    clang-format-20 -i "$file"
    
    NEW_CONTENT=$(cat "$file")
    if [ "$OLD_CONTENT" != "$NEW_CONTENT" ]; then
      echo "  ✏️ Changed: $file"
      CHANGED_FILES=$((CHANGED_FILES + 1))
    fi
  fi
done

echo "✅ Formatting complete. $CHANGED_FILES files were modified."