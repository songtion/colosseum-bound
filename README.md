# 용의 파친코

[용의 파친코.html](용의%20파친코.html)을 Chrome이나 Edge에서 열면 바로 시작한다. 이 파일 하나에 그림, 글꼴, 코드가 모두 들어 있다. 가로 화면에 맞춰 설계했다.

![5층 전투와 다음 용사 육성](플레이%20화면.png)

## 조작

- 상단에서 용사가 왼쪽부터 오른쪽으로 돌진한다. 한 칸이 탑 한 층에 해당한다. 전투 중에도 하단 중앙에서 다음 용사를 키울 수 있다.
- 왼쪽에서 현재 육성 중인 용사의 능력치와 숙련도를 확인한다. 강화 목록에 마우스를 올리면 효과가 보이고 금액 버튼으로 구매한다. 오른쪽에서 유물을 구입할 수 있다. 층수가 적힌 유물은 해당 보스를 쓰러뜨리면 해금된다.
- 파친코 판을 클릭하거나 터치해 발사한다. 조준선을 따라 첫 충돌 위치를 볼 수 있다.
- 키보드에서는 ← →로 조준하고 스페이스로 발사한다. Shift를 누르면 더 정밀하게 움직인다.
- ‘용의 폐’를 구입한 뒤에는 위아래 방향키나 ‘힘’ 버튼으로 세기를 조절한다. ‘바람의 날개’를 구입하면 발사 중 한 번 ← →로 공을 밀 수 있다.
- 새 용사의 첫 발사 전에 ‘핀 배치’를 누른다. 두 핀을 차례로 눌러 교환하거나 일반 핀을 눌러 기물을 설치한다. 특수 핀은 선택 후 강화할 수 있다.
- 오른쪽 위에서 속도, 효과음, 게임 방법, 일시 정지를 선택한다. Esc로도 메뉴를 닫거나 일시 정지할 수 있다.

## 이번 버전의 규칙

용사 한 명당 용의 수명 1년을 소비한다. 처음엔 세 번 발사한다. 마지막 구슬이 빠지면 바로 탑을 오르며 앞 용사가 전투 중이면 한 명까지 기다린다. 앞 용사가 죽으면 다음 용사가 1층에서 새로 시작한다. 각 층을 깰 때마다 골드를 받고, 5층마다 있는 보스를 이번 도전에서 처음 잡으면 수명 3년이 돌아온다. 100층을 깨면 무한 모드로 계속할 수 있다.

- 경험치 10마다 레벨이 오른다. 각 발사에서 얻은 경험치에 출구 배율을 적용한다. 여러 공이 빠져나오면 그중 가장 높은 배율을 한 번 적용한다.
- 검술, 화염, 수호 중 최고 숙련도 3, 7, 14에서 직업이 진화한다. 검술과 화염이 모두 3 이상이고 수호가 두 능력보다 높지 않으면 마법검사 계열이 된다.
- 맞은 일반 핀은 사라진다. 재생과 분열은 핀마다 발사당 한 번, 각성은 용사당 한 번 작동한다. 다른 특수 핀은 발사당 최대 세 번까지 효과를 낸다.
- 용사가 바뀌면 일반 핀만 조금씩 이동한다. 특수 기물 위치와 강화는 이번 도전 동안 유지된다.
- 최고 도달 층, 최고 보스 격파 층, 효과음 설정은 같은 브라우저의 로컬 저장소에 남는다. 최고 보스 층에 따라 유물이 해금되며 다음 도전 시작 골드가 최대 100만큼 늘어난다. 창을 닫거나 새로고침하면 진행 중인 도전은 끝난다. 파일 경로나 브라우저가 달라지거나 저장소가 차단되면 기록을 읽지 못할 수 있다.

## 소스와 검증

수정할 때는 `index.html`을 열어 확인한다. `pins.js`는 충돌과 예상 경로, `training.js`는 진화와 강화, `tower.js`는 자동 전투와 탑, `board.js`와 `icons.js`는 판과 아이콘, `game.js`는 입력과 화면 전환을 담당한다.

- `node --test test.cjs`로 물리, 기물 유지, 진화와 배율, 전투 종료 조건을 검사한다.
- `node build.cjs`로 배포용 HTML을 다시 만든다. 추가 패키지는 필요 없다.

## 그래픽과 글꼴

용과 제단 배경 [assets/dragon.png](assets/dragon.png)는 내장 이미지 생성 도구로 제작했다. 캐릭터, 탑, 아이콘은 코드로 그린다. Galmuri11 글꼴은 이민서의 Galmuri 2.40.3 패키지에서 가져왔으며 [SIL Open Font License](assets/ofl.md)를 따른다.

<details>
<summary>배경 이미지 생성에 사용한 최종 프롬프트</summary>

Use case: stylized-concept. A single 4:3 landscape image asset for the back wall of a dark fantasy pachinko videogame. Pure gorgeous handcrafted chunky 16-bit pixel art, like a SNES-era arcade fantasy dungeon at 400x300 resolution with clear square pixels, limited palette and hard shadow clusters. No UI. Layout is crucial. At the very TOP edge directly in the center a majestic RED dragon head with long swept golden horns, glowing fierce orange eyes, two fangs and a fiery open mouth facing straight at the viewer, with red bat wings extending horizontally to its left and right ALONG THE TOP EDGE ONLY. Only the face and wings, symmetric like a gargoyle of a gothic gate, 20% of picture width for face, 70% wide with wings. Dragon's mouth is centered horizontally 14% down from top of image. The entire dragon is confined to top 22% of canvas! Rich saturated vermilion scales and warm glowing gold accents. The entire rest (lower 78% of canvas) is an expansive very dark cool muted navy indigo night sky, subtly layered dusky purple distant misty mountain silhouettes at the bottom, faint silhouetted gothic towers on extreme left and right edges; tiny flecks of gold embers. A narrow ancient dark pixelstone pillar on each extreme edge. Center and lower area very dark, quiet and empty; visually simple for gameplay. Show the beautiful detailed RED dragon directly facing the viewer at the TOP EDGE. Full bleed, NO border, NO text, NO logos, NO people, no symbols, no game elements, no orbs, no pins.

</details>
