# 검투장 8번석 · 플레이용 프로토타입

[검투장 8번석.html](../검투장%208번석.html)을 Chrome이나 Edge에서 연다. HTML 한 파일에 게임 코드와 배경, 글꼴이 들어 있다. 인터넷이나 서버는 필요 없다. 가로 화면과 마우스에 맞춰 만들었다. 새로고침하거나 닫으면 진행 중인 도전은 끝난다.

![칩을 나눠 걸고 전투를 시작하기 직전](베팅.png)

## 한 경기 해보기

1. 왼쪽 **전체 비교**를 누르면 여덟 검투사의 무기, 스킬, 특성, 출전 체력, 공격력, 방어, 공격 속도, 이동 속도, 사거리, 치명타·패링·회피 확률이 보인다. 한 줄을 누르면 오른쪽에 스킬 설명이 열린다.
2. 원하는 선수를 선택하고 **베팅 칩 올리기**를 누른다. 한 선수에게 두 개를 몰거나 두 선수에게 하나씩 걸 수 있다. 왼쪽 아래 채워진 칸을 누르면 칩을 회수한다. **전투 시작**을 누른다.
3. 여덟 명 전원이 개인전으로 싸운다. 두 명에게 걸어도 둘이 서로 공격할 수 있다. 하단 발동 기록에 내 선수의 특성과 수당이 뜬다. 족보표나 전체 비교를 보는 동안에는 시간이 멈춘다.
4. 아래 보급품을 경기장으로 끌어 점선을 조준하고 놓는다. 아이템을 누른 다음 경기장 안을 클릭해도 된다. 조준 중에는 시간이 느려진다. 출발점부터 커서까지의 방향과 거리가 각도와 힘을 정한다. 우클릭이나 Esc로 취소한다.
5. 선수가 이동하면 착지점에서 다른 검투사가 가로챌 수 있다. 땅에 떨어진 보급품은 6초 동안 먼저 닿은 한 명이 얻는다. 회복약은 최대 체력의 45%를 회복하고, 화염검은 공격력을 40% 올리며, 강철 방패는 피해 감소율을 35%p 올린다. 하루 첫 투척은 무료, 두 번째는 15G다.

![전투 중 보급품을 올려 던지는 장면](투척.png)

## 다음 날과 빚 상환

- 매일 한 경기씩 진행한다. 홀수 날은 3명, 짝수 날은 2명이 살아남는 즉시 끝난다. 살아남은 검투사는 다음 날 자리가 바뀌어도 이름과 직업, 특성, 기본 스탯이 그대로다.
- 다음 날 체력은 전날 잔여 체력에 최대 체력 30%를 반올림해 더한다. 최대 체력을 넘지 않는다. 임시 무기와 방패는 사라진다. 선수와 플레이어 모두 레벨업이나 영구 강화가 없다.
- 전투력은 사거리 보정 × √(예상 초당 피해 × 실효 체력) × 2를 반올림한 참고값이다. 전투 전 비교표는 부상 상태를 반영한 출전 전투력 순이다. 전투 중 오른쪽은 현재 체력과 투척 장비 효과를 반영한다.
- 명중 +1G, 패링 +3G, 처치 +3G, 도움 +1G를 기본으로 하고 매일 특성 하나가 달라진다. 도움은 처치 직전 3초 동안 쓰러진 적에게 마지막으로 피해를 준 다른 생존자 한 명에게 돌아간다.
- 경기에서 탈락해도 행동 수입을 받는다. 최다 킬, 선취점, 생존, 영웅 등의 족보 중 가장 높은 배당을 적용한다. 두 명 지목 시 합작 또는 동반 생존 보상이 두 개인 배당 합계보다 크면 그쪽을 적용한다. 결산 때는 이미 지급한 행동 수입을 뺀 차액만 추가한다.
- 4·8·12·16·20일에 각 240·320·420·510·610G를 갚는다. 칩 두 개는 매일 지급된다. 남은 골드는 이월되고 기한에 돈이 모자라면 도전이 끝난다. 테스트용 금액으로 실제 난이도는 조정될 수 있다.

## 조작

- 베팅 중 1~8은 선수 선택, 전투 중 1~3은 보급품 선택이다.
- Space는 전투 시작 또는 일시 정지다. Esc는 조준 취소, 창 닫기 또는 일시 정지다.
- 위쪽에서 1·2·4배속, 효과음과 일시 정지를 설정할 수 있다. 물음표 메뉴에서 새로 시작할 수 있다.

## 소스와 검증

루트 폴더에서 `node --test arena/*.test.cjs`로 단위 테스트를 실행한다. `node arena/build.cjs`로 단일 HTML을 다시 만든다. 개발 중에는 [arena/index.html](index.html)을 열어도 된다.

전투는 [combat.js](combat.js), 정산은 [ledger.js](ledger.js), 투척은 [flight.js](flight.js), 캐릭터와 경기장 연출은 [heroes.js](heroes.js)와 [field.js](field.js), 아이콘은 [graphics.js](graphics.js), 진행과 UI는 [game.js](game.js)와 [ui.css](ui.css)에 있다.

## 그래픽과 글꼴

캐릭터, 초상화, 아이콘과 전투 연출은 캔버스 코드로 그린다. Galmuri11 글꼴은 기존 프로젝트의 [SIL Open Font License](../assets/ofl.md)를 따른다. [경기장 배경](colosseum.png)은 내장 이미지 생성 도구로 제작했다.

<details>
<summary>경기장 배경 최종 프롬프트</summary>

Use case: stylized-concept. A finished gorgeous single empty battle stage background asset for an original premium indie 16-bit fantasy pixel art gladiator game, landscape wide 5:3 aspect ratio. High overhead three-quarter view looking down, no horizon. Masterful hand-pixelled art with sharp square pixel clusters, limited rich color palette, dark deep blue-indigo and purple shadow ramps, warm amber torchlight, red crimson fabric. The battle area is one enormous continuous FLAT horizontal OVAL FLOOR of muted warm tan ochre sandstone flagstones and a little sand. That oval fills almost the ENTIRE picture from x 4% to 96%, y 15% to 94%, fully visible, symmetric. The floor is extremely open, light and calm with a few irregular stone joints, tiny cracks, sand, soft cast shadows on edges, a subtly lighter oval arena boundary inlay. A beautiful very subtle faded pale sand motif of crossed swords and laurel wreath in the floor exactly at center, tone on tone, worn. Outside the floor are narrow curved dark Roman-fantasy stone parapets, a thin strip of cheering tiny pixel spectators in deep shadow filled stands, dramatic red vertical hanging banners with gold trim and brazier torches at edges. A small dark closed portcullis at the far top center framed by two banners and fire. Very thin bit of dark foreground stone wall at bottom edge. Luxurious quality JRPG pixel art environment, crisp, atmospheric, tiny golden embers, arcade fantasy. CRITICAL: the empty arena floor is the largest feature. Absolutely no fighters, no people standing on arena floor, no objects on floor, no elevated platform. No UI, no words, no numbers, no text, no watermark, no border.

</details>
