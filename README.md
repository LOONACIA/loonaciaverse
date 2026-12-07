# LOONACIAVERSE

나를 중심으로 도는 항성계를 탐험하듯 둘러보는 개인 포트폴리오 겸 기술 블로그입니다.

**https://loonacia.dev**

![LOONACIAVERSE 메인 화면](src/Loonaciaverse.Web/wwwroot/og-image.png)

중심 항성은 About이고, Projects·Blog·Playground 행성이 그 주위를 공전합니다. 천체를 고르면 카메라가 다가가 HUD가 열리고, TRAVEL을 누르면 워프 연출 뒤 상세 페이지로 이동합니다. 사이트 자체가 .NET 웹 개발(Blazor) 학습의 결과물입니다.

## 특징

- **서버 없는 정적 사이트**: .NET 10 Blazor WebAssembly Standalone 앱과 Three.js 씬을 Azure Static Web Apps(Free)에 배포합니다. 서버 코드와 DB가 없습니다.
- **절차적 셰이더로 그린 천체**: 행성 텍스처나 3D 모델 없이 노이즈 기반 GLSL 셰이더로 표면(대륙과 구름, 가스 띠와 고리, 사막과 협곡), 대기, 코로나를 그립니다. 천체마다 다른 것은 `content/universe.yml`의 파라미터뿐입니다.
- **Markdown으로 쓰고 빌드할 때 변환**: 글과 프로젝트는 `content/`의 Markdown이고, `dotnet build`가 JSON·HTML, RSS, sitemap으로 변환합니다. 브라우저에는 Markdown 파서를 보내지 않습니다.
- **연출이 정보를 가리지 않도록**: URL(`/?focus=blog`)이 선택 상태의 유일한 원천이라 뒤로가기와 링크 공유가 그대로 동작합니다. 키보드만으로 조작할 수 있고, WebGL2를 쓸 수 없거나 `prefers-reduced-motion`이면 목록형 홈을 보여 줍니다.
- **성능 예산**: 홈 첫 방문 전송량(Brotli, .NET 런타임 포함)을 3MB 이하로 유지하며, CI가 배포 전에 검사합니다.

## 기술 스택

| 영역 | 사용 기술 |
|---|---|
| 앱 | C#, .NET 10, Blazor WebAssembly Standalone |
| 3D 씬 | Three.js, TypeScript, Vite |
| 콘텐츠 변환 | .NET 콘솔 도구, Markdig, YamlDotNet |
| 테스트 | xUnit, bUnit, Vitest, happy-dom |
| 배포 | GitHub Actions, Azure Static Web Apps |

## 구조

```
src/Loonaciaverse.Core/            콘텐츠 모델(record)과 IContentService. 외부 의존성 없음
src/Loonaciaverse.Web/             Blazor WASM 앱: 라우팅, HUD, 상세 페이지
tools/Loonaciaverse.ContentBuilder/  content/ → wwwroot/content/*.json, feed.xml, sitemap.xml
tools/Loonaciaverse.BudgetCheck/   publish 결과의 홈 전송량 검사
scene/                             Three.js 씬(TypeScript). 홈에서만 렌더러로 동작
content/                           글, 프로젝트, About, 천체 설정
tests/                             .NET 테스트
docs/                              설계 문서
```

Three.js 코드는 `scene/`에만 있고, C#에서는 `SceneInterop` 하나만 씬 모듈을 호출합니다. 씬은 클릭만 알리고 선택 상태와 라우팅은 Blazor가 맡습니다.

## 실행하기

필요한 것: [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js](https://nodejs.org/) 22

```sh
dotnet watch --project src/Loonaciaverse.Web   # 개발 서버 (http://localhost:5064)
dotnet build                                   # 전체 빌드 (콘텐츠 변환과 씬 번들 포함)
dotnet test                                    # .NET 테스트
npm test --prefix scene                        # 씬 테스트
npm run dev --prefix scene                     # Blazor 없이 씬만 확인하는 sandbox
```

`dotnet build`가 콘텐츠 변환과 `scene/` 번들링까지 실행하므로 별도 빌드 스크립트가 없습니다. 첫 빌드는 `npm ci` 때문에 느립니다.

## 글 쓰기

`content/posts/{slug}/index.md`에 글을 쓰고, 이미지는 같은 폴더에 둡니다.

```markdown
---
title: "글 제목"
slug: my-post
date: 2026-12-07
summary: 목록과 피드에 보일 요약
tags: [csharp, unity]
draft: false
---

본문
```

`draft: true`인 글은 Debug 빌드에서만 보이고 배포에서는 빠집니다. 저장소가 공개돼 있으므로 커밋한 초안은 GitHub에서 읽을 수 있습니다. main에 푸시하면 테스트를 거쳐 곧바로 배포됩니다.

## 개발 방식

계획과 리뷰는 Claude Code가, 구현은 Codex가 맡았습니다. 작업을 스텝으로 나눈 계획을 쓰면 하네스 스크립트(`.claude/skills/harness/`)가 스텝마다 Codex를 새 세션으로 실행하고 인수 조건을 확인하며, 커밋은 diff 리뷰를 통과한 뒤에만 합니다. 과정은 블로그 글 [Claude Code와 Codex로 사이트를 만들며](https://loonacia.dev/blog/building-with-claude-code-and-codex)에 정리했습니다.

## 문서

| 문서 | 내용 |
|---|---|
| [docs/PRD.md](docs/PRD.md) | 기능별 완료 기준, 범위 밖, 제약 |
| [docs/UX.md](docs/UX.md) | 화면, 연출, HUD 카피, 디자인 토큰 |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | 디렉토리, 레이어 규칙, 씬 모듈 계약, 빌드·런타임 흐름 |
| [docs/ADR.md](docs/ADR.md) | 되돌리기 어려운 기술 결정과 그 이유 |

## 라이선스

코드는 [MIT License](LICENSE)입니다. `content/`의 글, 프로젝트 페이지, About, 이미지는 MIT License 대상이 아니며 모든 권리를 보유합니다([content/LICENSE](content/LICENSE)).
