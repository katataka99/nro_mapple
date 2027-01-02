#!/usr/bin/env bash
set -euo pipefail
umask 077
cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.."
jar=target/Nso-jar-with-dependencies.jar
if [[ ! -r $jar ]]; then
    echo 'Build the server first with ./mvnw -B -ntp package' >&2
    exit 1
fi
if [[ ! -r config.properties ]] || ! grep -Eq '^db\.password=[^[:space:]]' config.properties; then
    echo 'Configure config.properties with a private database password first.' >&2
    exit 1
fi
for asset in Data/Lang/vi.properties Data/Map/0 Data/Map/199 Data/Img/Small; do
    if [[ ! -e $asset ]]; then echo "Missing server data: $asset" >&2; exit 1; fi
done
mkdir -p logs/{ipblock,trade,sqlbackup} nhanquamocnap nhanquaviptuan diemdanh
for file in listddhn.txt nhanquaviptuan/{list_reward,danhsachnhanqua}.txt logs/ipblock/blocked_ips.txt; do
    if [[ ! -e $file ]]; then touch -- "$file"; fi
done
exec "${JAVA_HOME:+$JAVA_HOME/bin/}java" -Djava.awt.headless=true -Dfile.encoding=UTF-8 \
    -Duser.timezone=Asia/Ho_Chi_Minh -Dnso.local=true -Dnso.worldV2=true -Dnso.service=true \
    "-Xmx${NSO_HEAP:-1800m}" -jar "$jar"
