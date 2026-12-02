#!/usr/bin/env bash
# Проверява дали този компютър (Mac) е готов за работа с проекта.
# Само чете, нищо не променя. Пускане от корена на репото:
#   bash scripts/check-mac.sh

cd "$(dirname "$0")/.." || exit 1
bad=0

pass() { echo "  OK      $1"; }
fail() { echo "  ЛИПСВА  $1"; bad=1; }
warn() { echo "  ВНИМАНИЕ $1"; }

echo "Проверка на средата в: $(pwd)"
echo

# 1. .NET 9 (global.json в корена го изисква)
v=$(dotnet --version 2>/dev/null)
case "$v" in
  9.*) pass ".NET SDK $v" ;;
  *)   fail ".NET 9 SDK (сега: ${v:-няма dotnet}). Виж README, раздел 1" ;;
esac

# 2. MAUI за Android
if dotnet workload list 2>/dev/null | grep -q "maui-android"; then
  pass "workload maui-android"
else
  fail "workload maui-android (dotnet workload install maui-android)"
fi

# 3. Java 17
if [ -n "$JAVA_HOME" ] && [ -x "$JAVA_HOME/bin/java" ]; then
  pass "JAVA_HOME = $JAVA_HOME"
else
  fail "JAVA_HOME (виж README, раздел 1, стъпка за постоянни променливи)"
fi

# 4. Android SDK с платформа 36
sdk="${ANDROID_HOME:-$HOME/Library/Android/sdk}"
if [ -d "$sdk/platforms/android-36" ]; then
  pass "Android SDK платформа 36 в $sdk"
else
  fail "Android SDK платформа 36 в $sdk (виж README, раздел 1, стъпка 3)"
fi

# 5. Ключ за подписване (нужен само за качване в Google Play)
if [ -f Maui/sedmica-upload.keystore ] && [ -f Maui/keystore.local.props ]; then
  pass "ключ за подписване в Maui/"
else
  warn "няма ключ за подписване в Maui/ (нужен само за Release билд за Google Play)"
fi

# 6. Git
if git rev-parse --git-dir >/dev/null 2>&1; then
  pass "git репо, клон $(git branch --show-current)"
  if [ -n "$(git status --porcelain)" ]; then
    warn "има некомитнати промени"
  fi
else
  warn "това не е git репо"
fi

echo
if [ "$bad" -eq 0 ]; then
  echo "Всичко е готово за работа."
else
  echo "Има липсващи неща (виж по-горе)."
  exit 1
fi
