# LOONACIAVERSE

나를 중심으로 도는 항성계를 탐험하듯 둘러보는 개인 포트폴리오 겸 기술 블로그입니다.

**https://loonacia.dev**

![LOONACIAVERSE 메인 화면](src/Loonaciaverse.Web/wwwroot/og-image.png)

가운데 항성이 About이고, 그 둘레를 Projects, Blog, Playground 행성이 돕니다. 행성을 누르면 카메라가 다가가고 옆에 정보 창(HUD)이 열립니다. 거기서 TRAVEL을 누르면 워프 연출이 지나간 뒤 해당 페이지로 넘어갑니다.

Blazor로 .NET 웹 개발을 공부하면서 만들었습니다.

## 특징

- 서버 코드와 데이터베이스 없이 돌아갑니다. Blazor WebAssembly 앱과 Three.js 씬을 정적 파일로 빌드해 Azure Static Web Apps 무료 플랜에 올립니다.
- 천체는 텍스처나 3D 모델 없이 노이즈 기반 GLSL 셰이더로 그립니다. 대륙과 구름, 가스 행성의 띠와 고리, 사막과 협곡, 대기와 코로나가 모두 셰이더에서 나오고, 천체마다 다른 건 `content/universe.yml`에 적은 파라미터뿐입니다.
- 글과 프로젝트는 `content/`에 Markdown으로 씁니다. 빌드할 때 JSON과 HTML, RSS, sitemap으로 바꿔 두므로 브라우저에는 Markdown 파서를 보내지 않습니다.
- 보고 있는 천체가 주소(`/?focus=blog`)에 남아서 뒤로가기와 링크 공유가 그대로 됩니다.
- 키보드만으로 다닐 수 있습니다. WebGL2를 못 쓰는 브라우저이거나 움직임 줄이기 설정을 켜 두었다면 3D 대신 목록 화면이 나옵니다.
- .NET 런타임까지 합친 홈 첫 방문 전송량을 Brotli 압축 기준 3MB 이하로 유지합니다. 배포 전에 CI가 검사합니다.

## 기술 스택

| 영역 | 사용 기술 |
|---|---|
| 앱 | C#, .NET 10, Blazor WebAssembly Standalone |
| 3D 씬 | Three.js, TypeScript, Vite |
| 콘텐츠 변환 | .NET 콘솔 도구, Markdig, YamlDotNet |
| 테스트 | xUnit, bUnit, Vitest, happy-dom |
| 배포 | GitHub Actions, Azure Static Web Apps |

## 로컬에서 실행하기

[.NET 10 SDK](https://dotnet.microsoft.com/download)와 [Node.js](https://nodejs.org/) 22가 필요합니다.

```sh
dotnet watch --project src/Loonaciaverse.Web   # 개발 서버, http://localhost:5064
```

콘텐츠 변환과 씬 번들링은 `dotnet build`가 함께 처리하므로 따로 돌릴 스크립트가 없습니다. 첫 빌드는 `npm ci`까지 실행해서 조금 오래 걸립니다.

자주 쓰는 명령:

```sh
dotnet build                 # 전체 빌드
dotnet test                  # .NET 테스트
npm test --prefix scene      # 씬 테스트
npm run dev --prefix scene   # Blazor 없이 씬만 띄워 보는 sandbox
```

## 글 쓰기

`content/posts/{slug}/index.md`를 만들고, 글에 넣을 이미지는 같은 폴더에 둡니다.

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

`draft: true`로 두면 로컬 Debug 빌드에서만 보이고 배포 사이트에는 나가지 않습니다. 다만 저장소가 공개라서 커밋한 초안은 GitHub에서 누구나 읽을 수 있습니다.

main 브랜치에 푸시하면 테스트를 거쳐 바로 배포됩니다.

## 만든 과정

처음에는 Claude Code가 계획과 리뷰를, Codex가 구현을 맡아 만들었습니다. 그 과정은 블로그 글 [Claude Code와 Codex로 사이트를 만들며](https://loonacia.dev/blog/building-with-claude-code-and-codex)에 적어 두었습니다.

## 라이선스

코드는 [MIT License](LICENSE)를 따릅니다. `content/`에 있는 글, 프로젝트 페이지, About, 이미지는 MIT License에 포함되지 않으며 모든 권리를 보유합니다([content/LICENSE](content/LICENSE)).
